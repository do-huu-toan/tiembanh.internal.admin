<script setup lang="ts">
import QRCode from 'qrcode'
import { message } from 'ant-design-vue'

const props = defineProps<{ cardId: number | null }>()
const api = useApi()
const router = useRouter()
const assetBase = useRuntimeConfig().public.assetBase
const loading = ref(false)
const saving = ref(false)
const qrDataUrl = ref('')
const selectedImage = ref<File | null>(null)
const selectedImagePreview = ref('')
const form = reactive({ orderId: null as number | null, senderName: '', recipientName: '', message: '', themeKey: 'botanical', musicUrl: '', expiresAtLocal: '' })
const card = ref<any>(null)
const themes = [
  { label: 'Botanical — kem và hồng đất', value: 'botanical' },
  { label: 'Bánh hồng — lãng mạn', value: 'rose' },
  { label: 'Sage — dịu dàng', value: 'sage' },
  { label: 'Lavender — mộng mơ', value: 'lavender' }
]
const previewTheme = computed(() => `greeting-theme-${form.themeKey}`)
const imagePreview = computed(() => selectedImagePreview.value || (card.value?.imageThumbnailUrl ? `${assetBase}${card.value.imageThumbnailUrl}` : card.value?.imageUrl ? `${assetBase}${card.value.imageUrl}` : ''))
const publicUrl = computed(() => card.value?.publicToken ? `${window.location.origin}/card/${card.value.publicToken}` : '')

function toLocalInput(value?: string | null) {
  if (!value) return ''
  const date = new Date(value)
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

function buildPayload() {
  return {
    orderId: form.orderId,
    senderName: form.senderName.trim(),
    recipientName: form.recipientName.trim(),
    message: form.message.trim(),
    themeKey: form.themeKey,
    musicUrl: form.musicUrl.trim() || null,
    expiresAtUtc: form.expiresAtLocal ? new Date(form.expiresAtLocal).toISOString() : null
  }
}

function clearSelectedImage() {
  if (selectedImagePreview.value) URL.revokeObjectURL(selectedImagePreview.value)
  selectedImage.value = null
  selectedImagePreview.value = ''
}

function selectImage(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) return
  if (!file.type.startsWith('image/')) {
    message.warning('Vui lòng chọn tệp hình ảnh.')
    return
  }
  if (file.size > 10 * 1024 * 1024) {
    message.warning('Ảnh thiệp không được vượt quá 10 MB.')
    return
  }
  clearSelectedImage()
  selectedImage.value = file
  selectedImagePreview.value = URL.createObjectURL(file)
}

async function removeImage() {
  if (selectedImage.value) {
    clearSelectedImage()
    return
  }
  if (!card.value?.id || !card.value.imageUrl) return
  saving.value = true
  try {
    const { data } = await api.delete(`/greeting-cards/${card.value.id}/image`)
    card.value = data
    message.success('Đã xóa ảnh khỏi thiệp.')
  } catch (error: any) {
    message.error(error?.response?.data || 'Không xóa được ảnh thiệp.')
  } finally {
    saving.value = false
  }
}

async function loadCard() {
  if (!props.cardId) return
  loading.value = true
  try {
    const { data } = await api.get(`/greeting-cards/${props.cardId}`)
    card.value = data
    form.orderId = data.orderId
    form.senderName = data.senderName
    form.recipientName = data.recipientName
    form.message = data.message
    form.themeKey = data.themeKey
    form.musicUrl = data.musicUrl || ''
    form.expiresAtLocal = toLocalInput(data.expiresAtUtc)
    if (data.status === 'Active' && data.publicToken) await makeQr(data.publicToken)
  } catch (error: any) {
    message.error(error?.response?.data || 'Không tải được thiệp')
    await router.replace('/greeting-cards')
  } finally {
    loading.value = false
  }
}

async function makeQr(token: string) {
  qrDataUrl.value = await QRCode.toDataURL(`${window.location.origin}/card/${token}`, { width: 420, margin: 2, errorCorrectionLevel: 'H' })
}

