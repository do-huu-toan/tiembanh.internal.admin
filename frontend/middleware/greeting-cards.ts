export default defineNuxtRouteMiddleware(() => {
  if (process.server) {
    return
  }

  const authStore = useAuthStore()
  authStore.hydrate()
  if (authStore.user?.role !== 'Admin' && !(authStore.user?.permissions || []).includes('greeting-cards')) {
    return navigateTo('/dashboard')
  }
})

