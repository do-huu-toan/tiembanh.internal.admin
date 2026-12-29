<script setup lang="ts">
import { message } from 'ant-design-vue'

type OrderItem = { productId?: number, productName: string, quantity: number }
type PlanLine = { materialId: number, quantity: number }
type Material = {
  id: number, name: string, unit: string, onHand: number, reserved: number, available: number, isActive: boolean
}

const props = withDefaults(defineProps<{
  items: OrderItem[]
  modelValue: PlanLine[]
  noMaterials: boolean
  disabled?: boolean
  autoSuggest?: boolean
  currentReserved?: Array<PlanLine & { isReserved?: boolean }>
}>(), { disabled: false, autoSuggest: false, currentReserved: () => [] })

const emit = defineEmits<{
  'update:modelValue': [value: PlanLine[]]
  'update:noMaterials': [value: boolean]
}>()

const api = useApi()
const materials = ref<Material[]>([])
const suggesting = ref(false)
const materialsLoaded = ref(false)
const missingRecipes = ref<string[]>([])
const missingMaterialPlans = computed(() => [...new Set([
  ...missingRecipes.value,
  ...props.items.filter(x => !x.productId && x.productName.trim()).map(x => x.productName.trim())
])])
let suggestionVersion = 0
const materialOptions = computed(() => materials.value.filter(x => x.isActive).map(x => ({
  label: `${x.name} (${x.unit})`, value: x.id
})))
const optionsForLine = (currentMaterialId?: number) => {
  const usedIds = new Set(props.modelValue.map(x => x.materialId))
  return materialOptions.value.map(option => ({
    ...option,
    disabled: option.value !== currentMaterialId && usedIds.has(option.value)
  }))
}
const materialById = (id: number) => materials.value.find(x => x.id === id)
const currentHeld = (id: number) => {
  const line = props.currentReserved?.find(x => x.materialId === id)
  return line && line.isReserved !== false ? line.quantity : 0
}
const remaining = (line: PlanLine) => {
  const material = materialById(line.materialId)
  return material ? Number(material.available) + Number(currentHeld(line.materialId)) - Number(line.quantity || 0) : 0
}

const loadMaterials = async () => {
  try {
    const { data } = await api.get('/materials')
    materials.value = data
    materialsLoaded.value = true
  } catch {
    message.error('Không tải được danh sách nguyên liệu')
  }
}

const updateLine = (index: number, change: Partial<PlanLine>) => {
  const lines = props.modelValue.map((line, lineIndex) => lineIndex === index ? { ...line, ...change } : line)
  emit('update:modelValue', lines)
  emit('update:noMaterials', false)
}

const removeLine = (index: number) => emit('update:modelValue', props.modelValue.filter((_, i) => i !== index))

const addLine = () => {
  const next = materialOptions.value.find(x => !props.modelValue.some(line => line.materialId === x.value))
  if (!next) return
  emit('update:modelValue', [...props.modelValue, { materialId: next.value, quantity: 1 }])
  emit('update:noMaterials', false)
}

const toggleNoMaterials = (value: boolean) => {
  emit('update:noMaterials', value)
  if (value) emit('update:modelValue', [])
}

const suggestFromRecipes = async () => {
  if (props.disabled) return
  suggesting.value = true
  const version = ++suggestionVersion
  try {
    const totals = new Map<number, number>()
    const missing: string[] = []
    for (const item of props.items) {
      if (!item.productId) {
        if (item.productName.trim()) missing.push(item.productName)
        continue
      }
      const { data } = await api.get(`/products/${item.productId}/materials`)
      if (!data.length) missing.push(item.productName)
      for (const line of data) {
        totals.set(line.materialId, (totals.get(line.materialId) || 0) + Number(line.quantity) * Number(item.quantity || 0))
      }
    }
    if (version === suggestionVersion) {
      missingRecipes.value = missing
      emit('update:modelValue', [...totals].map(([materialId, quantity]) => ({ materialId, quantity })))
      emit('update:noMaterials', false)
    }
  } catch {
    message.error('Không tính được định mức nguyên liệu')
  } finally {
    if (version === suggestionVersion) suggesting.value = false
  }
}

onMounted(loadMaterials)
watch(() => props.items.filter(x => x.productId).map(x => `${x.productId}:${x.quantity}`).join('|'), () => {
  if (props.autoSuggest) suggestFromRecipes()
})
defineExpose({ suggestFromRecipes })
</script>

<template>
  <div class="order-materials-editor">
    <div class="material-editor-head">
      <p>Định mức chỉ là gợi ý. Hãy kiểm tra lượng dùng cho đơn này trước khi lưu.</p>
      <a-button :loading="suggesting" :disabled="disabled" @click="suggestFromRecipes">Lấy theo định mức</a-button>
    </div>
    <a-alert
      v-if="missingMaterialPlans.length"
      type="warning"
      show-icon
      :message="`Chưa có định mức: ${missingMaterialPlans.join(', ')}. Hãy khai nguyên liệu thủ công.`"
      style="margin-bottom: 12px"
    />
    <div v-for="(line, index) in modelValue" :key="index" class="material-line">
      <a-select
        :value="line.materialId"
        show-search
        :filter-option="(input: string, option: any) => String(option?.label || '').toLowerCase().includes(input.toLowerCase())"
        :options="optionsForLine(line.materialId)"
        :disabled="disabled || noMaterials"
        placeholder="Chọn nguyên liệu"
        @change="(value: number) => updateLine(index, { materialId: value })"
      />
      <a-input-number
        :value="line.quantity"
        :min="0.001"
        :precision="3"
        :disabled="disabled || noMaterials"
        @change="(value: number | null) => updateLine(index, { quantity: Number(value || 0) })"
      />
      <span>{{ materialById(line.materialId)?.unit || '-' }}</span>
      <small :class="{ shortage: remaining(line) < 0 }">
        Còn sau giữ: {{ remaining(line) }}
      </small>
      <a-button danger type="text" :disabled="disabled || noMaterials" @click="removeLine(index)">Xóa</a-button>
    </div>
    <a-button :disabled="disabled || noMaterials || !materialOptions.length" @click="addLine">+ Nguyên liệu</a-button>
    <div class="no-materials-row">
      <a-checkbox :checked="noMaterials" :disabled="disabled" @change="(event: any) => toggleNoMaterials(event.target.checked)">
        Đơn này không dùng nguyên liệu
      </a-checkbox>
    </div>
    <a-alert v-if="materialsLoaded && modelValue.some(x => remaining(x) < 0) && !disabled" type="error" show-icon message="Nguyên liệu không đủ để giữ cho đơn." />
  </div>
</template>

<style scoped>
.order-materials-editor { display: grid; gap: 12px; }
.material-editor-head { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
.material-editor-head p { margin: 0; color: #667085; }
.material-line { display: grid; grid-template-columns: minmax(150px, 2fr) 110px 50px minmax(130px, 1fr) auto; align-items: center; gap: 8px; }
.material-line small { color: #667085; }
.material-line .shortage { color: #c43d3d; font-weight: 600; }
.no-materials-row { margin-top: 4px; }
@media (max-width: 768px) {
  .material-editor-head { align-items: stretch; flex-direction: column; }
  .material-line { grid-template-columns: minmax(0, 1fr) 95px 42px; }
  .material-line small { grid-column: 1 / 3; }
  .material-line .ant-btn { justify-self: end; }
}
</style>
