<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const loading = ref(false)
const saving = ref(false)
const transactions = ref<any[]>([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(10)
const modalOpen = ref(false)
const editingId = ref<number | null>(null)
const formState = reactive({
  type: 'INCOME',
  category: '',
  amount: 0,
  description: '',
  transactionDate: ''
})

const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const typeText = (type: string) => type === 'INCOME' ? 'Thu' : 'Chi'
const moneyFormatter = (value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')
const moneyParser = (value: any) => value.replace(/\$\s?|(,*)/g, '')
const HA_NOI_TIME_ZONE = 'Asia/Ho_Chi_Minh'

const toHaNoiInputValue = (value: string | Date = new Date()) => {
  const date = typeof value === 'string' ? new Date(value) : value
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: HA_NOI_TIME_ZONE,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  }).formatToParts(date).reduce<Record<string, string>>((result, part) => {
    result[part.type] = part.value
    return result
  }, {})

  return `${parts.year}-${parts.month}-${parts.day}T${parts.hour}:${parts.minute}`
}

const fromHaNoiInputValue = (value: string) => new Date(`${value}:00+07:00`).toISOString()
const formatHaNoiDateTime = (value: string) => new Date(value).toLocaleString('vi-VN', { timeZone: HA_NOI_TIME_ZONE })

formState.transactionDate = toHaNoiInputValue()

const loadTransactions = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/cash-transactions/paged', {
      params: {
        page: page.value,
        pageSize: pageSize.value
      }
    })
    transactions.value = data.items
    total.value = data.total
  } finally {
    loading.value = false
  }
}

const handlePageChange = async (nextPage: number, nextPageSize: number) => {
  page.value = nextPage
  pageSize.value = nextPageSize
  await loadTransactions()
}

const openCreate = () => {
  editingId.value = null
  formState.type = 'INCOME'
  formState.category = ''
  formState.amount = 0
  formState.description = ''
  formState.transactionDate = toHaNoiInputValue()
  modalOpen.value = true
}

const openEdit = (record: any) => {
  editingId.value = record.id
  formState.type = record.type
  formState.category = record.category
  formState.amount = record.amount
  formState.description = record.description || ''
  formState.transactionDate = toHaNoiInputValue(record.transactionDate)
  modalOpen.value = true
}

const saveTransaction = async () => {
  if (!formState.category.trim()) {
    message.error('Danh mục là bắt buộc')
    return
  }

  if (!formState.amount || formState.amount <= 0) {
    message.error('Số tiền phải lớn hơn 0')
    return
  }

  saving.value = true
  try {
    const payload = {
      ...formState,
      transactionDate: fromHaNoiInputValue(formState.transactionDate)
    }

    if (editingId.value) {
      await api.put(`/cash-transactions/${editingId.value}`, payload)
    } else {
      await api.post('/cash-transactions', payload)
    }

    message.success('Đã lưu giao dịch')
    modalOpen.value = false
    await loadTransactions()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được giao dịch')
  } finally {
    saving.value = false
  }
}

const removeTransaction = async (id: number) => {
  await api.delete(`/cash-transactions/${id}`)
  await loadTransactions()
}

onMounted(loadTransactions)
</script>

<template>
  <div class="page-stack cash-page">
    <div class="page-title">
      <div>
        <h2>Thu chi</h2>
        <p>Ghi nhận dòng tiền của shop.</p>
      </div>
      <a-button type="primary" @click="openCreate">Thêm giao dịch</a-button>
    </div>

    <a-card class="desktop-table">
      <div class="table-wrap">
        <a-table
          :data-source="transactions"
          :loading="loading"
          row-key="id"
          :pagination="{ current: page, pageSize, total, showSizeChanger: true, pageSizeOptions: ['10', '20', '50'] }"
          @change="(pagination: any) => handlePageChange(pagination.current, pagination.pageSize)"
        >
          <a-table-column title="Ngày" key="transactionDate">
            <template #default="{ record }">
              {{ formatHaNoiDateTime(record.transactionDate) }}
            </template>
          </a-table-column>
          <a-table-column title="Loại" key="type">
            <template #default="{ record }">
              <a-tag :color="record.type === 'INCOME' ? 'green' : 'red'">{{ typeText(record.type) }}</a-tag>
            </template>
          </a-table-column>
          <a-table-column title="Danh mục" data-index="category" key="category" />
          <a-table-column title="Nội dung" data-index="description" key="description" />
          <a-table-column title="Số tiền" key="amount">
            <template #default="{ record }">
              {{ money(record.amount) }}
            </template>
          </a-table-column>
          <a-table-column title="Thao tác" key="action">
            <template #default="{ record }">
              <a-space>
                <a-button size="small" @click="openEdit(record)">Sửa</a-button>
                <a-popconfirm title="Xóa giao dịch này?" @confirm="removeTransaction(record.id)">
                  <a-button size="small" danger>Xóa</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </a-table-column>
        </a-table>
      </div>
    </a-card>

    <div class="mobile-list">
      <a-spin :spinning="loading">
        <a-card v-for="item in transactions" :key="item.id" class="mobile-record cash-mobile-card">
          <div class="record-head">
            <strong>{{ item.category }}</strong>
            <a-tag :color="item.type === 'INCOME' ? 'green' : 'red'">{{ typeText(item.type) }}</a-tag>
          </div>
          <p>{{ item.description || 'Không có nội dung' }}</p>
          <p>{{ formatHaNoiDateTime(item.transactionDate) }}</p>
          <p><strong>{{ money(item.amount) }}</strong></p>
          <div class="record-actions">
            <a-button size="small" @click="openEdit(item)">Sửa</a-button>
            <a-popconfirm title="Xóa giao dịch này?" @confirm="removeTransaction(item.id)">
              <a-button size="small" danger>Xóa</a-button>
            </a-popconfirm>
          </div>
        </a-card>
        <a-empty v-if="!loading && transactions.length === 0" description="Chưa có giao dịch" />
      </a-spin>
      <div v-if="total > pageSize" class="pagination-row">
        <a-pagination
          :current="page"
          :page-size="pageSize"
          :total="total"
          :show-size-changer="true"
          :page-size-options="['10', '20', '50']"
          @change="handlePageChange"
          @showSizeChange="handlePageChange"
        />
      </div>
    </div>

    <a-modal
      v-model:open="modalOpen"
      :title="editingId ? 'Sửa giao dịch' : 'Tạo giao dịch'"
      ok-text="Lưu"
      cancel-text="Hủy"
      :confirm-loading="saving"
      class="mobile-full-modal"
      @ok="saveTransaction"
    >
      <a-form layout="vertical">
        <a-form-item label="Loại">
          <a-segmented
            v-model:value="formState.type"
            block
            :options="[
              { label: 'Thu', value: 'INCOME' },
              { label: 'Chi', value: 'EXPENSE' }
            ]"
          />
        </a-form-item>
        <a-form-item label="Danh mục" required>
          <a-input v-model:value="formState.category" size="large" placeholder="Ví dụ: Tiền cọc, mua bánh..." />
        </a-form-item>
        <a-form-item label="Số tiền" required>
          <a-input-number
            v-model:value="formState.amount"
            size="large"
            :min="0"
            :formatter="moneyFormatter"
            :parser="moneyParser"
            style="width: 100%"
          />
        </a-form-item>
        <a-form-item label="Nội dung">
          <a-textarea v-model:value="formState.description" :rows="4" />
        </a-form-item>
        <a-form-item label="Ngày giao dịch (giờ Hà Nội)">
          <a-input v-model:value="formState.transactionDate" type="datetime-local" size="large" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>
