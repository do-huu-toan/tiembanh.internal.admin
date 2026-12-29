<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const route = useRoute()
const api = useApi()
const { compressImages } = useImageCompression()
const authStore = useAuthStore()
const assetBase = useRuntimeConfig().public.assetBase
const order = ref<any>(null)
const products = ref<any[]>([])
const loading = ref(false)
const saving = ref(false)
const editing = ref(false)
const imageType = ref('REFERENCE')
const errorMessage = ref('')
const completionModalOpen = ref(false)
const completionPaymentAmount = ref(0)
const completionPaymentMethod = ref('CASH')
const adjustmentModalOpen = ref(false)
const adjustmentSaving = ref(false)
const adjustmentActionLoadingId = ref<number | null>(null)
const deletingImageId = ref<number | null>(null)
const approvingPendingOrder = ref(false)

const getCurrentDateTimeLocal = () => {
  const now = new Date()
  const year = now.getFullYear()
  const month = `${now.getMonth() + 1}`.padStart(2, '0')
  const day = `${now.getDate()}`.padStart(2, '0')
  const hours = `${now.getHours()}`.padStart(2, '0')
  const minutes = `${now.getMinutes()}`.padStart(2, '0')
  return `${year}-${month}-${day}T${hours}:${minutes}`
}

const formState = reactive({
  orderSource: 'WALK_IN',
  deliveryType: undefined as string | undefined,
  customerName: 'Vãng lai',
  customerPhone: '',
  customerAddress: 'Tại cửa hàng',
  deliveryTime: getCurrentDateTimeLocal(),
  note: '',
  depositAmount: 0,
  depositPaymentMethod: 'CASH',
  status: 'CREATED',
  items: [] as Array<{ productId?: number, productName: string, quantity: number, unitPrice: number }>
})

const totalAmount = computed(() => formState.items.reduce((sum, item) => sum + item.quantity * item.unitPrice, 0))
const remainingAmount = computed(() => totalAmount.value - formState.depositAmount)
const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const imageUrl = (url?: string) => url ? `${assetBase}${url}` : ''
const imageTypeText = (value: string) => value === 'FINISHED' ? 'Ảnh thành phẩm' : 'Ảnh tham khảo'
const paymentMethodText = (value?: string) => value === 'BANK_TRANSFER' ? 'Chuyển khoản' : 'Tiền mặt'
const toDateTimeLocal = (value?: string) => value ? new Date(value).toISOString().slice(0, 16) : undefined
const formatDateTimeVietnam = (value?: string | null) => {
  if (!value) {
    return '-'
  }

  return new Intl.DateTimeFormat('vi-VN', {
    timeZone: 'Asia/Ho_Chi_Minh',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false
  }).format(new Date(value))
}
const isCompleted = computed(() => order.value?.status === 'COMPLETED')
const isAdmin = computed(() => authStore.user?.role === 'Admin')
const pendingAdjustmentRequest = computed(() =>
  order.value?.completionPaymentAdjustmentRequests?.find((request: any) => request.status === 'PENDING') || null
)
const statusText: Record<string, string> = {
  PENDING_APPROVAL: 'Chờ duyệt',
  CREATED: 'Đã tạo',
  PROCESSING: 'Đang xử lý',
  DELIVERED: 'Đã giao',
  COMPLETED: 'Hoàn thành',
  CANCELLED: 'Đã hủy'
}
const orderSourceOptions = [
  { label: 'Zalo', value: 'ZALO' },
  { label: 'Instagram', value: 'INSTAGRAM' },
  { label: 'TikTok', value: 'TIKTOK' },
  { label: 'Vãng lai', value: 'WALK_IN' },
  { label: 'Khác', value: 'OTHER' }
]
const productOptions = computed(() =>
  products.value.map((product) => ({
    label: product.name,
    value: product.id
  }))
)
const orderSourceText: Record<string, string> = {
  ZALO: 'Zalo',
  INSTAGRAM: 'Instagram',
  TIKTOK: 'TikTok',
  WALK_IN: 'Vãng lai',
  OTHER: 'Khác'
}
const adjustmentStatusText: Record<string, string> = {
  PENDING: 'Chờ duyệt',
  APPROVED: 'Đã duyệt',
  REJECTED: 'Đã từ chối'
}
const adjustmentStatusColor: Record<string, string> = {
  PENDING: 'gold',
  APPROVED: 'green',
  REJECTED: 'red'
}
const displayLogValue = (value?: string | null) => {
  if (!value) {
    return ''
  }
  if (statusText[value]) {
    return statusText[value]
  }
  if (orderDeliveryTypeOptions.some((option) => option.value === value)) {
    return orderDeliveryTypeLabel(value)
  }
  return value
}

