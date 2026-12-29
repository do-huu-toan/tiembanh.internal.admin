<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const route = useRoute()
const api = useApi()
const { canPermission } = useAuthorize()
const assetBase = useRuntimeConfig().public.assetBase
const orders = ref<any[]>([])
const total = ref(0)
const loading = ref(false)
const loadingMore = ref(false)
const loadMoreTrigger = ref<HTMLElement | null>(null)
const activeTab = ref('ALL')
const previewOpen = ref(false)
const previewImages = ref<string[]>([])
const previewIndex = ref(0)
const importModalOpen = ref(false)
const importPreviewModalOpen = ref(false)
const importPreviewLoading = ref(false)
const importingOrders = ref(false)
const importFileName = ref('')
const importRows = ref<any[]>([])
const completionModalOpen = ref(false)
const completing = ref(false)
const completionOrder = ref<any>(null)
const completionPaymentAmount = ref(0)
const completionPaymentMethod = ref('CASH')
const filters = reactive({
  keyword: '',
  deliveryDate: undefined as string | undefined,
  deliveryFrom: undefined as string | undefined,
  deliveryTo: undefined as string | undefined,
  deliveryType: undefined as string | undefined,
  page: 1,
  pageSize: 10
})
let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null
let loadMoreScrollFrame: number | null = null

const tabs = [
  { key: 'ALL', label: 'Tất cả' },
  { key: 'PENDING_APPROVAL', label: 'Chờ duyệt' },
  { key: 'CREATED', label: 'Đã tạo' },
  { key: 'PROCESSING', label: 'Đang xử lý' },
  { key: 'DELIVERED', label: 'Đã giao' },
  { key: 'COMPLETED', label: 'Hoàn thành' }
]

const statusText: Record<string, string> = {
  PENDING_APPROVAL: 'Chờ duyệt',
  CREATED: 'Đã tạo',
  PROCESSING: 'Đang xử lý',
  DELIVERED: 'Đã giao',
  COMPLETED: 'Hoàn thành',
  CANCELLED: 'Đã hủy'
}
const paymentMethodText: Record<string, string> = {
  CASH: 'Tiền mặt',
  BANK_TRANSFER: 'Chuyển khoản'
}
const orderSourceText: Record<string, string> = {
  ZALO: 'Zalo',
  INSTAGRAM: 'Instagram',
  TIKTOK: 'TikTok',
  WALK_IN: 'Vãng lai',
  OTHER: 'Khác'
}
const deliveryTypeFilterOptions = [
  { label: 'Tất cả hình thức', value: '' },
  ...orderDeliveryTypeOptions.map((option) => ({ label: option.label, value: option.value })),
  { label: ORDER_DELIVERY_TYPE_UNSET_LABEL, value: 'NONE' }
]
const orderSkeletonRows = [1, 2, 3]
const lazyLoadOffset = 900

const canDeleteOrders = computed(() => canPermission('orders-delete'))

const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const imageUrl = (url: string) => `${assetBase}${url}`
const orderPreviewThumbnail = (order: any, index = 0) =>
  order.previewThumbnailUrls?.[index] || order.previewImageUrls?.[index]
const orderOutstandingAmount = (record: any) => Math.max(Number(record?.totalAmount || 0) - Number(record?.totalPaidAmount || 0), 0)
const orderImportTemplateUrl = '/templates/import-order-template.xlsx'
const hasDeliveryRangeFilter = computed(() => !!filters.deliveryFrom || !!filters.deliveryTo)
const hasMoreOrders = computed(() => orders.value.length < total.value)
const deliveryRangeSummary = computed(() => {
  if (!hasDeliveryRangeFilter.value) {
    return ''
  }

  if (filters.deliveryFrom && filters.deliveryTo) {
    return `Đang lọc ngày giao từ ${filters.deliveryFrom} đến ${filters.deliveryTo}`
  }

  return `Đang lọc ngày giao từ ${filters.deliveryFrom || filters.deliveryTo}`
})

