<script setup lang="ts">
import { message } from 'ant-design-vue'

type Material = {
  id: number, code: string, name: string, category?: string, unit: string,
  minStock: number, isActive: boolean, onHand: number, reserved: number, available: number
}
type ReceiptLine = { materialId?: number, inputQuantity: number, inputUnit: string, conversionFactor: number }

const api = useApi()
const { canPermission } = useAuthorize()
const materials = ref<Material[]>([])
const loading = ref(false)
const saving = ref(false)
const keyword = ref('')
const showInactive = ref(false)
const lowOnly = ref(false)
const page = ref(1)
const pageSize = 12
const materialModalOpen = ref(false)
const receiptModalOpen = ref(false)
const countModalOpen = ref(false)
const returnModalOpen = ref(false)
const receiptRequestId = ref('')
const countRequestId = ref('')
const returnRequestId = ref('')
const editingId = ref<number | null>(null)
const detail = ref<Material | null>(null)
const reservations = ref<any[]>([])
const form = reactive({ code: '', name: '', category: '', unit: 'cành', minStock: 0, isActive: true })
const receipt = reactive<{ note: string, lines: ReceiptLine[] }>({
  note: '', lines: [{ materialId: undefined, inputQuantity: 1, inputUnit: 'cành', conversionFactor: 1 }]
})
const count = reactive({ materialId: undefined as number | undefined, countedQuantity: 0, reason: '' })
const returnForm = reactive({
  orderCode: '', reason: '',
  lines: [{ materialId: undefined as number | undefined, quantity: 1 }]
})

const canManage = computed(() => canPermission('materials-manage'))
const canReceipt = computed(() => canPermission('inventory-manage'))
const canCount = computed(() => canPermission('inventory-adjust'))
const filtered = computed(() => materials.value.filter(x =>
  (!lowOnly.value || Number(x.available) <= Number(x.minStock)) &&
  (!keyword.value.trim() || `${x.code} ${x.name} ${x.category || ''}`.toLowerCase().includes(keyword.value.trim().toLowerCase()))
))
const paged = computed(() => filtered.value.slice((page.value - 1) * pageSize, page.value * pageSize))
const materialOptions = computed(() => materials.value.filter(x => x.isActive).map(x => ({ label: `${x.name} (${x.unit})`, value: x.id })))
const filterMaterialOption = (input: string, option: any) =>
  String(option?.label || '').toLowerCase().includes(input.toLowerCase())
const materialById = (id?: number) => materials.value.find(x => x.id === id)
const selectReceiptMaterial = (line: ReceiptLine, id: number) => {
  line.materialId = id
  line.inputUnit = materialById(id)?.unit || ''
  line.conversionFactor = 1
}
const selectCountMaterial = (id: number) => {
  count.materialId = id
  count.countedQuantity = Number(materialById(id)?.onHand || 0)
}
const lowCount = computed(() => materials.value.filter(x => x.isActive && Number(x.available) <= Number(x.minStock)).length)
const shortageCount = computed(() => materials.value.filter(x => Number(x.available) < 0).length)
const formatQty = (value: number) => Number(value || 0).toLocaleString('vi-VN', { maximumFractionDigits: 3 })

const loadMaterials = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/materials', { params: { includeInactive: showInactive.value } })
    materials.value = data
  } catch {
    message.error('Không tải được nguyên liệu')
  } finally {
    loading.value = false
  }
}

const openCreate = () => {
  editingId.value = null
  Object.assign(form, { code: '', name: '', category: '', unit: 'cành', minStock: 0, isActive: true })
  materialModalOpen.value = true
}
const openEdit = (material: Material) => {
  editingId.value = material.id
  Object.assign(form, {
    code: material.code, name: material.name, category: material.category || '',
    unit: material.unit, minStock: material.minStock, isActive: material.isActive
  })
  materialModalOpen.value = true
}
const openDetail = async (material: Material) => {
  detail.value = material
  try {
    const { data } = await api.get(`/materials/${material.id}/reservations`)
    reservations.value = data
  } catch {
    reservations.value = []
  }
}
const saveMaterial = async () => {
  saving.value = true
  try {
    if (editingId.value) {
      await api.put(`/materials/${editingId.value}`, form)
      message.success('Đã lưu nguyên liệu')
    } else {
      const { data } = await api.post('/materials', form)
      message.success(`Đã thêm nguyên liệu (${data.code})`)
    }
    materialModalOpen.value = false
    await loadMaterials()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được nguyên liệu')
  } finally { saving.value = false }
}

