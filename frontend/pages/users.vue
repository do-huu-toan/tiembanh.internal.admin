<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const authStore = useAuthStore()
const users = ref<any[]>([])
const loading = ref(false)
const modalOpen = ref(false)
const editingId = ref<number | null>(null)

const screens = [
  { label: 'Tổng quan', value: 'dashboard' },
  { label: 'Tài chính dashboard', value: 'dashboard-finance' },
  { label: 'Sản phẩm', value: 'products' },
  { label: 'Đơn hàng', value: 'orders' },
  { label: 'Xóa đơn hàng', value: 'orders-delete' },
  { label: 'Thu chi', value: 'cash-transactions' },
  { label: 'Chấm công', value: 'attendance' },
  { label: 'Sửa chấm công', value: 'attendance-edit' },
  { label: 'Xóa chấm công', value: 'attendance-delete' },
  { label: 'Khách hàng', value: 'customers' },
  { label: 'Tài khoản', value: 'users' },
  { label: 'Xóa tài khoản', value: 'users-delete' },
  { label: 'Thiệp điện tử', value: 'greeting-cards' }
]

const formState = reactive({
  username: '',
  password: '',
  newPassword: '',
  fullName: '',
  role: 'Staff',
  permissions: ['dashboard', 'orders'] as string[],
  isActive: true
})

const canDeleteUsers = computed(() => {
  const permissions = authStore.user?.permissions || []
  return authStore.user?.role === 'Admin' || permissions.includes('users-delete')
})

const loadUsers = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/users')
    users.value = data
  } finally {
    loading.value = false
  }
}

const openCreate = () => {
  editingId.value = null
  formState.username = ''
  formState.password = ''
  formState.newPassword = ''
  formState.fullName = ''
  formState.role = 'Staff'
  formState.permissions = ['dashboard', 'orders']
  formState.isActive = true
  modalOpen.value = true
}

const openEdit = (record: any) => {
  editingId.value = record.id
  formState.username = record.username
  formState.password = ''
  formState.newPassword = ''
  formState.fullName = record.fullName || ''
  formState.role = record.role
  formState.permissions = record.permissions || []
  formState.isActive = record.isActive
  modalOpen.value = true
}

const saveUser = async () => {
  try {
    if (editingId.value) {
      await api.put(`/users/${editingId.value}`, {
        fullName: formState.fullName,
        role: formState.role,
        permissions: formState.permissions,
        isActive: formState.isActive,
        newPassword: formState.newPassword || null
      })
    } else {
      await api.post('/users', {
        username: formState.username,
        password: formState.password,
        fullName: formState.fullName,
        role: formState.role,
        permissions: formState.permissions
      })
    }

    message.success('Đã lưu tài khoản')
    modalOpen.value = false
    await loadUsers()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được tài khoản')
  }
}

const removeUser = async (record: any) => {
  try {
    await api.delete(`/users/${record.id}`)
    message.success('Đã xóa tài khoản')
    await loadUsers()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không xóa được tài khoản')
  }
}

onMounted(loadUsers)
</script>

<template>
  <div class="page-stack">
    <div class="page-title">
      <div>
        <h2>Tài khoản</h2>
        <p>Tạo nhân viên và cấp quyền theo màn hình.</p>
      </div>
      <a-button type="primary" @click="openCreate">Thêm tài khoản</a-button>
    </div>

    <a-card>
      <div class="table-wrap">
        <a-table :data-source="users" :loading="loading" row-key="id">
          <a-table-column title="Tên đăng nhập" data-index="username" key="username" />
          <a-table-column title="Tên nhân viên" data-index="fullName" key="fullName" />
          <a-table-column title="Vai trò" data-index="role" key="role" />
          <a-table-column title="Trạng thái" key="isActive">
            <template #default="{ record }">
              <a-tag :color="record.isActive ? 'green' : 'red'">{{ record.isActive ? 'Đang dùng' : 'Đã khóa' }}</a-tag>
            </template>
          </a-table-column>
          <a-table-column title="Thao tác" key="action">
            <template #default="{ record }">
              <a-space wrap>
                <a-button size="small" @click="openEdit(record)">Sửa</a-button>
                <a-popconfirm
                  v-if="canDeleteUsers && record.username !== authStore.user?.username"
                  title="Xóa tài khoản này?"
                  @confirm="removeUser(record)"
                >
                  <a-button size="small" danger>Xóa</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </a-table-column>
        </a-table>
      </div>
    </a-card>

    <a-modal v-model:open="modalOpen" title="Tài khoản nhân viên" ok-text="Lưu" cancel-text="Hủy" @ok="saveUser">
      <a-form layout="vertical">
        <a-form-item label="Tên đăng nhập" required>
          <a-input v-model:value="formState.username" :disabled="!!editingId" />
        </a-form-item>
        <a-form-item v-if="!editingId" label="Mật khẩu" required>
          <a-input-password v-model:value="formState.password" />
        </a-form-item>
        <a-form-item v-else label="Mật khẩu mới">
          <a-input-password v-model:value="formState.newPassword" placeholder="Bỏ trống nếu không đổi" />
        </a-form-item>
        <a-form-item label="Tên nhân viên">
          <a-input v-model:value="formState.fullName" />
        </a-form-item>
        <a-form-item label="Vai trò">
          <a-select v-model:value="formState.role">
            <a-select-option value="Admin">Admin</a-select-option>
            <a-select-option value="Staff">Nhân viên</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="Quyền">
          <a-checkbox-group v-model:value="formState.permissions" :options="screens" class="permission-grid" />
        </a-form-item>
        <a-form-item v-if="editingId" label="Trạng thái">
          <a-switch v-model:checked="formState.isActive" checked-children="Mở" un-checked-children="Khóa" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>