const adjustmentForm = reactive({
  requestedCompletionPaymentAmount: 0,
  reason: ''
})

const applyWalkInDefaults = () => {
  if (formState.orderSource !== 'WALK_IN') {
    return
  }

  if (!formState.customerName.trim()) {
    formState.customerName = 'Vãng lai'
  }

  if (!formState.customerAddress.trim()) {
    formState.customerAddress = 'Tại cửa hàng'
  }

  if (!formState.deliveryTime) {
    formState.deliveryTime = getCurrentDateTimeLocal()
  }
}

const loadOrder = async () => {
  loading.value = true
  errorMessage.value = ''
  try {
    const { data } = await api.get(`/orders/${route.params.id}`)
    order.value = data
    formState.orderSource = data.orderSource || 'WALK_IN'
    formState.deliveryType = data.deliveryType || undefined
    formState.customerName = data.customerName
    formState.customerPhone = data.customerPhone || ''
    formState.customerAddress = data.customerAddress || ''
    formState.deliveryTime = toDateTimeLocal(data.deliveryTime)
    formState.note = data.note || ''
    formState.depositAmount = data.depositAmount || 0
    formState.depositPaymentMethod = data.depositPaymentMethod || 'CASH'
    formState.status = data.status
    formState.items = data.items.map((item: any) => ({
      productId: item.productId,
      productName: item.productName,
      quantity: item.quantity,
      unitPrice: item.unitPrice
    }))
  } catch {
    errorMessage.value = 'Không tải được chi tiết đơn hàng.'
  } finally {
    loading.value = false
  }
}

const loadProducts = async () => {
  const { data } = await api.get('/products')
  products.value = data
}

const filterProductOption = (input: string, option: { label?: string; value?: number }) =>
  (option?.label || '').toLowerCase().includes(input.trim().toLowerCase())

const syncProduct = (index: number, productId?: number) => {
  if (!productId) {
    formState.items[index].productId = undefined
    return
  }

  const product = products.value.find((item) => item.id === productId)
  if (!product) return

  formState.items[index].productId = product.id
  formState.items[index].productName = product.name
  formState.items[index].unitPrice = product.price
}

const addItem = () => {
  formState.items.push({ productId: undefined, productName: '', quantity: 1, unitPrice: 0 })
}

const removeItem = (index: number) => {
  formState.items.splice(index, 1)
}

const submitOrder = async (completionAmount?: number, completionMethod?: string) => {
  saving.value = true
  try {
    await api.put(`/orders/${route.params.id}`, {
      ...formState,
      completionPaymentAmount: completionAmount,
      completionPaymentMethod: completionMethod,
      items: formState.items.map((item) => ({
        productId: item.productId,
        productName: item.productName,
        quantity: item.quantity,
        unitPrice: item.unitPrice
      }))
    })
    message.success('Đã lưu đơn hàng')
    editing.value = false
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được đơn hàng')
  } finally {
    saving.value = false
  }
}

