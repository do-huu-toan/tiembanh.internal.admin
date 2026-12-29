<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const authStore = useAuthStore()
const { canPermission } = useAuthorize()
const loading = ref(false)
const reportLoading = ref(false)
const saving = ref(false)
const attendances = ref<any[]>([])
const total = ref(0)
const employees = ref<any[]>([])
const reportRows = ref<any[]>([])
const modalOpen = ref(false)
const editingId = ref<number | null>(null)

const filters = reactive({
  keyword: '',
  employeeId: undefined as number | undefined,
  fromDate: '',
  toDate: '',
  page: 1,
  pageSize: 10,
  sortBy: 'workDate',
  sortDirection: 'desc'
})

const formState = reactive({
  employeeId: undefined as number | undefined,
  workDate: '',
  arrivedAt: '',
  leftAt: '',
  note: ''
})

const now = new Date()
const reportFilters = reactive({
  month: now.getMonth() + 1,
  year: now.getFullYear()
})

const isStaff = computed(() => authStore.user?.role === 'Staff')
const canEditAttendance = computed(() => canPermission('attendance-edit'))
const canDeleteAttendance = computed(() => canPermission('attendance-delete'))
const currentEmployeeId = computed<number | undefined>(() =>
  employees.value.find((user) => user.username === authStore.user?.username)?.id
)

const employeeOptions = computed(() =>
  employees.value
    .filter((user) => user.isActive)
    .map((user) => ({
      label: user.fullName || user.username,
      value: user.id
    }))
)

const monthOptions = Array.from({ length: 12 }, (_, index) => ({
  label: `Tháng ${index + 1}`,
  value: index + 1
}))

const formatDate = (value: string) => new Date(value).toLocaleDateString('vi-VN')
const formatWorkedHours = (minutes: number) => `${(Number(minutes || 0) / 60).toFixed(2)} giờ`

const loadEmployees = async () => {
  const { data } = await api.get('/users')
  employees.value = data
}

const loadAttendances = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/attendance', {
      params: {
        keyword: filters.keyword || undefined,
        employeeId: filters.employeeId,
        fromDate: filters.fromDate || undefined,
        toDate: filters.toDate || undefined,
        page: filters.page,
        pageSize: filters.pageSize,
        sortBy: filters.sortBy,
        sortDirection: filters.sortDirection
      }
    })
    attendances.value = data.items
    total.value = data.total
  } finally {
    loading.value = false
  }
}

const loadReport = async () => {
  reportLoading.value = true
  try {
    const { data } = await api.get('/attendance/monthly-report', {
      params: {
        month: reportFilters.month,
        year: reportFilters.year
      }
    })
    reportRows.value = data
  } finally {
    reportLoading.value = false
  }
}

const resetForm = () => {
  editingId.value = null
  formState.employeeId = isStaff.value ? currentEmployeeId.value : undefined
  formState.workDate = new Date().toISOString().slice(0, 10)
  formState.arrivedAt = ''
  formState.leftAt = ''
  formState.note = ''
}

const openCreate = () => {
  resetForm()
  modalOpen.value = true
}

const openEdit = (record: any) => {
  if (!canEditAttendance.value) {
    return
  }

  editingId.value = record.id
  formState.employeeId = record.employeeId
  formState.workDate = record.workDate.slice(0, 10)
  formState.arrivedAt = record.arrivedAt
  formState.leftAt = record.leftAt
  formState.note = record.note || ''
  modalOpen.value = true
}

const saveAttendance = async () => {
  if (!formState.employeeId) {
    message.error('Nhân viên là bắt buộc')
    return
  }

  if (!formState.workDate) {
    message.error('Ngày làm là bắt buộc')
    return
  }

  if (!formState.arrivedAt || !formState.leftAt) {
    message.error('Giờ đến và giờ về là bắt buộc')
    return
  }

  saving.value = true
  try {
    if (editingId.value) {
      await api.put(`/attendance/${editingId.value}`, {
        arrivedAt: formState.arrivedAt,
        leftAt: formState.leftAt,
        note: formState.note
      })
    } else {
      await api.post('/attendance', formState)
    }

    message.success('Đã lưu chấm công')
    modalOpen.value = false
    await loadAttendances()
    await loadReport()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được chấm công')
  } finally {
    saving.value = false
  }
}

const removeAttendance = async (id: number) => {
  await api.delete(`/attendance/${id}`)
  message.success('Đã xóa chấm công')
  await loadAttendances()
  await loadReport()
}

const handleTableChange = (pagination: any, _filters: any, sorter: any) => {
  filters.page = pagination.current
  filters.pageSize = pagination.pageSize

  if (sorter?.field) {
    filters.sortBy = sorter.field
    filters.sortDirection = sorter.order === 'ascend' ? 'asc' : 'desc'
  }

  loadAttendances()
}

const applyFilters = () => {
  filters.page = 1
  loadAttendances()
}

onMounted(async () => {
  await loadEmployees()
  await Promise.all([loadAttendances(), loadReport()])
})
</script>

