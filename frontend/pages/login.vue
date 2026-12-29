<script setup lang="ts">
definePageMeta({
  middleware: ['auth']
})

const authStore = useAuthStore()
const formState = reactive({
  username: '',
  password: ''
})
const loading = ref(false)
const errorMessage = ref('')

const submit = async () => {
  if (loading.value) {
    return
  }

  loading.value = true
  errorMessage.value = ''

  try {
    await authStore.login(formState.username, formState.password)
    await navigateTo('/dashboard')
  } catch (error: any) {
    errorMessage.value = error?.response?.data || 'Đăng nhập thất bại.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="login-page">
    <div class="login-panel">
      <div class="login-copy">
        <div class="brand-block login-brand">
          <div class="brand-mark" aria-hidden="true">
            <span></span>
          </div>
          <div>
            <h1>Tiệm Bánh Hihi</h1>
            <span>Tiệm Bánh Hihi</span>
          </div>
        </div>
        <p>Quản lý sản phẩm, đơn hàng và thu chi cho shop bánh.</p>
      </div>

      <a-card :bordered="false" class="login-card">
        <a-alert v-if="errorMessage" :message="errorMessage" type="error" show-icon class="mb-16" />
        <a-form layout="vertical" :model="formState">
          <a-form-item label="Tên đăng nhập">
            <a-input
              v-model:value="formState.username"
              size="large"
              placeholder="Nhập tên đăng nhập"
              @pressEnter="submit"
            />
          </a-form-item>
          <a-form-item label="Mật khẩu">
            <a-input-password
              v-model:value="formState.password"
              size="large"
              placeholder="Nhập mật khẩu"
              @pressEnter="submit"
            />
          </a-form-item>
          <a-button type="primary" block size="large" :loading="loading" @click="submit">
            Đăng nhập
          </a-button>
        </a-form>
      </a-card>
    </div>
  </div>
</template>
