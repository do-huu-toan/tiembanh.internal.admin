<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const loading = ref(false)
const customers = ref<any[]>([])
const keyword = ref('')
const modalOpen = ref(false)
const editingId = ref<number | null>(null)
const formState = reactive({
  fullName: '',
  phone: '',
  address: ''
})

const loadCustomers = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/customers', { params: { keyword: keyword.value } })
    customers.value = data
  } finally {
    loading.value = false
  }
}

const openCreate = () => {
  editingId.value = null
  formState.fullName = ''
  formState.phone = ''
  formState.address = ''
  modalOpen.value = true
}

const openEdit = (record: any) => {
  editingId.value = record.id
  formState.fullName = record.fullName
  formState.phone = record.phone
  formState.address = record.address || ''
  modalOpen.value = true
}

const saveCustomer = async () => {
  if (editingId.value) {
    await api.put(`/customers/${editingId.value}`, formState)
  } else {
    await api.post('/customers', formState)
  }
  message.success('Đã lưu khách hàng')
  modalOpen.value = false
  await loadCustomers()
}

onMounted(loadCustomers)
</script>

<template>
  <div class="page-stack">
    <div class="page-title">
      <div>
        <h2>Khách hàng</h2>
        <p>Lưu thông tin khách theo số điện thoại.</p>
      </div>
      <a-button type="primary" @click="openCreate">Thêm khách hàng</a-button>
    </div>

    <div class="toolbar">
      <a-input
        v-model:value="keyword"
        class="search-input"
        placeholder="Tìm tên, SĐT, địa chỉ"
        allow-clear
        @pressEnter="loadCustomers"
      />
    </div>

    <a-card class="desktop-table">
      <div class="table-wrap">
        <a-table :data-source="customers" :loading="loading" row-key="id">
          <a-table-column title="Tên khách" data-index="fullName" key="fullName" />
          <a-table-column title="SĐT" data-index="phone" key="phone" />
          <a-table-column title="Địa chỉ" data-index="address" key="address" />
          <a-table-column title="Thao tác" key="action">
            <template #default="{ record }">
              <a-button size="small" @click="openEdit(record)">Sửa</a-button>
            </template>
          </a-table-column>
        </a-table>
      </div>
    </a-card>

    <div class="mobile-list">
      <a-card v-for="customer in customers" :key="customer.id" class="mobile-record">
        <div class="record-head">
          <strong>{{ customer.fullName }}</strong>
          <a-button size="small" @click="openEdit(customer)">Sửa</a-button>
        </div>
        <p>{{ customer.phone }}</p>
        <p>{{ customer.address || '-' }}</p>
      </a-card>
    </div>

    <a-modal v-model:open="modalOpen" title="Thông tin khách hàng" ok-text="Lưu" cancel-text="Hủy" @ok="saveCustomer">
      <a-form layout="vertical">
        <a-form-item label="Tên khách hàng" required>
          <a-input v-model:value="formState.fullName" />
        </a-form-item>
        <a-form-item label="Số điện thoại" required>
          <a-input v-model:value="formState.phone" />
        </a-form-item>
        <a-form-item label="Địa chỉ">
          <a-input v-model:value="formState.address" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>