const openReceipt = (material?: Material) => {
  receiptRequestId.value = crypto.randomUUID()
  receipt.note = ''
  receipt.lines = [{ materialId: material?.id, inputQuantity: 1, inputUnit: material?.unit || 'cành', conversionFactor: 1 }]
  receiptModalOpen.value = true
}
const addReceiptLine = () => receipt.lines.push({ materialId: undefined, inputQuantity: 1, inputUnit: 'cành', conversionFactor: 1 })
const postReceipt = async () => {
  saving.value = true
  try {
    await api.post('/inventory/receipts', { ...receipt, requestId: receiptRequestId.value })
    message.success('Đã nhập kho')
    receiptModalOpen.value = false
    await loadMaterials()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không nhập được kho')
  } finally { saving.value = false }
}

const openCount = (material?: Material) => {
  countRequestId.value = crypto.randomUUID()
  count.materialId = material?.id
  count.countedQuantity = Number(material?.onHand || 0)
  count.reason = ''
  countModalOpen.value = true
}
const postCount = async () => {
  saving.value = true
  try {
    await api.post('/inventory/counts', { ...count, requestId: countRequestId.value })
    message.success('Đã ghi kiểm kê')
    countModalOpen.value = false
    await loadMaterials()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không ghi được kiểm kê')
  } finally { saving.value = false }
}
const openReturn = () => {
  returnRequestId.value = crypto.randomUUID()
  returnForm.orderCode = ''
  returnForm.reason = ''
  returnForm.lines = [{ materialId: undefined, quantity: 1 }]
  returnModalOpen.value = true
}
const postReturn = async () => {
  saving.value = true
  try {
    await api.post('/inventory/returns', { ...returnForm, requestId: returnRequestId.value })
    message.success('Đã trả nguyên liệu vào kho')
    returnModalOpen.value = false
    await loadMaterials()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không trả được nguyên liệu')
  } finally { saving.value = false }
}

watch([keyword, lowOnly], () => { page.value = 1 })
watch(showInactive, loadMaterials)
onMounted(loadMaterials)
</script>

