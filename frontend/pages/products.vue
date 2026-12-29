<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const { compressImages } = useImageCompression()
const assetBase = useRuntimeConfig().public.assetBase
const products = ref<any[]>([])
const total = ref(0)
const loading = ref(false)
const saving = ref(false)
const keyword = ref('')
const page = ref(1)
const pageSize = ref(12)
const modalOpen = ref(false)
const editingId = ref<number | null>(null)
const uploadFileList = ref<any[]>([])
const currentImages = ref<any[]>([])
let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null
const productSkeletonRows = Array.from({ length: 8 }, (_, index) => index + 1)

const formState = reactive({
  name: '',
  price: 0,
  description: ''
})

const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const productImages = (product: any) => product.images || []
const productPrimaryImage = (product: any) =>
  product.primaryThumbnailUrl ||
  productImages(product)[0]?.thumbnailUrl ||
  productImages(product)[0]?.imageUrl ||
  product.primaryImageUrl ||
  product.imageUrl

const loadProducts = async () => {
  loading.value = true
  try {
    const { data } = await api.get('/products/paged', {
      params: {
        keyword: keyword.value,
        page: page.value,
        pageSize: pageSize.value
      }
    })
    products.value = data.items
    total.value = data.total
  } finally {
    loading.value = false
  }
}

const handlePageChange = async (nextPage: number, nextPageSize: number) => {
  page.value = nextPage
  pageSize.value = nextPageSize
  await loadProducts()
}

const resetForm = () => {
  editingId.value = null
  formState.name = ''
  formState.price = 0
  formState.description = ''
  uploadFileList.value = []
  currentImages.value = []
}

const openCreate = () => {
  resetForm()
  modalOpen.value = true
}

const openEdit = async (record: any) => {
  editingId.value = record.id
  formState.name = record.name
  formState.price = record.price
  formState.description = record.description || ''
  uploadFileList.value = []

  const { data } = await api.get(`/products/${record.id}`)
  currentImages.value = data.images || []
  modalOpen.value = true
}

const onUploadChange = ({ fileList }: any) => {
  uploadFileList.value = fileList
}

const saveProduct = async () => {
  if (!formState.name.trim()) {
    message.error('Tên sản phẩm là bắt buộc')
    return
  }

  if (!formState.price || formState.price <= 0) {
    message.error('Giá bán là bắt buộc')
    return
  }

  saving.value = true
  try {
    const body = new FormData()
    body.append('name', formState.name)
    body.append('price', String(formState.price))
    body.append('description', formState.description)

    const selectedImages = uploadFileList.value
      .map((fileWrapper) => fileWrapper.originFileObj)
      .filter((file): file is File => file instanceof File)
    const compressedImages = await compressImages(selectedImages)
    compressedImages.forEach((file) => body.append('images', file))

    if (editingId.value) {
      await api.put(`/products/${editingId.value}`, body)
      message.success('Đã cập nhật sản phẩm')
    } else {
      await api.post('/products', body)
      message.success('Đã tạo sản phẩm')
    }

    modalOpen.value = false
    await loadProducts()
  } catch (error: any) {
    message.error(error?.response?.data || 'Không lưu được sản phẩm')
  } finally {
    saving.value = false
  }
}

const removeProduct = async (id: number) => {
  await api.delete(`/products/${id}`)
  message.success('Đã xóa sản phẩm khỏi danh sách')
  await loadProducts()
}

const removeImage = async (productId: number, imageId: number) => {
  await api.delete(`/products/${productId}/images/${imageId}`)
  currentImages.value = currentImages.value.filter((image) => image.id !== imageId)
  message.success('Đã xóa ảnh')
  await loadProducts()
}

watch(keyword, () => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer)
  }

  searchDebounceTimer = setTimeout(() => {
    page.value = 1
    loadProducts()
  }, 300)
})

onMounted(loadProducts)

onBeforeUnmount(() => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer)
  }
})
</script>

