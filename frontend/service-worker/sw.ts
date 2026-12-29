/// <reference lib="webworker" />

import { cleanupOutdatedCaches, precacheAndRoute } from 'workbox-precaching'

declare let self: ServiceWorkerGlobalScope & {
  __WB_MANIFEST: Array<{
    revision: string | null
    url: string
  }>
}

type PushNotificationPayload = {
  title?: string
  body?: string
  tag?: string
  url?: string
  orderId?: number
  orderCode?: string
  status?: string
}

precacheAndRoute(self.__WB_MANIFEST)
cleanupOutdatedCaches()

self.addEventListener('push', (event) => {
  const payload = parsePayload(event.data)
  const title = payload.title || 'Tiệm Bánh Hihi'

  event.waitUntil(
    self.registration.showNotification(title, {
      body: payload.body || 'Có cập nhật mới.',
      tag: payload.tag || 'flower-shop-notification',
      data: {
        url: payload.url || '/orders',
        orderId: payload.orderId,
        orderCode: payload.orderCode,
        status: payload.status
      },
      badge: '/pwa-192x192.png',
      icon: '/pwa-192x192.png'
    })
  )
})

self.addEventListener('notificationclick', (event) => {
  event.notification.close()

  const targetUrl = typeof event.notification.data?.url === 'string'
    ? event.notification.data.url
    : '/orders'

  event.waitUntil(openOrFocusClient(targetUrl))
})

function parsePayload(data: PushMessageData | null): PushNotificationPayload
{
  if (!data) {
    return {}
  }

  try {
    return data.json() as PushNotificationPayload
  }
  catch {
    return {
      body: data.text()
    }
  }
}

async function openOrFocusClient(targetUrl: string)
{
  const clientList = await self.clients.matchAll({
    type: 'window',
    includeUncontrolled: true
  })

  const absoluteUrl = new URL(targetUrl, self.location.origin).toString()

  for (const client of clientList) {
    if ('focus' in client) {
      await client.navigate(absoluteUrl)
      return client.focus()
    }
  }

  if (self.clients.openWindow) {
    return self.clients.openWindow(absoluteUrl)
  }

  return undefined
}