<template>
  <div class="materials-tab">
    <div class="material-toolbar">
      <a-input v-model:value="keyword" class="search-input" placeholder="Tìm tên hoặc mã nguyên liệu" allow-clear />
      <a-button v-if="canManage" type="primary" @click="openCreate">+ Nguyên liệu</a-button>
      <div class="desktop-actions">
        <a-button v-if="canReceipt" @click="openReceipt()">Nhập kho</a-button>
        <a-button v-if="canCount" @click="openCount()">Kiểm kê</a-button>
        <a-button v-if="canReceipt" @click="openReturn()">Trả lại kho</a-button>
        <a-button @click="navigateTo('/inventory/history')">Lịch sử kho</a-button>
      </div>
      <a-dropdown class="mobile-actions" placement="bottomRight">
        <a-button>Thao tác ⋯</a-button>
        <template #overlay>
          <a-menu>
            <a-menu-item v-if="canReceipt" @click="openReceipt()">Nhập kho</a-menu-item>
            <a-menu-item v-if="canCount" @click="openCount()">Kiểm kê</a-menu-item>
            <a-menu-item v-if="canReceipt" @click="openReturn()">Trả lại kho</a-menu-item>
            <a-menu-item @click="navigateTo('/inventory/history')">Lịch sử kho</a-menu-item>
          </a-menu>
        </template>
      </a-dropdown>
    </div>
    <div class="material-filters">
      <a-checkbox v-model:checked="lowOnly">Chỉ hiện sắp hết</a-checkbox>
      <a-checkbox v-model:checked="showInactive">Hiện nguyên liệu ngừng dùng</a-checkbox>
      <a-tag color="orange">Sắp hết: {{ lowCount }}</a-tag>
      <a-tag v-if="shortageCount" color="red">Thiếu kho: {{ shortageCount }}</a-tag>
    </div>
    <a-spin :spinning="loading">
      <a-row :gutter="[12, 12]" class="material-grid">
        <a-col v-for="material in paged" :key="material.id" :xs="24" :sm="12" :lg="8" :xl="6">
          <a-card class="material-card">
            <a-tag :color="!material.isActive ? 'default' : Number(material.available) < 0 ? 'red' : Number(material.available) <= Number(material.minStock) ? 'orange' : 'green'">
              {{ !material.isActive ? 'Ngừng dùng' : Number(material.available) < 0 ? 'Thiếu kho' : Number(material.available) <= Number(material.minStock) ? 'Sắp hết' : 'Đủ kho' }}
            </a-tag>
            <h3>{{ material.name }}</h3>
            <small>{{ material.code }} · {{ material.unit }} <span v-if="material.category">· {{ material.category }}</span></small>
            <strong>Có thể dùng: {{ formatQty(material.available) }} {{ material.unit }}</strong>
            <div class="stock-numbers">
              <span>Tồn: {{ formatQty(material.onHand) }}</span>
              <span>Đang giữ: {{ formatQty(material.reserved) }}</span>
              <span>Ngưỡng: {{ formatQty(material.minStock) }}</span>
            </div>
            <div class="material-actions">
              <a-button @click="openDetail(material)">Xem</a-button>
              <a-button v-if="canManage" @click="openEdit(material)">Sửa</a-button>
            </div>
          </a-card>
        </a-col>
      </a-row>
      <a-empty v-if="!loading && !paged.length" description="Chưa có nguyên liệu" />
    </a-spin>
    <a-pagination v-if="filtered.length > pageSize" v-model:current="page" :total="filtered.length" :page-size="pageSize" class="material-pagination" />

    <a-modal v-model:open="materialModalOpen" :title="editingId ? 'Sửa nguyên liệu' : 'Thêm nguyên liệu'" :confirm-loading="saving" @ok="saveMaterial">
      <a-form layout="vertical">
        <a-form-item label="Tên nguyên liệu" required><a-input v-model:value="form.name" /></a-form-item>
        <a-form-item label="Nhóm"><a-input v-model:value="form.category" /></a-form-item>
        <a-form-item label="Đơn vị gốc" required><a-input v-model:value="form.unit" placeholder="cành, tờ, mét..." /></a-form-item>
        <a-form-item label="Ngưỡng cảnh báo"><a-input-number v-model:value="form.minStock" :min="0" :precision="3" style="width: 100%" /></a-form-item>
        <a-form-item v-if="editingId"><a-checkbox v-model:checked="form.isActive">Đang dùng</a-checkbox></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="receiptModalOpen" title="Nhập kho" width="720px" :confirm-loading="saving" @ok="postReceipt">
      <div v-for="(line, index) in receipt.lines" :key="index" class="receipt-line">
        <a-select
          :value="line.materialId"
          :options="materialOptions"
          show-search
          :filter-option="filterMaterialOption"
          placeholder="Nguyên liệu"
          @change="(id: number) => selectReceiptMaterial(line, id)"
        />
        <a-input-number v-model:value="line.inputQuantity" :min="0.001" :precision="3" placeholder="Số lượng" />
        <a-input v-model:value="line.inputUnit" placeholder="Đơn vị nhập" />
        <a-input-number v-model:value="line.conversionFactor" :min="0.001" :precision="3" placeholder="Hệ số" />
        <span>= {{ formatQty(line.inputQuantity * line.conversionFactor) }} {{ materialById(line.materialId)?.unit || '' }}</span>
        <a-button danger type="text" :disabled="receipt.lines.length === 1" @click="receipt.lines.splice(index, 1)">Xóa</a-button>
      </div>
      <a-button style="margin: 12px 0" @click="addReceiptLine">+ Dòng nhập</a-button>
      <a-textarea v-model:value="receipt.note" placeholder="Ghi chú phiếu nhập" :rows="2" />
    </a-modal>

    <a-modal v-model:open="countModalOpen" title="Kiểm kê nguyên liệu" :confirm-loading="saving" @ok="postCount">
      <a-form layout="vertical">
        <a-form-item label="Nguyên liệu" required>
          <a-select
            :value="count.materialId"
            :options="materialOptions"
            show-search
            :filter-option="filterMaterialOption"
            @change="selectCountMaterial"
          />
        </a-form-item>
        <p>Tồn đang ghi: {{ formatQty(materialById(count.materialId)?.onHand || 0) }} {{ materialById(count.materialId)?.unit }}</p>
        <a-form-item label="Số thực đếm" required><a-input-number v-model:value="count.countedQuantity" :min="0" :precision="3" style="width: 100%" /></a-form-item>
        <a-form-item label="Lý do" required><a-textarea v-model:value="count.reason" :rows="3" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="returnModalOpen" title="Trả nguyên liệu vào kho" :confirm-loading="saving" @ok="postReturn">
      <a-form layout="vertical">
        <a-form-item label="Mã đơn hàng" required><a-input v-model:value="returnForm.orderCode" /></a-form-item>
        <a-form-item label="Lý do" required><a-textarea v-model:value="returnForm.reason" :rows="2" /></a-form-item>
      </a-form>
      <div v-for="(line, index) in returnForm.lines" :key="index" class="return-line">
        <a-select
          v-model:value="line.materialId"
          :options="materialOptions"
          show-search
          :filter-option="filterMaterialOption"
          placeholder="Nguyên liệu"
        />
        <a-input-number v-model:value="line.quantity" :min="0.001" :precision="3" />
        <a-button danger type="text" :disabled="returnForm.lines.length === 1" @click="returnForm.lines.splice(index, 1)">Xóa</a-button>
      </div>
      <a-button style="margin-top: 10px" @click="returnForm.lines.push({ materialId: undefined, quantity: 1 })">+ Nguyên liệu</a-button>
    </a-modal>

    <a-drawer :open="!!detail" :title="detail?.name" @close="detail = null">
      <template v-if="detail">
        <p>Mã: {{ detail.code }}</p>
        <p>Tồn thực tế: {{ formatQty(detail.onHand) }} {{ detail.unit }}</p>
        <p>Đang giữ: {{ formatQty(detail.reserved) }} {{ detail.unit }}</p>
        <p><strong>Có thể dùng: {{ formatQty(detail.available) }} {{ detail.unit }}</strong></p>
        <h3>Đơn đang giữ</h3>
        <p v-for="held in reservations" :key="held.orderId">
          <NuxtLink :to="`/orders/${held.orderId}`">{{ held.orderCode }}</NuxtLink>
          · {{ formatQty(held.quantity) }} {{ detail.unit }}
        </p>
        <a-empty v-if="!reservations.length" description="Không có đơn đang giữ" />
        <a-button @click="navigateTo({ path: '/inventory/history', query: { materialId: detail.id } })">Xem lịch sử</a-button>
      </template>
    </a-drawer>
  </div>