const saveOrder = async () => {
  if (formState.status === 'COMPLETED' && order.value?.status !== 'COMPLETED' && remainingAmount.value > 0) {
    completionPaymentAmount.value = remainingAmount.value
    completionPaymentMethod.value = formState.depositPaymentMethod || 'CASH'
    completionModalOpen.value = true
    return
  }

  await submitOrder()
}

const approvePendingOrder = async () => {
  approvingPendingOrder.value = true
  try {
    await api.patch(`/orders/${route.params.id}/status`, { status: 'CREATED' })
    message.success('Đã duyệt đơn hàng')
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không duyệt được đơn hàng')
  } finally {
    approvingPendingOrder.value = false
  }
}

const confirmCompletionSave = async () => {
  completionModalOpen.value = false
  await submitOrder(completionPaymentAmount.value, completionPaymentMethod.value)
}

const uploadImages = async (event: any) => {
  const files = Array.from(event.target.files || []) as File[]
  if (!files.length) return

  try {
    const formData = new FormData()
    formData.append('imageType', imageType.value)
    const compressedFiles = await compressImages(files)
    compressedFiles.forEach((file) => formData.append('files', file))
    await api.post(`/orders/${route.params.id}/images`, formData)
    message.success('Đã tải ảnh lên')
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không tải được ảnh lên')
  } finally {
    event.target.value = ''
  }
}

const deleteImage = async (imageId: number) => {
  deletingImageId.value = imageId
  try {
    await api.delete(`/orders/${route.params.id}/images/${imageId}`)
    message.success('Đã xóa ảnh đơn hàng')
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không xóa được ảnh đơn hàng')
  } finally {
    deletingImageId.value = null
  }
}

const triggerUpload = () => {
  document.getElementById('order-image-upload')?.click()
}

const openAdjustmentModal = () => {
  adjustmentForm.requestedCompletionPaymentAmount = Number(order.value?.completionPaymentAmount || 0)
  adjustmentForm.reason = ''
  adjustmentModalOpen.value = true
}

const createAdjustmentRequest = async () => {
  adjustmentSaving.value = true
  try {
    await api.post(`/orders/${route.params.id}/completion-payment-adjustments`, {
      requestedCompletionPaymentAmount: adjustmentForm.requestedCompletionPaymentAmount,
      reason: adjustmentForm.reason
    })
    message.success('Đã tạo yêu cầu điều chỉnh')
    adjustmentModalOpen.value = false
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không tạo được yêu cầu điều chỉnh')
  } finally {
    adjustmentSaving.value = false
  }
}

const approveAdjustmentRequest = async (requestId: number) => {
  adjustmentActionLoadingId.value = requestId
  try {
    await api.patch(`/orders/${route.params.id}/completion-payment-adjustments/${requestId}/approve`)
    message.success('Đã duyệt yêu cầu điều chỉnh')
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không duyệt được yêu cầu điều chỉnh')
  } finally {
    adjustmentActionLoadingId.value = null
  }
}

const rejectAdjustmentRequest = async (requestId: number) => {
  adjustmentActionLoadingId.value = requestId
  try {
    await api.patch(`/orders/${route.params.id}/completion-payment-adjustments/${requestId}/reject`)
    message.success('Đã từ chối yêu cầu điều chỉnh')
    await loadOrder()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không từ chối được yêu cầu điều chỉnh')
  } finally {
    adjustmentActionLoadingId.value = null
  }
}

onMounted(async () => {
  authStore.hydrate()
  await Promise.all([loadOrder(), loadProducts()])
})

watch(() => formState.orderSource, applyWalkInDefaults, { immediate: true })
</script>

