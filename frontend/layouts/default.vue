<script setup lang="ts">
import {
  AppstoreOutlined,
  BellOutlined,
  ClockCircleOutlined,
  DashboardOutlined,
  GiftOutlined,
  LogoutOutlined,
  SearchOutlined,
  SettingOutlined,
  ShoppingCartOutlined,
  TeamOutlined,
  UserOutlined,
  WalletOutlined
} from '@ant-design/icons-vue'
import { message } from 'ant-design-vue'

const route = useRoute()
const api = useApi()
const config = useRuntimeConfig()
const authStore = useAuthStore()
const { canPermission } = useAuthorize()
const pushSupported = ref(false)
const notificationPermission = ref<NotificationPermission>('default')
const isPushSubscribed = ref(false)
const isSyncingPush = ref(false)
const pushEndpoint = ref('')

const navItems = [
  { key: 'dashboard', label: 'Tổng quan', icon: DashboardOutlined, to: '/dashboard' },
  { key: 'products', label: 'Sản phẩm', icon: AppstoreOutlined, to: '/products' },
  { key: 'orders', label: 'Đơn hàng', icon: ShoppingCartOutlined, to: '/orders' },
  { key: 'cash-transactions', label: 'Thu chi', icon: WalletOutlined, to: '/cash-transactions' },
  { key: 'attendance', label: 'Chấm công', icon: ClockCircleOutlined, to: '/attendance' },
  { key: 'customers', label: 'Khách hàng', icon: TeamOutlined, to: '/customers' },
  { key: 'users', label: 'Tài khoản', icon: UserOutlined, to: '/users' },
  { key: 'greeting-cards', label: 'Thiệp điện tử', icon: GiftOutlined, to: '/greeting-cards' }
]

onMounted(async () => {
  authStore.hydrate()

  if (route.path === '/login' || !authStore.token) {
    return
  }

  await syncPushSubscriptionState()
})

const allowedItems = computed(() => {
  const permissions = authStore.user?.permissions || []
  if (authStore.user?.role === 'Admin' || permissions.length === 0) {
    return navItems
  }

  return navItems.filter((item) => canPermission(item.key))
})

const selectedKey = computed(() => {
  if (route.path.startsWith('/orders')) return 'orders'
  if (route.path.startsWith('/cash-transactions')) return 'cash-transactions'
  if (route.path.startsWith('/attendance')) return 'attendance'
  if (route.path.startsWith('/customers')) return 'customers'
  if (route.path.startsWith('/users')) return 'users'
  if (route.path.startsWith('/products')) return 'products'
  if (route.path.startsWith('/greeting-cards')) return 'greeting-cards'
  return 'dashboard'
})

const displayName = computed(() => authStore.user?.fullName || authStore.user?.username || 'Nhân viên')
const avatarText = computed(() => displayName.value.trim().slice(0, 1).toUpperCase())
const notificationTitle = computed(() => {
  if (!pushSupported.value) {
    return 'Trình duyệt chưa hỗ trợ thông báo'
  }

  if (isSyncingPush.value) {
    return 'Đang cập nhật thông báo đơn hàng'
  }

  if (isPushSubscribed.value) {
    return 'Tắt thông báo đơn hàng mới'
  }

  if (notificationPermission.value === 'denied') {
    return 'Trình duyệt đang chặn thông báo'
  }

  return 'Bật thông báo đơn hàng mới'
})

async function togglePushNotifications() {
  if (isSyncingPush.value) {
    return
  }

  if (!pushSupported.value) {
    message.warning('Trình duyệt hiện tại chưa hỗ trợ thông báo.')
    return
  }

  isSyncingPush.value = true

  try {
    const registration = await navigator.serviceWorker.ready
    const existingSubscription = await registration.pushManager.getSubscription()

    if (existingSubscription && isPushSubscribed.value) {
      await removeSubscriptionFromServer(existingSubscription.endpoint)
      await existingSubscription.unsubscribe()
      pushEndpoint.value = ''
      isPushSubscribed.value = false
      message.success('Đã tắt thông báo đơn hàng mới.')
      return
    }

    if (notificationPermission.value !== 'granted') {
      const permission = await Notification.requestPermission()
      notificationPermission.value = permission
      if (permission !== 'granted') {
        message.warning('Bạn cần cho phép thông báo để nhận đơn hàng mới.')
        return
      }
    }

    const subscription = existingSubscription ?? await registration.pushManager.subscribe({
      userVisibleOnly: true,
      applicationServerKey: urlBase64ToUint8Array(config.public.webPushVapidPublicKey)
    })

    await saveSubscriptionToServer(subscription)
    pushEndpoint.value = subscription.endpoint
    isPushSubscribed.value = true
    message.success('Đã bật thông báo đơn hàng mới.')
  }
  catch (error) {
    console.error(error)
    message.error('Không bật được thông báo đơn hàng mới.')
  }
  finally {
    isSyncingPush.value = false
  }
}

