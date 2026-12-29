<script setup lang="ts">
import QRCode from 'qrcode'
import { message, Modal } from 'ant-design-vue'

definePageMeta({ middleware: ['auth', 'greeting-cards'] })

const api = useApi()
const cards = ref<any[]>([])
const loading = ref(false)
const keyword = ref('')
const status = ref('All')
const page = ref(1)
const pageSize = ref(10)
const total = ref(0)
const qrOpen = ref(false)
const qrDataUrl = ref('')
const selectedCard = ref<any>(null)
let searchTimer: ReturnType<typeof setTimeout> | null = null
const columns = [
  { title: 'Người nhận', key: 'recipientName' },
  { title: 'Lời chúc', key: 'message' },
  { title: 'Người gửi', key: 'senderName' },
  { title: 'Ngày tạo', key: 'createdAtUtc' },
  { title: 'Trạng thái', key: 'status' },
  { title: 'Lượt mở', key: 'openCount' },
  { title: 'Thao tác', key: 'actions', width: 220 }
]
const statusLabels: Record<string, string> = { Draft: 'Bản nháp', Active: 'Đang hoạt động', Revoked: 'Đã thu hồi', Expired: 'Hết hạn' }
const statusColors: Record<string, string> = { Draft: 'default', Active: 'green', Revoked: 'red', Expired: 'orange' }
const statusLabel = (value: string) => statusLabels[value] || value
const statusColor = (value: string) => statusColors[value] || 'default'
const formatDate = (value: string) => new Date(value).toLocaleDateString('vi-VN')
const cardUrl = (token: string) => `${window.location.origin}/card/${token}`

async function loadCards() {
  loading.value = true
  try {
    const { data } = await api.get('/greeting-cards', {
      params: { keyword: keyword.value || undefined, status: status.value, page: page.value, pageSize: pageSize.value }
    })
    cards.value = data.items
    total.value = data.total
  } catch (error: any) {
    message.error(error?.response?.data || 'Không tải được danh sách thiệp')
  } finally {
    loading.value = false
  }
}

async function showQr(card: any) {
  if (!card.publicToken || card.status !== 'Active') {
    message.warning('Hãy kích hoạt thiệp trước khi tạo QR.')
    return
  }
  selectedCard.value = card
  qrDataUrl.value = await QRCode.toDataURL(cardUrl(card.publicToken), { width: 420, margin: 2, errorCorrectionLevel: 'H' })
  qrOpen.value = true
}

function downloadQr() {
  if (!qrDataUrl.value || !selectedCard.value) return
  const anchor = document.createElement('a')
  anchor.href = qrDataUrl.value
  anchor.download = `thiep-${selectedCard.value.id}.png`
  anchor.click()
}

function changeStatus(card: any, activate: boolean) {
  Modal.confirm({
    title: activate ? 'Kích hoạt thiệp?' : 'Thu hồi liên kết thiệp?',
    content: activate ? 'Người nhận sẽ mở được thiệp bằng QR.' : 'QR/link hiện tại sẽ không còn hiển thị nội dung.',
    okText: activate ? 'Kích hoạt' : 'Thu hồi',
    cancelText: 'Hủy',
    onOk: async () => {
      try {
        await api.post(`/greeting-cards/${card.id}/${activate ? 'activate' : 'revoke'}`)
        message.success(activate ? 'Đã kích hoạt thiệp' : 'Đã thu hồi thiệp')
        await loadCards()
      } catch (error: any) {
        message.error(error?.response?.data || 'Không cập nhật được thiệp')
      }
    }
  })
}

watch(keyword, () => {
  page.value = 1
  if (searchTimer) clearTimeout(searchTimer)
  searchTimer = setTimeout(loadCards, 300)
})
watch(status, () => { page.value = 1; loadCards() })
function changePage(current: number, size: number) { page.value = current; pageSize.value = size; loadCards() }
onMounted(loadCards)
onBeforeUnmount(() => { if (searchTimer) clearTimeout(searchTimer) })
</script>