<template>
  <div class="page-stack">
    <a-spin :spinning="loading">
      <a-alert v-if="errorMessage" :message="errorMessage" type="error" show-icon />

        <template v-if="order">
          <div class="page-title">
            <div class="order-header-top">
              <div class="order-header-main">
                <h2>{{ order.orderCode }}</h2>
                <p>Chi tiết đơn hàng</p>
              </div>
              <a-tag color="blue">{{ statusText[order.status] || order.status }}</a-tag>
            </div>
            <a-space class="order-header-actions" :size="[8, 8]" wrap>
              <a-button
                v-if="!editing && order.status === 'PENDING_APPROVAL'"
                type="primary"
                :loading="approvingPendingOrder"
                @click="approvePendingOrder"
              >
                Duyệt đơn
              </a-button>
              <a-button v-if="!editing && isCompleted" :disabled="!!pendingAdjustmentRequest" @click="openAdjustmentModal">
                Tạo yêu cầu điều chỉnh
              </a-button>
            <a-button v-if="!editing && !isCompleted" @click="editing = true">Sửa đơn</a-button>
            <a-button v-if="editing" @click="editing = false">Hủy</a-button>
            <a-button v-if="editing" type="primary" :loading="saving" @click="saveOrder">Lưu</a-button>
          </a-space>
        </div>

        <template v-if="editing">
          <div class="two-col">
            <a-card title="Thông tin khách hàng">
              <a-form layout="vertical">
                <a-form-item label="Nguồn tạo đơn" required>
                  <a-select v-model:value="formState.orderSource" size="large" :options="orderSourceOptions" />
                </a-form-item>
                <a-form-item label="Tên khách hàng" required>
                  <a-input v-model:value="formState.customerName" size="large" allow-clear />
                </a-form-item>
                <a-form-item label="Địa chỉ nhận" required>
                  <a-input v-model:value="formState.customerAddress" size="large" allow-clear />
                </a-form-item>
                <a-form-item label="Hình thức giao hàng">
                  <a-radio-group v-model:value="formState.deliveryType" button-style="solid" :disabled="isCompleted">
                    <a-radio-button
                      v-for="option in orderDeliveryTypeOptions"
                      :key="option.value"
                      :value="option.value"
                    >
                      {{ option.label }}
                    </a-radio-button>
                  </a-radio-group>
                </a-form-item>
                <a-form-item label="Thời gian giao">
                  <a-input v-model:value="formState.deliveryTime" type="datetime-local" size="large" />
                </a-form-item>
                <a-form-item label="Trạng thái">
                  <a-select v-model:value="formState.status" size="large" :disabled="order?.status === 'COMPLETED'">
                    <a-select-option value="PENDING_APPROVAL">Chờ duyệt</a-select-option>
                    <a-select-option value="CREATED">Đã tạo</a-select-option>
                    <a-select-option value="PROCESSING">Đang xử lý</a-select-option>
                    <a-select-option value="DELIVERED">Đã giao</a-select-option>
                    <a-select-option value="COMPLETED">Hoàn thành</a-select-option>
                    <a-select-option value="CANCELLED">Đã hủy</a-select-option>
                  </a-select>
                </a-form-item>
                <a-form-item label="Ghi chú">
                  <a-textarea v-model:value="formState.note" :rows="4" allow-clear />
                </a-form-item>
              </a-form>
            </a-card>

            <a-card title="Thanh toán">
              <div class="payment-box"><span>Tổng tiền</span><strong>{{ money(totalAmount) }}</strong></div>
              <a-form layout="vertical">
                <a-form-item label="Tiền cọc">
                  <a-input-number
                    v-model:value="formState.depositAmount"
                    size="large"
                    :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
                    :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
                    style="width: 100%"
                  />
                </a-form-item>
                <a-form-item label="Phương thức cọc">
                  <a-segmented
                    v-model:value="formState.depositPaymentMethod"
                    block
                    :options="[
                      { label: 'Tiền mặt', value: 'CASH' },
                      { label: 'Chuyển khoản', value: 'BANK_TRANSFER' }
                    ]"
                  />
                </a-form-item>
              </a-form>
              <div class="payment-box"><span>Còn lại</span><strong>{{ money(remainingAmount) }}</strong></div>
            </a-card>
          </div>

          <a-card title="Sản phẩm trong đơn">
            <div v-for="(item, index) in formState.items" :key="index" class="order-item-card">
              <a-select
                :value="item.productId"
                allow-clear
                show-search
                size="large"
                placeholder="Chọn sản phẩm"
                :options="productOptions"
                :filter-option="filterProductOption"
                @change="(value: number | undefined) => syncProduct(index, value)"
              />
              <a-input v-model:value="item.productName" size="large" placeholder="Tên sản phẩm" allow-clear />
              <div class="order-item-meta">
                <a-input-number v-model:value="item.quantity" size="large" :min="1" addon-before="SL" style="width: 100%" />
                <a-input-number
                  v-model:value="item.unitPrice"
                  size="large"
                  :min="0"
                  :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
                  :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
                  addon-before="Giá"
                  style="width: 100%"
                />
              </div>
              <div class="order-item-footer">
                <strong>{{ money(item.quantity * item.unitPrice) }}</strong>
                <a-button danger :disabled="formState.items.length === 1" @click="removeItem(index)">Xóa</a-button>
              </div>
            </div>
            <a-button class="full-button" size="large" @click="addItem">Thêm sản phẩm</a-button>
          </a-card>
        </template>

        <template v-else>
          <div class="two-col">
            <a-card title="Thông tin đơn hàng">
              <div class="info-list">
                <p><span>Khách hàng</span><strong>{{ order.customerName }}</strong></p>
                <p><span>Nguồn tạo đơn</span><strong>{{ orderSourceText[order.orderSource] || order.orderSource || 'Vãng lai' }}</strong></p>
                <p><span>SĐT</span><strong>{{ order.customerPhone || '-' }}</strong></p>
                <p><span>Địa chỉ</span><strong>{{ order.customerAddress || '-' }}</strong></p>
                <p>
                  <span>Hình thức giao</span>
                  <a-tag v-if="order.deliveryType" :color="orderDeliveryTypeColor(order.deliveryType)">
                    {{ orderDeliveryTypeLabel(order.deliveryType) }}
                  </a-tag>
                  <strong v-else>-</strong>
                </p>
                <p><span>Thời gian giao</span><strong>{{ formatDateTimeVietnam(order.deliveryTime) }}</strong></p>
                <p><span>Tổng tiền</span><strong>{{ money(order.totalAmount) }}</strong></p>
                <p><span>Tiền cọc</span><strong>{{ money(order.depositAmount) }}</strong></p>
                <p><span>Phương thức cọc</span><strong>{{ paymentMethodText(order.depositPaymentMethod) }}</strong></p>
                <p v-if="order.completionPaymentAmount !== null && order.completionPaymentAmount !== undefined">
                  <span>Khách trả khi hoàn thành</span><strong>{{ money(order.completionPaymentAmount) }}</strong>
                </p>
                <p v-if="order.completionPaymentMethod">
                  <span>Phương thức hoàn thành</span><strong>{{ paymentMethodText(order.completionPaymentMethod) }}</strong>
                </p>
                <p><span>Tổng đã thanh toán</span><strong>{{ money(order.totalPaidAmount) }}</strong></p>
                <p><span>Ghi chú</span><strong>{{ order.note || '-' }}</strong></p>
              </div>
            </a-card>

            <a-card title="Ảnh đơn hàng">
              <a-form layout="vertical">
                <a-form-item label="Loại ảnh">
                  <a-select v-model:value="imageType">
                    <a-select-option value="REFERENCE">Ảnh tham khảo</a-select-option>
                    <a-select-option value="FINISHED">Ảnh thành phẩm</a-select-option>
                  </a-select>
                </a-form-item>
                <a-form-item label="Tải ảnh lên">
                  <button class="pretty-upload" type="button" @click="triggerUpload">
                    <span class="upload-icon">+</span>
                    <strong>Chọn ảnh đơn hàng</strong>
                    <small>Click để tải nhiều ảnh, tự upload sau khi chọn</small>
                  </button>
                  <input id="order-image-upload" class="hidden-file-input" type="file" multiple accept="image/*" @change="uploadImages" />
                </a-form-item>
              </a-form>
              <div v-if="order.images?.length" class="image-grid">
                <div v-for="image in order.images" :key="image.id" class="image-card">
                  <img
                    :src="imageUrl(image.imageUrl)"
                    class="order-image"
                    loading="lazy"
                    decoding="async"
                  />
                  <div class="image-card-footer">
                    <span>{{ imageTypeText(image.imageType) }}</span>
                    <a-popconfirm title="Xóa ảnh đơn hàng này?" ok-text="Xóa" cancel-text="Hủy" @confirm="deleteImage(image.id)">
                      <a-button size="small" danger type="text" :loading="deletingImageId === image.id">
                        Xóa
                      </a-button>
                    </a-popconfirm>
                  </div>
                </div>
              </div>
              <a-empty v-else description="Chưa có ảnh" />
            </a-card>
          </div>

          <a-card title="Sản phẩm">
            <div class="table-wrap">
              <a-table :data-source="order.items" :pagination="false" row-key="id">
                <a-table-column title="Sản phẩm" key="productName">
                  <template #default="{ record }">
                    <div class="product-line">
                      <img
                        v-if="record.productImageUrl"
                        :src="imageUrl(record.productImageUrl)"
                        class="product-line-thumb"
                        loading="lazy"
                        decoding="async"
                      />
                      <div v-else class="product-line-thumb empty">Ảnh</div>
                      <span>{{ record.productName }}</span>
                    </div>
                  </template>
                </a-table-column>
                <a-table-column title="SL" data-index="quantity" key="quantity" />
                <a-table-column title="Đơn giá" key="unitPrice">
                  <template #default="{ record }">{{ money(record.unitPrice) }}</template>
                </a-table-column>
                <a-table-column title="Thành tiền" key="amount">
                  <template #default="{ record }">{{ money(record.amount) }}</template>
                </a-table-column>
              </a-table>
            </div>
          </a-card>
        </template>

        <a-card title="Lịch sử">
          <a-timeline v-if="order.logs?.length">
            <a-timeline-item v-for="log in order.logs" :key="log.id">
              <strong>{{ log.action }}</strong><br />
              <span>{{ displayLogValue(log.oldValue) }} {{ log.newValue ? `-> ${displayLogValue(log.newValue)}` : '' }}</span><br />
              <small>{{ formatDateTimeVietnam(log.createdAt) }} - {{ log.createdBy }}</small>
            </a-timeline-item>
          </a-timeline>
          <a-empty v-else description="Chưa có lịch sử" />
        </a-card>

        <a-card
          v-if="order.status === 'COMPLETED' || order.completionPaymentAdjustmentRequests?.length"
          title="Yêu cầu điều chỉnh thanh toán nốt"
        >
          <a-alert
            v-if="pendingAdjustmentRequest"
            type="info"
            show-icon
            :message="`Đang có 1 yêu cầu chờ duyệt từ ${pendingAdjustmentRequest.createdBy}.`"
            style="margin-bottom: 16px"
          />

          <div v-if="order.completionPaymentAdjustmentRequests?.length" class="adjustment-list">
            <div
              v-for="request in order.completionPaymentAdjustmentRequests"
              :key="request.id"
              class="adjustment-card"
            >
              <div class="adjustment-card-head">
                <div>
                  <strong>{{ money(request.originalCompletionPaymentAmount) }} -> {{ money(request.requestedCompletionPaymentAmount) }}</strong>
                  <p>{{ request.reason }}</p>
                </div>
                <a-tag :color="adjustmentStatusColor[request.status] || 'default'">
                  {{ adjustmentStatusText[request.status] || request.status }}
                </a-tag>
              </div>

              <div class="adjustment-meta">
                <small>Tạo lúc {{ formatDateTimeVietnam(request.createdAt) }} - {{ request.createdBy }}</small>
                <small v-if="request.reviewedAt">
                  Xử lý lúc {{ formatDateTimeVietnam(request.reviewedAt) }} - {{ request.reviewedBy || '-' }}
                </small>
              </div>

              <a-space v-if="request.status === 'PENDING' && isAdmin">
                <a-button
                  type="primary"
                  :loading="adjustmentActionLoadingId === request.id"
                  @click="approveAdjustmentRequest(request.id)"
                >
                  Duyệt
                </a-button>
                <a-button
                  danger
                  :loading="adjustmentActionLoadingId === request.id"
                  @click="rejectAdjustmentRequest(request.id)"
                >
                  Từ chối
                </a-button>
              </a-space>
            </div>
          </div>
          <a-empty v-else description="Chưa có yêu cầu điều chỉnh" />
        </a-card>
      </template>
    </a-spin>

    <a-modal
      v-model:open="completionModalOpen"
      title="Hoàn thành đơn hàng"
      ok-text="Hoàn thành"
      cancel-text="Hủy"
      :confirm-loading="saving"
      @ok="confirmCompletionSave"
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
        <p class="muted-text">Số tiền còn lại: {{ money(remainingAmount) }}</p>
      </a-form>
    </a-modal>

    <a-modal
      v-model:open="adjustmentModalOpen"
      title="Tạo yêu cầu điều chỉnh"
      ok-text="Gửi yêu cầu"
      cancel-text="Hủy"
      :confirm-loading="adjustmentSaving"
      @ok="createAdjustmentRequest"
    >
      <a-form layout="vertical">
        <a-form-item label="Số tiền khách trả nốt điều chỉnh" required>
          <a-input-number
            v-model:value="adjustmentForm.requestedCompletionPaymentAmount"
            :min="0"
            :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
            :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
            style="width: 100%"
          />
        </a-form-item>
        <a-form-item label="Lý do điều chỉnh" required>
          <a-textarea v-model:value="adjustmentForm.reason" :rows="4" allow-clear />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<style scoped>
