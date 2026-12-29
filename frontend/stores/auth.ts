import { defineStore } from 'pinia'

type UserProfile = {
  username: string
  fullName?: string | null
  role: string
  permissions: string[]
}

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: '' as string,
    user: null as UserProfile | null
  }),
  actions: {
    hydrate() {
      if (!process.client) {
        return
      }

      this.token = localStorage.getItem('flower_token') || ''
      const userJson = localStorage.getItem('flower_user')
      this.user = userJson ? JSON.parse(userJson) : null
    },
    async login(username: string, password: string) {
      const api = useApi()
      const { data } = await api.post('/auth/login', { username, password })

      this.token = data.token
      this.user = {
        username: data.username,
        fullName: data.fullName,
        role: data.role,
        permissions: data.permissions || []
      }

      if (process.client) {
        localStorage.setItem('flower_token', data.token)
        localStorage.setItem('flower_user', JSON.stringify(this.user))
      }
    },
    clearSession() {
      this.token = ''
      this.user = null
      if (process.client) {
        localStorage.removeItem('flower_token')
        localStorage.removeItem('flower_user')
      }
    },
    forceLogout() {
      this.clearSession()
      if (process.client && window.location.pathname !== '/login') {
        navigateTo('/login')
      }
    },
    logout() {
      this.clearSession()
      navigateTo('/login')
    }
  }
})
