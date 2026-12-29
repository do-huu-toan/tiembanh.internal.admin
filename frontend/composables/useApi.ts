import axios from 'axios'

export function useApi() {
  const config = useRuntimeConfig()
  const authStore = useAuthStore()

  const api = axios.create({
    baseURL: config.public.apiBase
  })

  api.interceptors.request.use((request) => {
    if (process.client) {
      const token = localStorage.getItem('flower_token')
      if (token) {
        request.headers.Authorization = `Bearer ${token}`
      }
    }

    return request
  })

  api.interceptors.response.use(
    (response) => response,
    (error) => {
      if (error.response?.status === 413) {
        error.response.data = 'Tổng dung lượng ảnh vượt quá giới hạn 50 MB.'
      }

      if (process.client && error.response?.status === 401) {
        authStore.forceLogout()
      }

      return Promise.reject(error)
    }
  )

  return api
}