const applyQueryFilters = () => {
  const query = route.query
  activeTab.value = typeof query.status === 'string' ? query.status : 'ALL'
  filters.deliveryDate = typeof query.deliveryDate === 'string' ? query.deliveryDate : undefined
  filters.deliveryFrom = typeof query.deliveryFrom === 'string' ? query.deliveryFrom : undefined
  filters.deliveryTo = typeof query.deliveryTo === 'string' ? query.deliveryTo : undefined
  filters.deliveryType = typeof query.deliveryType === 'string' ? query.deliveryType : undefined
}

const loadOrders = async (append = false) => {
  if (append) {
    if (loading.value || loadingMore.value || !hasMoreOrders.value) {
      return
    }
    loadingMore.value = true
  } else {
    loading.value = true
    filters.page = 1
    orders.value = []
  }

  try {
    const nextPage = append ? filters.page + 1 : 1
    const params = {
      ...filters,
      page: nextPage,
      status: activeTab.value === 'ALL' ? undefined : activeTab.value
    }
    const { data } = await api.get('/orders/paged', { params })
    orders.value = append ? [...orders.value, ...data.items] : data.items
    total.value = data.total
    filters.page = data.page || nextPage
  } finally {
    if (append) {
      loadingMore.value = false
    } else {
      loading.value = false
    }
  }
}

const loadMoreOrders = async () => {
  await loadOrders(true)
}

const checkLazyLoadPosition = () => {
  if (
    !import.meta.client ||
    loading.value ||
    loadingMore.value ||
    !hasMoreOrders.value
  ) {
    return
  }

  const trigger = loadMoreTrigger.value
  if (!trigger) {
    return
  }

  const triggerTop = trigger.getBoundingClientRect().top
  if (triggerTop <= window.innerHeight + lazyLoadOffset) {
    loadMoreOrders()
  }
}

const scheduleLazyLoadCheck = () => {
  if (!import.meta.client || loadMoreScrollFrame !== null) {
    return
  }

  loadMoreScrollFrame = window.requestAnimationFrame(() => {
    loadMoreScrollFrame = null
    checkLazyLoadPosition()
  })
}

const handleLazyLoadScroll = () => {
  scheduleLazyLoadCheck()
}

const patchStatus = async (record: any, status: string, completionPaymentAmount?: number, completionPaymentMethod?: string) => {
  await api.patch(`/orders/${record.id}/status`, { status, completionPaymentAmount, completionPaymentMethod })
}

const clearDeliveryRangeFilter = async () => {
  filters.deliveryFrom = undefined
  filters.deliveryTo = undefined
  await navigateTo({
    path: '/orders',
    query: {
      ...route.query,
      deliveryFrom: undefined,
      deliveryTo: undefined
    }
  })
}

const handleDeliveryDateChange = async (event: Event) => {
  const value = (event.target as HTMLInputElement).value
  filters.deliveryDate = value || undefined
  await loadOrders()
}

const handleDeliveryTypeChange = async (value: string) => {
  await navigateTo({
    path: '/orders',
    query: {
      ...route.query,
      deliveryType: value || undefined
    }
  })
}

const updateStatus = async (record: any, status: string) => {
  const outstandingAmount = orderOutstandingAmount(record)
  if (status === 'COMPLETED' && record.status !== 'COMPLETED' && outstandingAmount > 0) {
    completionOrder.value = record
    completionPaymentAmount.value = outstandingAmount
    completionPaymentMethod.value = record.depositPaymentMethod || 'CASH'
    completionModalOpen.value = true
    return
  }

  try {
    await patchStatus(record, status)
    message.success('Đã cập nhật trạng thái')
    await loadOrders()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không đổi được trạng thái')
  }
}