<template>
  <div class="page-stack greeting-admin">
    <div class="page-title greeting-heading">
      <div>
        <p class="greeting-kicker">MÓN QUÀ NHỎ, KHOẢNH KHẮC ĐÁNG NHỚ</p>
        <h1>Thiệp điện tử</h1>
        <p>Tạo lời chúc riêng và gửi kèm QR cùng bó bánh.</p>
      </div>
      <NuxtLink to="/greeting-cards/new"><a-button type="primary" size="large">＋ Tạo thiệp mới</a-button></NuxtLink>
    </div>

    <a-card class="greeting-list-card" :bordered="false">
      <div class="greeting-filters">
        <a-input-search v-model:value="keyword" placeholder="Tìm người gửi, người nhận, nội dung..." allow-clear />
        <a-select v-model:value="status" style="min-width: 180px">
          <a-select-option value="All">Tất cả trạng thái</a-select-option>
          <a-select-option value="Draft">Bản nháp</a-select-option>
          <a-select-option value="Active">Đang hoạt động</a-select-option>
          <a-select-option value="Revoked">Đã thu hồi</a-select-option>
          <a-select-option value="Expired">Hết hạn</a-select-option>
        </a-select>
      </div>
      <a-table :columns="columns" :data-source="cards" :loading="loading" :pagination="false" row-key="id" :scroll="{ x: 800 }">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'message'"><span class="greeting-message-preview">{{ record.message }}</span></template>
          <template v-else-if="column.key === 'createdAtUtc'">{{ formatDate(record.createdAtUtc) }}</template>
          <template v-else-if="column.key === 'status'"><a-tag :color="statusColor(record.status)">{{ statusLabel(record.status) }}</a-tag></template>
          <template v-else-if="column.key === 'actions'">
            <div class="greeting-actions">
              <NuxtLink :to="`/greeting-cards/${record.id}`">Sửa</NuxtLink>
              <a-button v-if="record.status === 'Active'" type="link" size="small" @click="showQr(record)">QR</a-button>
              <a-button v-if="record.status === 'Active'" type="link" danger size="small" @click="changeStatus(record, false)">Thu hồi</a-button>
              <a-button v-else-if="record.status !== 'Expired'" type="link" size="small" @click="changeStatus(record, true)">Kích hoạt</a-button>
            </div>
          </template>
        </template>
        <template #emptyText><a-empty description="Chưa có thiệp nào" /></template>
      </a-table>
      <div class="greeting-pagination"><a-pagination :current="page" :page-size="pageSize" :total="total" show-size-changer @change="changePage" /></div>
    </a-card>

    <a-modal v-model:open="qrOpen" title="QR thiệp điện tử" :footer="null" centered>
      <div v-if="selectedCard" class="greeting-qr-modal">
        <p>Thiệp dành cho <strong>{{ selectedCard.recipientName }}</strong></p>
        <img :src="qrDataUrl" alt="Mã QR mở thiệp điện tử">
        <a-typography-paragraph copyable>{{ cardUrl(selectedCard.publicToken) }}</a-typography-paragraph>
        <a-button type="primary" block @click="downloadQr">Tải QR để in</a-button>
      </div>
    </a-modal>
  </div>
</template>

<style scoped>
.greeting-heading { display:flex; align-items:flex-end; justify-content:space-between; gap:20px; }
.greeting-kicker { color:#a23546; font-size:11px; font-weight:700; letter-spacing:.14em; margin:0 0 8px; }
.greeting-heading h1 { font-family:'Playfair Display',Georgia,serif; color:#38282a; margin:0 0 6px; }
.greeting-heading p:last-child { color:#75676a; margin:0; }
.greeting-filters { display:flex; gap:12px; margin-bottom:18px; }
.greeting-filters :deep(.ant-input-search) { max-width:440px; }
.greeting-message-preview { display:-webkit-box; overflow:hidden; -webkit-box-orient:vertical; -webkit-line-clamp:2; max-width:360px; }
.greeting-actions { display:flex; align-items:center; gap:4px; white-space:nowrap; }
.greeting-pagination { display:flex; justify-content:flex-end; margin-top:20px; }
.greeting-qr-modal { display:flex; flex-direction:column; align-items:center; text-align:center; gap:12px; }
.greeting-qr-modal img { width:min(100%,320px); image-rendering:pixelated; }
@media(max-width:640px) { .greeting-heading { align-items:flex-start; flex-direction:column; } .greeting-filters { flex-direction:column; } }
</style>





