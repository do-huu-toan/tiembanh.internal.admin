<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({ middleware: ['auth'] })

const route = useRoute()
const api = useApi()
const { canPermission } = useAuthorize()
const materials = ref<any[]>([])
const documents = ref<any[]>([])
const loading = ref(false)
const materialId = ref<number | undefined>(Number(route.query.materialId) || undefined)
const type = ref('')
const fromDate = ref('')
const toDate = ref('')
const typeText: Record<string, string> = {
  RECEIPT: 'Nhập kho', ADJUSTMENT: 'Kiểm kê', ORDER_ISSUE: 'Xuất theo đơn',
  OPENING: 'Tồn đầu kỳ', RETURN: 'Trả lại', REVERSAL: 'Điều chỉnh đảo'
}
const visibleDocuments = computed(() => type.value
  ? documents.value.filter(x => x.type === type.value)
  : documents.value)
const formatQty = (value: number) => Number(value || 0).toLocaleString('vi-VN', { maximumFractionDigits: 3 })
const formatDate = (value: string) => new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short'
}).format(new Date(value))

const load = async () => {
  if (!canPermission('materials')) return
  loading.value = true
  try {
    const toExclusive = toDate.value ? new Date(`${toDate.value}T00:00:00`) : null
    if (toExclusive) toExclusive.setDate(toExclusive.getDate() + 1)
    const [materialResponse, documentResponse] = await Promise.all([
      api.get('/materials', { params: { includeInactive: true } }),
      api.get('/inventory/documents', { params: {
        materialId: materialId.value,
        from: fromDate.value ? new Date(`${fromDate.value}T00:00:00`).toISOString() : undefined,
        to: toExclusive?.toISOString()
      } })
    ])
    materials.value = materialResponse.data
    documents.value = documentResponse.data
  } catch (error: any) {
    message.error(error?.response?.data || 'Không tải được lịch sử kho')
  } finally { loading.value = false }
}

onMounted(load)
</script>

<template>
  <div class="page-stack inventory-history-page">
    <div class="page-title">
      <div><h2>Lịch sử kho</h2><p>Phiếu nhập, xuất theo đơn và kiểm kê nguyên liệu.</p></div>
      <a-button @click="navigateTo('/products?tab=materials')">Về Nguyên liệu</a-button>
    </div>
    <a-alert v-if="!canPermission('materials')" type="warning" message="Bạn chưa có quyền xem lịch sử kho." show-icon />
    <template v-else>
      <a-card>
        <div class="history-filters">
          <a-select v-model:value="materialId" allow-clear placeholder="Nguyên liệu" :options="materials.map(x => ({ label: x.name, value: x.id }))" />
          <a-select v-model:value="type" :options="[{ label: 'Tất cả loại', value: '' }, ...Object.entries(typeText).map(([value, label]) => ({ value, label }))]" />
          <a-input v-model:value="fromDate" type="date" />
          <a-input v-model:value="toDate" type="date" />
          <a-button type="primary" @click="load">Lọc</a-button>
        </div>
      </a-card>
      <a-spin :spinning="loading">
        <a-card v-for="document in visibleDocuments" :key="document.id" class="history-card">
          <div class="history-head">
            <strong>#{{ document.id }} · {{ typeText[document.type] || document.type }}</strong>
            <span>{{ formatDate(document.occurredAt) }}</span>
          </div>
          <p v-if="document.orderCode">Đơn hàng: {{ document.orderCode }}</p>
          <p v-if="document.note">{{ document.note }}</p>
          <div v-for="line in document.lines" :key="`${document.id}-${line.materialId}-${line.quantityDelta}`" class="history-line">
            <span>{{ line.materialName }}</span>
            <strong :class="Number(line.quantityDelta) < 0 ? 'negative' : 'positive'">
              {{ Number(line.quantityDelta) > 0 ? '+' : '' }}{{ formatQty(line.quantityDelta) }} {{ line.unit }}
            </strong>
          </div>
          <small>Người ghi: {{ document.createdBy }}</small>
        </a-card>
        <a-empty v-if="!loading && !visibleDocuments.length" description="Chưa có phiếu kho" />
      </a-spin>
    </template>
  </div>
</template>

<style scoped>
.history-filters { display: grid; grid-template-columns: minmax(160px, 2fr) minmax(130px, 1fr) 150px 150px auto; gap: 8px; }
.history-card { margin-bottom: 12px; }
.history-head, .history-line { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
.history-head { margin-bottom: 8px; }
.history-line { padding: 7px 0; border-top: 1px solid #f1f1f1; }
.history-card small { color: #667085; }
.positive { color: #237a40; }
.negative { color: #bd3d3d; }
@media (max-width: 768px) {
  .history-filters { grid-template-columns: 1fr 1fr; }
  .history-filters .ant-select:first-child { grid-column: 1 / 3; }
  .history-head { align-items: flex-start; flex-direction: column; }
}
</style>
