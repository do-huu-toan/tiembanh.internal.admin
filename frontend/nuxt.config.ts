import { webcrypto } from 'node:crypto'

if (!globalThis.crypto) {
  globalThis.crypto = webcrypto as Crypto
}

export default defineNuxtConfig({
  ssr: false,
  devtools: { enabled: false },
  css: ['ant-design-vue/dist/reset.css', '~/assets/css/main.css'],
  modules: ['@pinia/nuxt', '@vite-pwa/nuxt'],

  runtimeConfig: {
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://localhost:5081/api',
      assetBase: process.env.NUXT_PUBLIC_ASSET_BASE || 'http://localhost:5081',
      webPushVapidPublicKey:
        process.env.NUXT_PUBLIC_WEB_PUSH_VAPID_PUBLIC_KEY ||
        'BMtNsoqJ3afoClWmEfVLlgaXhxp8x_OvD3Mq4_ltSPSdh2roZVwIyuzoRI0SLE6eYdHPwWMyhk7nQ8KRf5DTMic'
    }
  },

  typescript: {
    strict: true
  },

  app: {
    head: {
      title: 'Tiệm Bánh Hihi',
      meta: [
        { name: 'viewport', content: 'width=device-width, initial-scale=1' },
        { name: 'theme-color', content: '#8A9A86' },
        { name: 'apple-mobile-web-app-capable', content: 'yes' },
        { name: 'apple-mobile-web-app-status-bar-style', content: 'default' },
        { name: 'apple-mobile-web-app-title', content: 'Tiệm Bánh Hihi' }
      ],
      link: [
        { rel: 'manifest', href: '/manifest.webmanifest' },
        { rel: 'apple-touch-icon', href: '/pwa-192x192.png' }
      ]
    }
  },

  pwa: {
    strategies: 'injectManifest',
    srcDir: 'service-worker',
    filename: 'sw.ts',
    registerType: 'autoUpdate',
    includeAssets: ['favicon.ico', 'robots.txt'],
    manifest: {
      id: '/',
      name: 'Tiệm Bánh Hihi',
      short_name: 'Tiệm Bánh Hihi',
      description: 'Tiệm Bánh Hihi quản lý sản phẩm, đơn hàng, khách hàng và thu chi.',
      lang: 'vi',
      start_url: '/',
      scope: '/',
      display: 'standalone',
      orientation: 'portrait-primary',
      theme_color: '#8A9A86',
      background_color: '#FDFBF7',
      categories: ['business', 'productivity'],
      icons: [
        {
          src: '/pwa-192x192.png',
          sizes: '192x192',
          type: 'image/png',
          purpose: 'any'
        },
        {
          src: '/pwa-512x512.png',
          sizes: '512x512',
          type: 'image/png',
          purpose: 'any'
        },
        {
          src: '/maskable-512x512.png',
          sizes: '512x512',
          type: 'image/png',
          purpose: 'maskable'
        }
      ]
    },
    injectManifest: {
      globPatterns: ['**/*.{js,css,html,png,svg,ico,json,txt}']
    },
    devOptions: {
      enabled: false
    }
  },

  compatibilityDate: '2026-06-01'
})