.page-title {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 12px;
  margin-bottom: 20px;
}

.order-header-top {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  min-width: 0;
  flex: 1 1 auto;
}

.order-header-main {
  min-width: 0;
  flex: 1 1 auto;
}

.order-header-main h2 {
  margin: 0;
  overflow-wrap: anywhere;
}

.order-header-main p {
  margin: 6px 0 0;
}

.order-header-actions {
  flex: 0 0 auto;
  justify-content: flex-end;
}

.adjustment-list {
  display: grid;
  gap: 16px;
}

.image-card-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.order-image,
.product-line-thumb {
  max-width: 100%;
  height: auto;
}

.adjustment-card {
  border: 1px solid #f0f0f0;
  border-radius: 8px;
  padding: 16px;
  display: grid;
  gap: 12px;
}

.adjustment-card-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.adjustment-card-head p {
  margin: 8px 0 0;
  color: #595959;
}

.adjustment-meta {
  display: grid;
  gap: 4px;
  color: #8c8c8c;
}

@media (max-width: 768px) {
  .page-title {
    display: grid;
    gap: 14px;
    margin-bottom: 24px;
  }

  .order-header-top {
    flex-wrap: wrap;
    gap: 10px;
  }

  .order-header-main h2 {
    line-height: 1.2;
  }

  .order-header-main p {
    margin-top: 8px;
  }

  .order-header-actions {
    width: 100%;
    justify-content: flex-start;
    padding-top: 2px;
  }

  .order-header-actions :deep(.ant-space-item) {
    margin-bottom: 0 !important;
  }

  .order-header-actions :deep(.ant-btn) {
    min-height: 38px;
  }

  .adjustment-card-head {
    flex-direction: column;
  }

  .image-card-footer {
    align-items: flex-start;
    flex-direction: column;
  }
}

</style>
