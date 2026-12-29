export const useAuthorize = () => {
  const authStore = useAuthStore()

  const canPermission = (permission: string) => {
    const permissions = authStore.user?.permissions || []
    return authStore.user?.role === 'Admin' || permissions.includes(permission)
  }

  const canAnyPermission = (permissions: string[]) => permissions.some((permission) => canPermission(permission))

  return {
    canPermission,
    canAnyPermission
  }
}
