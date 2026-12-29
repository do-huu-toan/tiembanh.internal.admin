<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  layout: false
})

const api = useApi()
const { compressImages } = useImageCompression()
const submitting = ref(false)
const submitSuccess = ref<{ orderCode: string } | null>(null)
const uploadFileList = ref<any[]>([])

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
  customerName: '',
  orderSource: 'INSTAGRAM',
  deliveryTime: getCurrentDateTimeLocal(),
  depositAmount: 0,
  customerPhone: '',
  note: ''
})

const orderSourceOptions = [
  { label: 'Instagram', value: 'INSTAGRAM' },
  { label: 'Zalo', value: 'ZALO' },
  { label: 'Tiktok', value: 'TIKTOK' },
  { label: 'Khác', value: 'OTHER' }
]

const onUploadChange = ({ fileList }: any) => {
  uploadFileList.value = fileList
}

const copyOrderCode = async () => {
  if (!submitSuccess.value?.orderCode) {
    return
  }

  try {
    await navigator.clipboard.writeText(submitSuccess.value.orderCode)
    message.success('Đã copy mã đơn hàng')
  } catch {
    message.error('Không copy được mã đơn hàng')
  }
}

const resetForm = () => {
  formState.customerName = ''
  formState.orderSource = 'INSTAGRAM'
  formState.deliveryTime = getCurrentDateTimeLocal()
  formState.depositAmount = 0
  formState.customerPhone = ''
  formState.note = ''
  uploadFileList.value = []
}