</template>

<style scoped>
.materials-tab { display: grid; gap: 16px; }
.material-toolbar, .material-filters, .material-actions, .desktop-actions { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.material-toolbar .search-input { flex: 1 1 240px; }
.mobile-actions { display: none; }
.material-card { height: 100%; }
.material-card :deep(.ant-card-body) { display: flex; flex-direction: column; align-items: flex-start; gap: 8px; height: 100%; }
.material-card h3 { margin: 0; font-size: 18px; }
.material-card small { color: #667085; }
.material-card strong { color: #2c3e50; }
.stock-numbers { display: flex; flex-wrap: wrap; gap: 6px 12px; font-size: 13px; }
.material-actions { margin-top: auto; width: 100%; }
.material-pagination { justify-self: end; }
.receipt-line { display: grid; grid-template-columns: 1.5fr .8fr .9fr .8fr 1fr auto; align-items: center; gap: 8px; margin-bottom: 8px; }
.return-line { display: grid; grid-template-columns: minmax(0, 1fr) 120px auto; gap: 8px; margin-bottom: 8px; }
@media (max-width: 768px) {
  .material-toolbar .search-input { flex-basis: 100%; }
  .desktop-actions { display: none; }
  .mobile-actions { display: inline-flex; }
  .material-card h3 { font-size: 16px; }
  .receipt-line { grid-template-columns: 1fr 1fr; }
  .receipt-line .ant-select { grid-column: 1 / 3; }
  .return-line { grid-template-columns: minmax(0, 1fr) 95px auto; }
}
</style>