async function save(activate: boolean) {
  if (!form.senderName.trim() || !form.recipientName.trim() || !form.message.trim()) {
    message.warning('Vui lòng nhập người gửi, người nhận và lời chúc.')
    return
  }
  if (form.musicUrl && !/^https:\/\//i.test(form.musicUrl)) {
    message.warning('Đường dẫn nhạc cần bắt đầu bằng https://')
    return
  }

  saving.value = true
  try {
    const existingCardId = props.cardId || card.value?.id || null
    const isNewCard = !existingCardId
    const { data } = existingCardId
      ? await api.put(`/greeting-cards/${existingCardId}`, buildPayload())
      : await api.post('/greeting-cards', buildPayload())
    card.value = data
    if (selectedImage.value) {
      const imageForm = new FormData()
      imageForm.append('image', selectedImage.value)
      const uploaded = await api.post(`/greeting-cards/${data.id}/image`, imageForm)
      card.value = uploaded.data
      clearSelectedImage()
    }
    if (activate) {
      const response = await api.post(`/greeting-cards/${data.id}/activate`)
      card.value = response.data
      await makeQr(response.data.publicToken)
      message.success('Đã kích hoạt thiệp và tạo QR')
      if (isNewCard) await router.replace(`/greeting-cards/${data.id}`)
    } else {
      message.success(isNewCard ? 'Đã lưu bản nháp' : 'Đã lưu thay đổi')
      if (isNewCard) await router.replace(`/greeting-cards/${data.id}`)
    }
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được thiệp')
  } finally {
    saving.value = false
  }
}

async function copyLink() {
  try {
    await navigator.clipboard.writeText(publicUrl.value)
    message.success('Đã sao chép liên kết thiệp')
  } catch {
    message.error('Không sao chép được liên kết')
  }
}

function downloadQr() {
  if (!qrDataUrl.value || !card.value) return
  const anchor = document.createElement('a')
  anchor.href = qrDataUrl.value
  anchor.download = `thiep-${card.value.id}.png`
  anchor.click()
}

onBeforeUnmount(clearSelectedImage)
onMounted(loadCard)
</script>

<template>
  <div class="page-stack greeting-editor" :aria-busy="loading">
    <div class="page-title greeting-editor-heading">
      <div><p class="greeting-kicker">THIỆP ĐIỆN TỬ</p><h1>{{ cardId ? 'Chỉnh sửa thiệp' : 'Tạo thiệp mới' }}</h1><p>Viết một lời chúc thật riêng để gửi cùng bó bánh.</p></div>
      <NuxtLink to="/greeting-cards"><a-button>Quay lại danh sách</a-button></NuxtLink>
    </div>
    <a-spin :spinning="loading">
      <div class="greeting-editor-grid">
        <a-card title="Nội dung thiệp" :bordered="false">
          <a-form layout="vertical">
            <a-form-item label="Mã đơn hàng (không bắt buộc)"><a-input-number v-model:value="form.orderId" :min="1" style="width:100%" placeholder="Nhập ID đơn hàng nếu có" /></a-form-item>
            <div class="greeting-name-row">
              <a-form-item label="Người gửi" required><a-input v-model:value="form.senderName" maxlength="120" placeholder="Tên người gửi" /></a-form-item>
              <a-form-item label="Người nhận" required><a-input v-model:value="form.recipientName" maxlength="120" placeholder="Tên người nhận" /></a-form-item>
            </div>
            <a-form-item label="Lời chúc" required><a-textarea v-model:value="form.message" :maxlength="2000" :rows="6" show-count placeholder="Nhập lời chúc khách muốn gửi..." /></a-form-item>
            <a-form-item label="Phong cách thiệp"><a-select v-model:value="form.themeKey" :options="themes" /></a-form-item>
            <a-form-item label="Ảnh trên thiệp (không bắt buộc)">
              <div class="greeting-image-picker">
                <img v-if="imagePreview" :src="imagePreview" alt="Ảnh xem trước trên thiệp">
                <div v-else class="greeting-image-placeholder">Ảnh của bạn sẽ xuất hiện trong thiệp</div>
                <div class="greeting-image-actions">
                  <label class="greeting-image-upload"><input type="file" accept="image/*" @change="selectImage">{{ imagePreview ? 'Chọn ảnh khác' : 'Tải ảnh lên' }}</label>
                  <a-button v-if="imagePreview" danger type="link" :disabled="saving" @click="removeImage">{{ selectedImage ? 'Bỏ ảnh mới' : 'Xóa ảnh' }}</a-button>
                </div>
                <span class="greeting-help">Ảnh JPG, PNG hoặc WebP, tối đa 10 MB.</span>
              </div>
            </a-form-item>
            <a-form-item label="Nhạc nền (không bắt buộc)"><a-input v-model:value="form.musicUrl" placeholder="Dán liên kết nhạc HTTPS" /><span class="greeting-help">Nhạc chỉ phát sau khi người nhận chạm mở thiệp.</span></a-form-item>
            <a-form-item label="Ngày hết hạn (không bắt buộc)"><a-input v-model:value="form.expiresAtLocal" type="datetime-local" /></a-form-item>
            <div class="greeting-form-actions"><a-button :loading="saving" @click="save(false)">{{ cardId ? 'Lưu thay đổi' : 'Lưu bản nháp' }}</a-button><a-button type="primary" :loading="saving" @click="save(true)">Lưu và tạo QR</a-button></div>
          </a-form>
        </a-card>
        <div class="greeting-preview-column">
          <a-card title="Xem trước trên điện thoại" :bordered="false">
            <div class="greeting-card-preview" :class="previewTheme"><div class="preview-flower">✿</div><img v-if="imagePreview" class="preview-photo" :src="imagePreview" alt="Ảnh trên thiệp"><p class="preview-to">Gửi {{ form.recipientName || 'người thương' }}</p><p class="preview-message">{{ form.message || 'Lời chúc của bạn sẽ xuất hiện tại đây…' }}</p><p class="preview-from">{{ form.senderName || 'Người gửi' }}</p><small>Tiệm Bánh Hihi</small></div>
          </a-card>
          <a-card v-if="card?.status === 'Active' && qrDataUrl" title="QR thiệp đã sẵn sàng" :bordered="false">
            <div class="greeting-qr-panel"><img :src="qrDataUrl" alt="QR mở thiệp"><a-typography-paragraph copyable>{{ publicUrl }}</a-typography-paragraph><div class="greeting-form-actions"><a-button @click="copyLink">Sao chép link</a-button><a-button type="primary" @click="downloadQr">Tải QR</a-button></div></div>
          </a-card>
        </div>
      </div>
    </a-spin>
  </div>
