export default defineNuxtRouteMiddleware((to) => {
  if (process.server) {
    return
  }

  const token = localStorage.getItem('flower_token')
  if (!token && to.path !== '/login') {
    return navigateTo('/login')
  }

  if (token && to.path === '/login') {
    return navigateTo('/dashboard')
  }
})