const confirmCompleteOrder = async () => {
  if (!completionOrder.value) return
  completing.value = true
  try {
    await patchStatus(completionOrder.value, 'COMPLETED', completionPaymentAmount.value, completionPaymentMethod.value)
    message.success('Đã hoàn thành đơn hàng')
    completionModalOpen.value = false
    completionOrder.value = null
    await loadOrders()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không hoàn thành được đơn hàng')
  } finally {
    completing.value = false
  }
}

const removeOrder = async (record: any) => {
  try {
    await api.delete(`/orders/${record.id}`)
    message.success('Đã xóa đơn hàng')
    await loadOrders()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không xóa được đơn hàng')
  }
}

const triggerImportUpload = () => {
  document.getElementById('order-import-upload')?.click()
}

const parseFileName = (contentDisposition?: string) => {
  if (!contentDisposition) return 'order-import-errors.xlsx'
  const utf8Match = contentDisposition.match(/filename\*=UTF-8''([^;]+)/i)
  if (utf8Match?.[1]) {
    return decodeURIComponent(utf8Match[1])
  }

  const basicMatch = contentDisposition.match(/filename="?([^"]+)"?/i)
  return basicMatch?.[1] || 'order-import-errors.xlsx'
}

const downloadBlobFile = (blob: Blob, fileName: string) => {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

const handleImportFileChange = async (event: Event) => {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return

  importPreviewLoading.value = true
  try {
    const formData = new FormData()
    formData.append('file', file)

    const response = await api.post('/orders/import-preview', formData, {
      responseType: 'blob'
    })

    const contentType = response.headers['content-type'] || ''
    if (contentType.includes('application/json')) {
      const preview = JSON.parse(await response.data.text())
      importRows.value = preview.rows || []
      importFileName.value = preview.fileName || file.name
      importModalOpen.value = false
      importPreviewModalOpen.value = true
      message.success(`Preview thành công ${preview.totalRows || importRows.value.length} đơn hàng`)
      return
    }

    const fileName = parseFileName(response.headers['content-disposition'])
    downloadBlobFile(response.data, fileName)
    message.error('File import có lỗi. Hệ thống đã tải xuống file Excel kèm cột Error.')
  } catch (error: any) {
    const blob = error?.response?.data
    const contentType = error?.response?.headers?.['content-type'] || ''
    if (blob instanceof Blob && !contentType.includes('application/json')) {
      const fileName = parseFileName(error?.response?.headers?.['content-disposition'])
      downloadBlobFile(blob, fileName)
      message.error('File import có lỗi. Hệ thống đã tải xuống file Excel kèm cột Error.')
    } else {
      message.error('Không preview được file import')
    }
  } finally {
    input.value = ''
    importPreviewLoading.value = false
  }
}

const submitImportedOrders = async () => {
  if (!importRows.value.length) {
    message.warning('Chưa có dữ liệu preview để import')
    return
  }

  importingOrders.value = true
  try {
    const { data } = await api.post('/orders/import', {
      rows: importRows.value
    })
    message.success(`Đã import ${data.importedCount || importRows.value.length} đơn hàng`)
    importPreviewModalOpen.value = false
    importRows.value = []
    importFileName.value = ''
    await loadOrders()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không import được đơn hàng')
  } finally {
    importingOrders.value = false
  }
}

const openPreview = (images: string[], index = 0) => {
  if (!images?.length) return
  previewImages.value = images
  previewIndex.value = index
  previewOpen.value = true
}

watch(activeTab, async () => {
  await loadOrders()
})
watch(() => route.query, async () => {
  applyQueryFilters()
  await loadOrders()
})

watch(() => filters.keyword, () => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer)
  }

  searchDebounceTimer = setTimeout(() => {
    loadOrders()
  }, 300)
})

onMounted(async () => {
  applyQueryFilters()
  await loadOrders()
  window.addEventListener('scroll', handleLazyLoadScroll, { passive: true })
  document.addEventListener('scroll', handleLazyLoadScroll, true)
})