</template>

<style scoped>
.greeting-editor-heading { display:flex; justify-content:space-between; align-items:flex-end; gap:16px; }
.greeting-editor-heading h1 { font-family:'Playfair Display',Georgia,serif; margin:0 0 6px; color:#38282a; }
.greeting-editor-heading p:last-child { color:#75676a; margin:0; }
.greeting-kicker { color:#a23546; font-size:11px; font-weight:700; letter-spacing:.14em; margin:0 0 8px; }
.greeting-editor-grid { display:grid; grid-template-columns:minmax(0,1.15fr) minmax(290px,.85fr); gap:20px; align-items:start; }
.greeting-preview-column { display:grid; gap:20px; }
.greeting-name-row { display:grid; grid-template-columns:1fr 1fr; gap:14px; }
.greeting-help { display:block; color:#88797a; font-size:12px; margin-top:6px; }
.greeting-form-actions { display:flex; flex-wrap:wrap; justify-content:flex-end; gap:10px; }
.greeting-card-preview { min-height:380px; padding:42px 26px 30px; display:flex; flex-direction:column; align-items:center; justify-content:center; text-align:center; border:1px solid #eadbd2; border-radius:18px; background:#fff8f5; color:#342729; }
.preview-flower { color:#a23546; font-size:38px; }
.preview-to { color:#806d6d; margin:10px 0; }
.preview-message { font-family:'Allura','Segoe Print','Bradley Hand',cursive; font-size:25px; line-height:1.55; white-space:pre-wrap; }
.preview-from { align-self:flex-end; margin:18px 10px 22px; font-family:'Allura','Segoe Print','Bradley Hand',cursive; }
.greeting-card-preview small { color:#a23546; letter-spacing:.12em; text-transform:uppercase; }
.greeting-theme-rose { background:#fff4f4; border-color:#edc4c8; }
.greeting-theme-sage { background:#f3f8f1; border-color:#cbdac8; }
.greeting-theme-lavender { background:#f8f4fc; border-color:#ddd0ec; }
.greeting-image-picker { display:flex; flex-direction:column; gap:10px; }
.greeting-image-picker img { width:100%; max-width:360px; max-height:240px; object-fit:cover; border-radius:14px; }
.greeting-image-placeholder { min-height:110px; display:grid; place-items:center; border:1px dashed #d8c2bf; border-radius:14px; color:#8a7777; background:#fbf7f5; }
.greeting-image-actions { display:flex; align-items:center; gap:12px; }
.greeting-image-upload { display:inline-flex; align-items:center; min-height:34px; padding:0 14px; border:1px solid #d9c3c0; border-radius:8px; color:#654b4d; cursor:pointer; }
.greeting-image-upload input { position:absolute; width:1px; height:1px; opacity:0; pointer-events:none; }
.preview-photo { width:min(100%,210px); max-height:180px; object-fit:cover; border-radius:12px; box-shadow:0 8px 22px rgba(95,52,48,.13); margin:4px auto 18px; }
.greeting-qr-panel { display:flex; align-items:center; flex-direction:column; text-align:center; gap:10px; }
.greeting-qr-panel img { width:min(100%,260px); }
@media(max-width:900px) { .greeting-editor-grid { grid-template-columns:1fr; } }
@media(max-width:600px) { .greeting-editor-heading { align-items:flex-start; flex-direction:column; } .greeting-name-row { grid-template-columns:1fr; gap:0; } }
</style>