<template>
  <div class="page-stack product-management-page">
    <div class="page-title">
      <div>
        <h2>Sản phẩm</h2>
        <p>Quản lý sản phẩm và hình ảnh.</p>
      </div>
    </div>

    <div class="toolbar product-toolbar">
      <a-input
        v-model:value="keyword"
        class="search-input"
        placeholder="Tìm sản phẩm"
        allow-clear
      />
      <a-button type="primary" @click="openCreate">Thêm sản phẩm</a-button>
    </div>

    <a-row v-if="loading" :gutter="[12, 12]" class="product-grid">
      <a-col v-for="row in productSkeletonRows" :key="row" :xs="12" :sm="12" :lg="8" :xl="6">
        <a-card class="product-card product-card-skeleton">
          <div class="product-cover product-cover-skeleton">
            <a-skeleton-image active />
          </div>
          <a-skeleton active :paragraph="{ rows: 3 }" />
        </a-card>
      </a-col>
    </a-row>

    <template v-else>
      <a-row :gutter="[12, 12]" class="product-grid">
        <a-col v-for="product in products" :key="product.id" :xs="12" :sm="12" :lg="8" :xl="6">
          <a-card class="product-card">
            <img
              v-if="productPrimaryImage(product)"
              :src="`${assetBase}${productPrimaryImage(product)}`"
              class="product-cover"
              alt="Ảnh sản phẩm"
              loading="lazy"
              decoding="async"
            />
          <div v-else class="product-empty">Chưa có ảnh</div>

          <div class="product-meta">
            <a-tag color="green">Đang bán</a-tag>
            <h3>{{ product.name }}</h3>
            <span v-if="productImages(product).length > 1" class="product-image-count">
              {{ productImages(product).length }} ảnh
            </span>
            <strong>{{ money(product.price) }}</strong>
          </div>

          <div class="product-actions">
            <a-button @click="openEdit(product)">Sửa</a-button>
            <a-popconfirm title="Xóa sản phẩm khỏi danh sách?" @confirm="removeProduct(product.id)">
              <a-button danger>Xóa</a-button>
            </a-popconfirm>
          </div>
          </a-card>
        </a-col>
      </a-row>
      <a-empty v-if="products.length === 0" description="Chưa có sản phẩm" />
    </template>

    <div v-if="total > pageSize" class="pagination-row">
      <a-pagination
        :current="page"
        :page-size="pageSize"
        :total="total"
        :show-size-changer="true"
        :page-size-options="['12', '24', '48']"
        @change="handlePageChange"
        @showSizeChange="handlePageChange"
      />
    </div>

    <a-modal
      v-model:open="modalOpen"
      :title="editingId ? 'Sửa sản phẩm' : 'Tạo sản phẩm'"
      :ok-text="editingId ? 'Lưu' : 'Tạo'"
      cancel-text="Hủy"
      width="760px"
      :confirm-loading="saving"
      @ok="saveProduct"
    >
      <a-form layout="vertical">
        <a-form-item label="Tên sản phẩm" required>
          <a-input v-model:value="formState.name" size="large" />
        </a-form-item>
        <a-form-item label="Giá bán" required>
          <a-input-number
            v-model:value="formState.price"
            size="large"
            :formatter="(value: any) => `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')"
            :parser="(value: any) => value.replace(/\$\s?|(,*)/g, '')"
            style="width: 100%"
          />
        </a-form-item>
        <a-form-item label="Mô tả">
          <a-textarea v-model:value="formState.description" :rows="4" />
        </a-form-item>

        <a-form-item v-if="editingId" label="Ảnh hiện có">
          <div v-if="currentImages.length" class="edit-image-grid">
            <div v-for="image in currentImages" :key="image.id" class="edit-image-item">
              <img
                :src="`${assetBase}${image.imageUrl}`"
                alt="Ảnh sản phẩm"
                loading="lazy"
                decoding="async"
              />
              <a-popconfirm title="Xóa ảnh này?" @confirm="removeImage(editingId!, image.id)">
                <a-button size="small" danger>Xóa ảnh</a-button>
              </a-popconfirm>
            </div>
          </div>
          <a-empty v-else description="Chưa có ảnh" />
        </a-form-item>

        <a-form-item label="Thêm ảnh mới">
          <a-upload
            list-type="picture-card"
            multiple
            accept="image/*"
            :before-upload="() => false"
            :file-list="uploadFileList"
            @change="onUploadChange"
          >
            <div>Tải ảnh</div>
          </a-upload>
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<style scoped>
.product-card :deep(.ant-card-body) {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.product-empty {
  aspect-ratio: 1 / 1;
  border-radius: 8px;
  overflow: hidden;
}

.product-cover {
  display: block;
  width: 100%;
  aspect-ratio: 1 / 1;
  object-fit: cover;
}

.product-card-skeleton {
  pointer-events: none;
}

.product-cover-skeleton {
  display: flex;
  align-items: stretch;
  justify-content: stretch;
  background: #f5f5f5;
}

.product-cover-skeleton :deep(.ant-skeleton-image) {
  width: 100%;
  height: 100%;
}

.product-empty {
  display: flex;
  align-items: center;
  justify-content: center;
  background: #f5f5f5;
  color: #8c8c8c;
}

.product-meta {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.product-meta h3 {
  margin: 0;
  font-size: 18px;
  line-height: 1.4;
}

.product-meta strong {
  font-size: 16px;
  line-height: 1.4;
}

.product-image-count {
  color: #8c8c8c;
  font-size: 13px;
  line-height: 1.3;
}

.product-actions {
  display: flex;
  gap: 8px;
  margin-top: auto;
}

.product-actions .ant-btn {
  flex: 1 1 0;
}

@media (max-width: 768px) {
  .product-grid {
    margin-top: 4px;
  }

  .product-card :deep(.ant-card-body) {
    padding: 12px;
    gap: 10px;
  }

  .product-meta {
    gap: 6px;
  }

  .product-meta h3 {
    font-size: 15px;
    line-height: 1.35;
  }

  .product-meta strong {
    font-size: 14px;
  }

  .product-actions {
    flex-direction: column;
  }
}
</style>
