<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const products = ref<any[]>([])
const saving = ref(false)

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
  deliveryType: 'STORE_PICKUP' as string | undefined,
  customerName: 'Vãng lai',
  customerAddress: 'Tại cửa hàng',
  deliveryTime: getCurrentDateTimeLocal(),
  note: '',
  depositAmount: 0,
  depositPaymentMethod: 'CASH',
  items: [
    {
      productId: undefined as number | undefined,
      productName: '',
      quantity: 1,
      unitPrice: 0
    }
  ]
})

const totalAmount = computed(() => formState.items.reduce((sum, item) => sum + item.quantity * item.unitPrice, 0))
const remainingAmount = computed(() => totalAmount.value - formState.depositAmount)
const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const moneyFormatter = (value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')
const moneyParser = (value: any) => value.replace(/\$\s?|(,*)/g, '')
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

  if (!formState.deliveryType) {
    formState.deliveryType = 'STORE_PICKUP'
  }
}

const loadProducts = async () => {
  const { data } = await api.get('/products')
  products.value = data
}

const addItem = () => {
  formState.items.push({
    productId: undefined,
    productName: '',
    quantity: 1,
    unitPrice: 0
  })
}

const removeItem = (index: number) => {
  formState.items.splice(index, 1)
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

const saveOrder = async () => {
  saving.value = true
  try {
    const payload = {
      ...formState,
      items: formState.items.map((item) => ({
        productId: item.productId,
        productName: item.productName,
        quantity: item.quantity,
        unitPrice: item.unitPrice
      }))
    }
    const { data } = await api.post('/orders', payload)
    message.success('Đã tạo đơn hàng')
    await navigateTo(`/orders/${data.id}`)
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được đơn hàng')
  } finally {
    saving.value = false
  }
}

onMounted(loadProducts)

watch(() => formState.orderSource, applyWalkInDefaults, { immediate: true })
</script>

<template>
  <div class="page-stack order-create-page">
    <div class="page-title sticky-mobile-actions">
      <div>
        <h2>Tạo đơn hàng</h2>
        <p>Nhập nhanh trên điện thoại, chọn nguồn tạo đơn và sản phẩm trong đơn.</p>
      </div>
      <a-button type="primary" size="large" :loading="saving" @click="saveOrder">Lưu đơn</a-button>
    </div>

    <div class="two-col order-form-grid">
      <a-card title="Thông tin khách hàng">
        <a-form layout="vertical">
          <a-form-item label="Nguồn tạo đơn" required>
            <a-select v-model:value="formState.orderSource" size="large" :options="orderSourceOptions" />
          </a-form-item>
          <a-form-item label="Tên khách hàng" required>
            <a-input v-model:value="formState.customerName" size="large" placeholder="Tên khách" allow-clear />
          </a-form-item>
          <a-form-item label="Địa chỉ nhận" required>
            <a-input v-model:value="formState.customerAddress" size="large" placeholder="Địa chỉ giao bánh" allow-clear />
          </a-form-item>
          <a-form-item label="Hình thức giao hàng">
            <a-radio-group v-model:value="formState.deliveryType" button-style="solid">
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
          <a-form-item label="Ghi chú">
            <a-textarea v-model:value="formState.note" :rows="4" placeholder="Lời nhắn, yêu cầu giao hàng..." allow-clear />
          </a-form-item>
        </a-form>
      </a-card>

      <a-card title="Thanh toán">
        <div class="payment-box">
          <span>Tổng tiền</span>
          <strong>{{ money(totalAmount) }}</strong>
        </div>
        <a-form layout="vertical">
          <a-form-item label="Tiền cọc">
            <a-input-number
              v-model:value="formState.depositAmount"
              size="large"
              :formatter="moneyFormatter"
              :parser="moneyParser"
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
        <div class="payment-box">
          <span>Còn lại</span>
          <strong>{{ money(remainingAmount) }}</strong>
        </div>
      </a-card>
    </div>

    <a-card title="Sản phẩm trong đơn">
      <div v-for="(item, index) in formState.items" :key="index" class="order-item-card">
        <a-select
          :value="item.productId"
          allow-clear
          show-search
          size="large"
          placeholder="Chọn sản phẩm có sẵn"
          :options="productOptions"
          :filter-option="filterProductOption"
          @change="(value: number | undefined) => syncProduct(index, value)"
        />

        <a-input v-model:value="item.productName" size="large" placeholder="Tên sản phẩm" allow-clear />

        <div class="order-item-meta">
          <a-input-number v-model:value="item.quantity" size="large" :min="1" style="width: 100%" addon-before="SL" />
          <a-input-number
            v-model:value="item.unitPrice"
            size="large"
            :min="0"
            :formatter="moneyFormatter"
            :parser="moneyParser"
            style="width: 100%"
            addon-before="Giá"
          />
        </div>

        <div class="order-item-footer">
          <span class="item-total">{{ money(item.quantity * item.unitPrice) }}</span>
          <a-button danger @click="removeItem(index)" :disabled="formState.items.length === 1">Xóa</a-button>
        </div>
      </div>

      <a-button class="full-button" size="large" @click="addItem">Thêm sản phẩm</a-button>
    </a-card>
  </div>
</template>