<template>
  <div class="page-stack attendance-page">
    <div class="page-title">
      <div>
        <h2>Chấm công</h2>
        <p>Ghi nhận giờ đến, giờ về và tổng thời gian làm việc.</p>
      </div>
      <a-button type="primary" @click="openCreate">Thêm chấm công</a-button>
    </div>

    <div class="toolbar">
      <a-input
        v-model:value="filters.keyword"
        class="search-input"
        placeholder="Tìm nhân viên, ghi chú"
        allow-clear
        @pressEnter="applyFilters"
      />
      <a-select
        v-model:value="filters.employeeId"
        allow-clear
        show-search
        placeholder="Nhân viên"
        :options="employeeOptions"
        style="min-width: 180px"
        @change="applyFilters"
      />
      <a-input v-model:value="filters.fromDate" type="date" @change="applyFilters" />
      <a-input v-model:value="filters.toDate" type="date" @change="applyFilters" />
      <a-button @click="applyFilters">Lọc</a-button>
    </div>

    <a-card class="desktop-table">
      <div class="table-wrap">
        <a-table
          :data-source="attendances"
          :loading="loading"
          row-key="id"
          :pagination="{ current: filters.page, pageSize: filters.pageSize, total, showSizeChanger: true }"
          @change="handleTableChange"
        >
          <a-table-column title="Ngày" data-index="workDate" key="workDate" sorter>
            <template #default="{ record }">
              {{ formatDate(record.workDate) }}
            </template>
          </a-table-column>
          <a-table-column title="Nhân viên" data-index="employeeName" key="employee" sorter />
          <a-table-column title="Giờ đến" data-index="arrivedAt" key="arrivedAt" sorter />
          <a-table-column title="Giờ về" data-index="leftAt" key="leftAt" sorter />
          <a-table-column title="Giờ làm" data-index="workedMinutes" key="workedMinutes" sorter>
            <template #default="{ record }">
              {{ formatWorkedHours(record.workedMinutes) }}
            </template>
          </a-table-column>
          <a-table-column title="Ghi chú" data-index="note" key="note" />
          <a-table-column v-if="canEditAttendance || canDeleteAttendance" title="Thao tác" key="action">
            <template #default="{ record }">
              <a-space>
                <a-button v-if="canEditAttendance" size="small" @click="openEdit(record)">Sửa</a-button>
                <a-popconfirm
                  v-if="canDeleteAttendance"
                  title="Xóa bản ghi chấm công này?"
                  @confirm="removeAttendance(record.id)"
                >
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
        <a-card v-for="item in attendances" :key="item.id" class="mobile-record">
          <div class="record-head">
            <strong>{{ item.employeeName }}</strong>
            <span>{{ formatDate(item.workDate) }}</span>
          </div>
          <p>Đến: {{ item.arrivedAt }} - Về: {{ item.leftAt }}</p>
          <p><strong>{{ formatWorkedHours(item.workedMinutes) }}</strong></p>
          <p>{{ item.note || 'Không có ghi chú' }}</p>
          <div v-if="canEditAttendance || canDeleteAttendance" class="record-actions">
            <a-button v-if="canEditAttendance" size="small" @click="openEdit(item)">Sửa</a-button>
            <a-popconfirm
              v-if="canDeleteAttendance"
              title="Xóa bản ghi này?"
              @confirm="removeAttendance(item.id)"
            >
              <a-button size="small" danger>Xóa</a-button>
            </a-popconfirm>
          </div>
        </a-card>
        <a-empty v-if="!loading && attendances.length === 0" description="Chưa có chấm công" />
      </a-spin>
    </div>

    <a-card title="Báo cáo tháng">
      <div class="toolbar">
        <a-select v-model:value="reportFilters.month" :options="monthOptions" style="min-width: 120px" />
        <a-input-number v-model:value="reportFilters.year" :min="2000" :max="2100" />
        <a-button @click="loadReport">Xem báo cáo</a-button>
      </div>

      <div class="table-wrap">
        <a-table :data-source="reportRows" :loading="reportLoading" row-key="employeeId" :pagination="false">
          <a-table-column title="Nhân viên" data-index="employeeName" key="employeeName" />
          <a-table-column title="Ngày công" data-index="workingDays" key="workingDays" />
          <a-table-column title="Phút làm" data-index="workedMinutes" key="workedMinutes" />
          <a-table-column title="Giờ làm" data-index="workedHours" key="workedHours">
            <template #default="{ record }">
              {{ Number(record.workedHours || 0).toFixed(2) }}
            </template>
          </a-table-column>
        </a-table>
      </div>
    </a-card>

    <a-modal
      v-model:open="modalOpen"
      :title="editingId ? 'Sửa chấm công' : 'Tạo chấm công'"
      ok-text="Lưu"
      cancel-text="Hủy"
      :confirm-loading="saving"
      class="mobile-full-modal"
      @ok="saveAttendance"
    >
      <a-form layout="vertical">
        <a-form-item label="Nhân viên" required>
          <a-select
            v-model:value="formState.employeeId"
            :disabled="!!editingId || isStaff"
            show-search
            placeholder="Chọn nhân viên"
            :options="employeeOptions"
          />
        </a-form-item>
        <a-form-item label="Ngày làm" required>
          <a-input v-model:value="formState.workDate" :disabled="!!editingId" type="date" size="large" />
        </a-form-item>
        <a-form-item label="Giờ đến" required>
          <a-input v-model:value="formState.arrivedAt" type="time" size="large" />
        </a-form-item>
        <a-form-item label="Giờ về" required>
          <a-input v-model:value="formState.leftAt" type="time" size="large" />
        </a-form-item>
        <a-form-item label="Ghi chú">
          <a-textarea v-model:value="formState.note" :rows="4" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>