onBeforeUnmount(() => {
  window.removeEventListener('scroll', handleLazyLoadScroll)
  document.removeEventListener('scroll', handleLazyLoadScroll, true)
  if (loadMoreScrollFrame !== null) {
    window.cancelAnimationFrame(loadMoreScrollFrame)
  }
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer)
  }
})
</script>

<template>
  <div class="page-stack order-management-page">
    <div class="page-title">
      <div>
        <h2>Đơn hàng</h2>
        <p>Theo dõi đơn theo trạng thái và lịch giao.</p>
      </div>
      <a-space wrap>
        <a-button @click="importModalOpen = true">Import đơn hàng</a-button>
        <NuxtLink to="/orders/new">
          <a-button type="primary">Tạo đơn</a-button>
        </NuxtLink>
      </a-space>
    </div>

    <a-card class="compact-card">
      <a-tabs v-model:active-key="activeTab" class="status-tabs">
        <a-tab-pane v-for="tab in tabs" :key="tab.key" :tab="tab.label" />
      </a-tabs>

      <div class="toolbar filter-grid order-filters">
        <a-input
          v-model:value="filters.keyword"
          class="search-input"
          placeholder="Mã đơn, khách hàng, nguồn đơn"
          allow-clear
          @pressEnter="loadOrders"
        />
        <a-input
          v-model:value="filters.deliveryDate"
          type="date"
          addon-before="Ngày giao"
          allow-clear
          @change="handleDeliveryDateChange"
        />
        <a-select
          :value="filters.deliveryType || ''"
          :options="deliveryTypeFilterOptions"
          placeholder="Hình thức giao"
          @change="handleDeliveryTypeChange"
        />
      </div>
      <a-alert
        v-if="hasDeliveryRangeFilter"
        type="info"
        show-icon
        :message="deliveryRangeSummary"
        style="margin-top: 12px"
      >
        <template #action>
          <a-button size="small" @click="clearDeliveryRangeFilter">Bỏ lọc</a-button>
        </template>
      </a-alert>
    </a-card>

    <a-card>
      <div v-if="loading" class="order-card-list">
        <article v-for="row in orderSkeletonRows" :key="row" class="order-list-card order-list-card-skeleton">
          <div class="order-list-cover order-list-cover-skeleton">
            <a-skeleton-image active />
          </div>
          <div class="order-list-body">
            <a-skeleton active :paragraph="{ rows: 3 }" />
          </div>
        </article>
      </div>
      <template v-else>
        <div class="order-card-list">
          <article v-for="order in orders" :key="order.id" class="order-list-card">
            <button class="order-list-cover" type="button" @click="openPreview(order.previewImageUrls || [])">
                <img
                  v-if="order.previewImageUrls?.length"
                  :src="imageUrl(orderPreviewThumbnail(order, 0))"
                  alt="Ảnh đơn hàng"
                  loading="lazy"
                  decoding="async"
                />
                <span v-else>Không ảnh</span>
              </button>

              <div class="order-list-body">
                <div class="order-list-head">
                  <div>
                    <strong>{{ order.orderCode }}</strong>
                    <p>{{ order.customerName }} - {{ orderSourceText[order.orderSource] || order.orderSource || 'Vãng lai' }}</p>
                  </div>
                  <div class="order-list-tags">
                    <a-tag color="blue">{{ statusText[order.status] || order.status }}</a-tag>
                    <a-tag v-if="order.deliveryType" :color="orderDeliveryTypeColor(order.deliveryType)">
                      {{ orderDeliveryTypeLabel(order.deliveryType) }}
                    </a-tag>
                  </div>
                </div>

                <div class="order-list-meta">
                  <span>Giao: {{ order.deliveryTime ? new Date(order.deliveryTime).toLocaleString('vi-VN') : '-' }}</span>
                  <strong>{{ money(order.totalAmount) }}</strong>
                </div>

                <div v-if="order.previewImageUrls?.length > 1" class="order-thumb-row">
                  <button
                    v-for="(url, index) in order.previewImageUrls.slice(0, 4)"
                    :key="url"
                    class="order-thumb-button"
                    type="button"
                    @click="openPreview(order.previewImageUrls, index)"
                  >
                    <img :src="imageUrl(orderPreviewThumbnail(order, index))" class="order-thumb" loading="lazy" decoding="async" />
                  </button>
                </div>

                <div class="record-actions">
                  <NuxtLink :to="`/orders/${order.id}`"><a-button size="small">Chi tiết</a-button></NuxtLink>
                  <a-select :value="order.status" size="small" :disabled="order.status === 'COMPLETED'" @change="(value: string) => updateStatus(order, value)">
                    <a-select-option value="PENDING_APPROVAL">Chờ duyệt</a-select-option>
                    <a-select-option value="CREATED">Đã tạo</a-select-option>
                    <a-select-option value="PROCESSING">Đang xử lý</a-select-option>
                    <a-select-option value="DELIVERED">Đã giao</a-select-option>
                    <a-select-option value="COMPLETED">Hoàn thành</a-select-option>
                    <a-select-option value="CANCELLED">Đã hủy</a-select-option>
                  </a-select>
                  <a-popconfirm v-if="canDeleteOrders" title="Xóa đơn hàng này?" @confirm="removeOrder(order)">
                    <a-button size="small" danger>Xóa</a-button>
                  </a-popconfirm>
                </div>
              </div>
          </article>
        </div>
        <a-empty v-if="orders.length === 0" description="Chưa có đơn hàng" />
      </template>
      <div
        v-if="orders.length && hasMoreOrders"
        ref="loadMoreTrigger"
        class="lazy-load-sentinel"
      >
        <article v-if="loadingMore" class="order-list-card order-list-card-skeleton lazy-load-skeleton">
          <div class="order-list-cover order-list-cover-skeleton">
            <a-skeleton-image active />
          </div>
          <div class="order-list-body">
            <a-skeleton active :paragraph="{ rows: 2 }" />
          </div>
        </article>
      </div>
    </a-card>

    <a-modal v-model:open="previewOpen" :footer="null" width="min(920px, 96vw)" centered class="image-preview-modal">
      <div class="image-preview-box">
        <img v-if="previewImages.length" :src="imageUrl(previewImages[previewIndex])" alt="Ảnh đơn hàng" decoding="async" />
        <div v-if="previewImages.length > 1" class="image-preview-thumbs">
          <button
            v-for="(url, index) in previewImages"
            :key="url"
            type="button"
            :class="{ active: previewIndex === index }"
            @click="previewIndex = index"
          >
            <img :src="imageUrl(url)" loading="lazy" decoding="async" />
          </button>
        </div>
      </div>
    </a-modal>

    <a-modal
      v-model:open="completionModalOpen"
      title="Hoàn thành đơn hàng"
      ok-text="Hoàn thành"
      cancel-text="Hủy"
      :confirm-loading="completing"
      @ok="confirmCompleteOrder"
    >
      <a-form layout="vertical">
        <a-form-item label="Tiền khách trả nốt" required>
          <a-input-number
            v-model:value="completionPaymentAmount"
            :min="0"
            :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
            :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
            style="width: 100%"
          />
        </a-form-item>
        <a-form-item label="Phương thức thanh toán" required>
          <a-segmented
            v-model:value="completionPaymentMethod"
            block
            :options="[
              { label: 'Tiền mặt', value: 'CASH' },
              { label: 'Chuyển khoản', value: 'BANK_TRANSFER' }
            ]"
          />
        </a-form-item>
        <p v-if="completionOrder" class="muted-text">
          Số tiền còn lại: {{ money(orderOutstandingAmount(completionOrder)) }}
        </p>
      </a-form>
    </a-modal>

    <a-modal v-model:open="importModalOpen" title="Import đơn hàng" :footer="null" width="min(680px, 94vw)">
      <div class="page-stack">
        <a-alert
          type="info"
          show-icon
          message="Mỗi dòng trong file tương ứng một đơn hàng. Hệ thống sẽ preview trước khi import vào database."
        />
        <a-space wrap>
          <a :href="orderImportTemplateUrl" download="Import_Order_Template.xlsx">
            <a-button>Tải template import</a-button>
          </a>
          <a-button type="primary" :loading="importPreviewLoading" @click="triggerImportUpload">Chọn file để preview</a-button>
        </a-space>
        <input
          id="order-import-upload"
          type="file"
          accept=".xlsx,.xls"
          style="display: none"
          @change="handleImportFileChange"
        />
      </div>
    </a-modal>

    <a-modal
      v-model:open="importPreviewModalOpen"
      title="Preview import đơn hàng"
      ok-text="Import"
      cancel-text="Đóng"
      width="min(1200px, 96vw)"
      :confirm-loading="importingOrders"
      @ok="submitImportedOrders"
    >
      <div class="page-stack">
        <a-alert
          type="success"
          show-icon
          :message="`${importRows.length} đơn hàng sẵn sàng import${importFileName ? ` từ file ${importFileName}` : ''}.`"
        />

        <div class="table-wrap">
          <a-table :data-source="importRows" :pagination="{ pageSize: 10 }" row-key="rowNumber" size="small" :scroll="{ x: 1400 }">
            <a-table-column title="Dòng" data-index="rowNumber" key="rowNumber" width="80" />
            <a-table-column title="Nguồn" data-index="orderSource" key="orderSource" width="140" />
            <a-table-column title="Khách hàng" data-index="customerName" key="customerName" width="180" />
            <a-table-column title="Địa chỉ" data-index="customerAddress" key="customerAddress" width="180" />
            <a-table-column title="Sản phẩm" data-index="productName" key="productName" width="180" />
            <a-table-column title="Trạng thái" key="status" width="120">
              <template #default="{ record }">{{ statusText[record.status] || record.status }}</template>
            </a-table-column>
            <a-table-column title="Ngày tạo" key="createdAt" width="180">
              <template #default="{ record }">{{ new Date(record.createdAt).toLocaleString('vi-VN') }}</template>
            </a-table-column>
            <a-table-column title="Ngày giao" key="deliveryTime" width="180">
              <template #default="{ record }">{{ record.deliveryTime ? new Date(record.deliveryTime).toLocaleString('vi-VN') : '-' }}</template>
            </a-table-column>
            <a-table-column title="Tổng tiền" key="totalAmount" width="140">
              <template #default="{ record }">{{ money(record.totalAmount) }}</template>
            </a-table-column>
            <a-table-column title="Cọc" key="depositAmount" width="140">
              <template #default="{ record }">{{ money(record.depositAmount) }}</template>
            </a-table-column>
            <a-table-column title="Còn lại" key="remainingAmount" width="140">
              <template #default="{ record }">{{ money(record.remainingAmount) }}</template>
            </a-table-column>
            <a-table-column title="Thanh toán nốt" key="completionPaymentAmount" width="160">
              <template #default="{ record }">{{ money(record.completionPaymentAmount) }}</template>
            </a-table-column>
            <a-table-column title="Tổng đã thanh toán" key="totalPaidAmount" width="170">
              <template #default="{ record }">{{ money(record.totalPaidAmount) }}</template>
            </a-table-column>
            <a-table-column title="TT cọc" key="depositPaymentMethod" width="130">
              <template #default="{ record }">{{ paymentMethodText[record.depositPaymentMethod] || record.depositPaymentMethod }}</template>
            </a-table-column>
            <a-table-column title="TT nốt" key="completionPaymentMethod" width="130">
              <template #default="{ record }">{{ record.completionPaymentMethod ? (paymentMethodText[record.completionPaymentMethod] || record.completionPaymentMethod) : '-' }}</template>
            </a-table-column>
            <a-table-column title="Ghi chú" data-index="note" key="note" width="220" />
          </a-table>
        </div>
      </div>
    </a-modal>
  </div>
</template>