const submitOrderRequest = async () => {
  if (!formState.customerName.trim()) {
    message.error('Tên tài khoản liên hệ là bắt buộc')
    return
  }

  if (!formState.deliveryTime) {
    message.error('Thời gian giao hàng là bắt buộc')
    return
  }

  if (formState.depositAmount < 0) {
    message.error('Số tiền đã cọc không được âm')
    return
  }

  submitting.value = true
  try {
    const body = new FormData()
    body.append('customerName', formState.customerName)
    body.append('orderSource', formState.orderSource)
    body.append('deliveryTime', formState.deliveryTime)
    body.append('depositAmount', String(formState.depositAmount || 0))
    body.append('customerPhone', formState.customerPhone)
    body.append('note', formState.note)

    const selectedImages = uploadFileList.value
      .map((fileWrapper) => fileWrapper.originFileObj)
      .filter((file): file is File => file instanceof File)
    const compressedImages = await compressImages(selectedImages)
    compressedImages.forEach((file) => body.append('referenceImages', file))

    const { data } = await api.post('/orders/public-request', body)
    submitSuccess.value = { orderCode: data.orderCode }
    resetForm()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không gửi được yêu cầu đặt bánh')
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="public-order-page">
    <div class="public-order-shell">
      <header class="public-order-header">
        <p class="public-order-kicker">Tiệm Bánh Hihi</p>
        <h1>Đặt bánh nhanh</h1>
        <p class="public-order-subtitle">
          Điền thông tin bên dưới, shop sẽ xem ảnh mẫu và liên hệ lại để xác nhận đơn.
        </p>
      </header>

      <a-result
        v-if="submitSuccess"
        status="success"
        title="Đã gửi yêu cầu đặt bánh"
        sub-title="Shop sẽ liên hệ để duyệt đơn sớm nhất."
        class="public-order-result"
      >
        <div class="public-order-code-box">
          <span>Mã đơn hàng</span>
          <strong>{{ submitSuccess.orderCode }}</strong>
          <a-button size="small" @click="copyOrderCode">Copy mã đơn</a-button>
        </div>
        <template #extra>
          <a-button type="primary" size="large" @click="submitSuccess = null">Gửi thêm yêu cầu khác</a-button>
        </template>
      </a-result>

      <main v-else class="public-order-form">
        <section class="public-order-section">
          <div class="section-head">
            <h2>Thông tin liên hệ</h2>
            <p>Shop sẽ dùng thông tin này để trao đổi lại với bạn.</p>
          </div>

          <a-form layout="vertical">
            <a-form-item label="Tên tài khoản liên hệ" required>
              <a-input
                v-model:value="formState.customerName"
                size="large"
                placeholder="Ví dụ: @ngocanh.flowers"
                allow-clear
              />
            </a-form-item>

            <a-form-item label="Liên hệ qua" required>
              <a-radio-group v-model:value="formState.orderSource" class="source-group">
                <a-radio-button v-for="option in orderSourceOptions" :key="option.value" :value="option.value">
                  {{ option.label }}
                </a-radio-button>
              </a-radio-group>
            </a-form-item>

            <a-form-item label="Thời gian giao hàng" required>
              <a-input
                v-model:value="formState.deliveryTime"
                size="large"
                type="datetime-local"
              />
            </a-form-item>

            <a-form-item label="Số điện thoại">
              <a-input
                v-model:value="formState.customerPhone"
                size="large"
                placeholder="Nếu tiện, bạn để lại số điện thoại"
                allow-clear
              />
            </a-form-item>
          </a-form>
        </section>

        <section class="public-order-section">
          <div class="section-head">
            <h2>Thông tin đơn bánh</h2>
            <p>Ảnh tham khảo giúp shop hiểu mẫu bạn muốn nhanh hơn.</p>
          </div>

          <a-form layout="vertical">
            <a-form-item label="Upload ảnh bánh cần mua">
              <a-upload
                list-type="picture-card"
                multiple
                accept="image/*"
                :before-upload="() => false"
                :file-list="uploadFileList"
                @change="onUploadChange"
              >
                <div class="upload-trigger">
                  <span>+</span>
                  <small>Thêm ảnh</small>
                </div>
              </a-upload>
            </a-form-item>

            <a-form-item label="Số tiền đã cọc">
              <a-input-number
                v-model:value="formState.depositAmount"
                size="large"
                :min="0"
                :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
                :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
                style="width: 100%"
              />
            </a-form-item>

            <a-form-item label="Ghi chú">
              <a-textarea
                v-model:value="formState.note"
                :rows="5"
                placeholder="Ví dụ: Ship về 123 Nguyễn Trãi, cần tone pastel, giao buổi chiều..."
                allow-clear
              />
            </a-form-item>
          </a-form>
        </section>

        <div class="public-order-actions">
          <a-button type="primary" size="large" :loading="submitting" @click="submitOrderRequest">
            Gửi yêu cầu đặt bánh
          </a-button>
        </div>
      </main>
    </div>
  </div>
</template>

<style scoped>
.public-order-page {
  min-height: 100vh;
  background: #f7f1ea;
  padding: 32px 16px 48px;
}

.public-order-shell {
  max-width: 760px;
  margin: 0 auto;
}

.public-order-header {
  margin-bottom: 20px;
}

.public-order-kicker {
  margin: 0 0 8px;
  color: #8a9a86;
  font-size: 14px;
  font-weight: 600;
}

.public-order-header h1 {
  margin: 0;
  font-size: 36px;
  line-height: 1.2;
  color: #2c3e50;
}

.public-order-subtitle {
  margin: 12px 0 0;
  color: #5f6f65;
  font-size: 16px;
  line-height: 1.6;
}

.public-order-form {
  display: grid;
  gap: 16px;
}

.public-order-code-box {
  display: grid;
  gap: 6px;
  justify-items: center;
  margin: 0 auto 20px;
  padding: 16px;
  max-width: 280px;
  border: 1px dashed #d9c7ad;
  border-radius: 8px;
  background: #fffaf2;
}

.public-order-code-box span {
  color: #7a6a58;
  font-size: 14px;
}

.public-order-code-box strong {
  color: #2c3e50;
  font-size: 22px;
  line-height: 1.2;
}

.public-order-section,
.public-order-result {
  background: #fff;
  border: 1px solid #eadfce;
  border-radius: 8px;
  padding: 24px;
  box-shadow: 0 10px 30px rgba(44, 62, 80, 0.06);
}

.section-head {
  margin-bottom: 20px;
}

.section-head h2 {
  margin: 0;
  font-size: 22px;
  line-height: 1.3;
  color: #2c3e50;
}

.section-head p {
  margin: 8px 0 0;
  color: #6b7280;
  line-height: 1.5;
}

.source-group {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.source-group :deep(.ant-radio-button-wrapper) {
  border-radius: 8px;
}

.upload-trigger {
  display: grid;
  place-items: center;
  gap: 4px;
  color: #5f6f65;
}

.upload-trigger span {
  font-size: 24px;
  line-height: 1;
}

.public-order-actions {
  display: flex;
  justify-content: flex-end;
}

.public-order-actions .ant-btn {
  min-width: 220px;
}

@media (max-width: 768px) {
  .public-order-page {
    padding: 20px 12px 32px;
  }

  .public-order-header h1 {
    font-size: 28px;
  }

  .public-order-subtitle {
    font-size: 15px;
  }

  .public-order-section,
  .public-order-result {
    padding: 18px;
  }

  .section-head h2 {
    font-size: 20px;
  }

  .public-order-actions {
    justify-content: stretch;
  }

  .public-order-actions .ant-btn {
    width: 100%;
    min-width: 0;
  }

  .source-group {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