async function syncPushSubscriptionState() {
  if (!process.client || !('serviceWorker' in navigator) || !('PushManager' in window) || !('Notification' in window)) {
    pushSupported.value = false
    return
  }

  pushSupported.value = true
  notificationPermission.value = Notification.permission

  try {
    const registration = await navigator.serviceWorker.ready
    const subscription = await registration.pushManager.getSubscription()

    if (!subscription) {
      pushEndpoint.value = ''
      isPushSubscribed.value = false
      return
    }

    pushEndpoint.value = subscription.endpoint
    isPushSubscribed.value = true

    if (notificationPermission.value === 'granted') {
      await saveSubscriptionToServer(subscription)
    }
  }
  catch (error) {
    console.error(error)
  }
}

async function saveSubscriptionToServer(subscription: PushSubscription) {
  const subscriptionJson = subscription.toJSON()

  await api.post('/push-subscriptions', {
    endpoint: subscription.endpoint,
    p256dh: subscriptionJson.keys?.p256dh,
    auth: subscriptionJson.keys?.auth,
    expirationTime: subscription.expirationTime
  })
}

async function removeSubscriptionFromServer(endpoint: string) {
  await api.post('/push-subscriptions/unsubscribe', {
    endpoint
  })
}

function urlBase64ToUint8Array(base64String: string) {
  const padding = '='.repeat((4 - (base64String.length % 4)) % 4)
  const base64 = `${base64String}${padding}`.replace(/-/g, '+').replace(/_/g, '/')
  const rawData = window.atob(base64)
  const outputArray = new Uint8Array(rawData.length)

  for (let index = 0; index < rawData.length; index += 1) {
    outputArray[index] = rawData.charCodeAt(index)
  }

  return outputArray
}
</script>

<template>
  <div v-if="route.path === '/login'">
    <slot />
  </div>

  <div v-else class="app-shell">
    <aside class="sidebar desktop-only">
      <div class="brand-block">
        <div class="brand-mark" aria-hidden="true">
          <span></span>
        </div>
        <div>
          <h1>Tiệm Bánh Hihi</h1>
          <span>Tiệm Bánh Hihi</span>
        </div>
      </div>

      <p class="nav-section-title">Quản lý shop bánh</p>
      <a-menu mode="inline" :selected-keys="[selectedKey]">
        <a-menu-item v-for="item in allowedItems" :key="item.key">
          <NuxtLink :to="item.to" class="menu-link">
            <component :is="item.icon" />
            {{ item.label }}
          </NuxtLink>
        </a-menu-item>
      </a-menu>
    </aside>

    <main class="main-shell">
      <header class="header-bar">
        <div class="header-title">
          <p class="page-kicker">Hệ thống quản lý shop bánh</p>
          <strong>{{ navItems.find((item) => item.key === selectedKey)?.label || 'Tổng quan' }}</strong>
        </div>

        <div class="header-actions">
          <button class="icon-button desktop-only" type="button" aria-label="Tìm kiếm">
            <SearchOutlined />
          </button>
          <button class="icon-button desktop-only" type="button" aria-label="Cài đặt">
            <SettingOutlined />
          </button>
          <button
            class="icon-button"
            :class="{ 'icon-button-active': isPushSubscribed }"
            type="button"
            :title="notificationTitle"
            :aria-label="notificationTitle"
            :aria-pressed="isPushSubscribed"
            @click="togglePushNotifications"
          >
            <BellOutlined />
          </button>

          <a-dropdown trigger="click">
            <button class="user-chip" type="button">
              <a-avatar size="small" class="user-chip-avatar">{{ avatarText }}</a-avatar>
              <span class="user-chip-text">{{ displayName }}</span>
              <span class="user-chip-caret">⌄</span>
            </button>
            <template #overlay>
              <a-menu>
                <a-menu-item disabled>
                  {{ authStore.user?.role || 'Staff' }}
                </a-menu-item>
                <a-menu-divider />
                <a-menu-item @click="authStore.logout()">
                  <LogoutOutlined />
                  Đăng xuất
                </a-menu-item>
              </a-menu>
            </template>
          </a-dropdown>
        </div>
      </header>

      <div class="mobile-bottom-nav mobile-only">
        <NuxtLink v-for="item in allowedItems" :key="item.key" :to="item.to" :class="{ active: selectedKey === item.key }">
          <component :is="item.icon" />
          <span>{{ item.label }}</span>
        </NuxtLink>
      </div>

      <section class="content-area">
        <slot />
      </section>
    </main>
  </div>
</template>

<style scoped>
.icon-button-active {
  color: #ffffff;
  background: #8a9a86;
  border-color: #8a9a86;
}
</style>
