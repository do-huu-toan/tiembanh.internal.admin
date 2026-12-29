<script setup lang="ts">
import dayjs, { type Dayjs } from 'dayjs'

definePageMeta({
  middleware: ['auth']
})

const api = useApi()
const { canPermission } = useAuthorize()
const summary = ref<any>(null)
const chart = ref<any[]>([])
const loading = ref(true)
const exporting = ref(false)
const selectedMonth = ref<Dayjs>(dayjs())

const money = (value: number) => `${Number(value || 0).toLocaleString('vi-VN')} VNĐ`
const canViewDashboardFinance = computed(() => canPermission('dashboard-finance'))
const canViewMonthlyFinance = computed(() =>
  canViewDashboardFinance.value && summary.value?.month?.canViewFinance)
const selectedMonthQuery = computed(() => ({
  year: selectedMonth.value.year(),
  month: selectedMonth.value.month() + 1
}))

const loadData = async () => {
  loading.value = true
  try {
    const params = selectedMonthQuery.value
    const summaryResponse = await api.get('/dashboard/summary', { params })

    summary.value = summaryResponse.data
    if (summary.value.month.canViewFinance) {
      const chartResponse = await api.get('/dashboard/revenue-chart', { params })
      chart.value = chartResponse.data
    } else {
      chart.value = []
    }
  } finally {
    loading.value = false
  }
}

const resetToCurrentMonth = () => {
  selectedMonth.value = dayjs()
  loadData()
}

const exportReport = async () => {
  exporting.value = true
  try {
    const response = await api.get('/dashboard/monthly-report/export', {
      params: selectedMonthQuery.value,
      responseType: 'blob'
    })
    const url = window.URL.createObjectURL(new Blob([response.data]))
    const link = document.createElement('a')
    link.href = url
    link.download = `dashboard-report-${selectedMonth.value.format('YYYY-MM')}.xlsx`
    document.body.appendChild(link)
    link.click()
    link.remove()
    window.URL.revokeObjectURL(url)
  } finally {
    exporting.value = false
  }
}

const openOrders = (period: any, status?: string) => {
  const query: Record<string, string> = {}
  if (status) {
    query.status = status
  }

  if (period.from === period.to) {
    query.deliveryDate = period.from
  } else {
    query.deliveryFrom = period.from
    query.deliveryTo = period.to
  }

  navigateTo({ path: '/orders', query })
}

onMounted(loadData)
</script>

<template>
  <div class="page-stack">
    <div class="page-title dashboard-title">
      <div>
        <h2>Tổng quan</h2>
        <p>Theo dõi nhanh tình hình đơn hàng theo lịch giao và dòng tiền.</p>
      </div>
      <div class="dashboard-toolbar">
        <a-date-picker
          v-if="canViewDashboardFinance"
          v-model:value="selectedMonth"
          picker="month"
          format="MM/YYYY"
          :allow-clear="false"
          @change="loadData"
        />
        <a-button v-if="canViewDashboardFinance" @click="resetToCurrentMonth">Tháng này</a-button>
        <a-button v-if="canViewMonthlyFinance" @click="exportReport" :loading="exporting">Xuất báo cáo</a-button>
        <a-button @click="loadData" :loading="loading">Tải lại</a-button>
      </div>
    </div>

    <a-spin :spinning="loading">
      <div v-if="summary" class="dashboard-periods">
        <a-card v-for="period in summary.periods" :key="period.key" class="period-card" :title="period.title">
          <div class="period-grid">
            <button class="metric-tile" type="button" @click="openOrders(period)">
              <span>Tổng đơn</span>
              <strong>{{ period.totalOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(period, 'PENDING_APPROVAL')">
              <span>Chờ duyệt</span>
              <strong>{{ period.pendingApprovalOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(period, 'CREATED')">
              <span>Đã tạo</span>
              <strong>{{ period.createdOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(period, 'PROCESSING')">
              <span>Đang xử lý</span>
              <strong>{{ period.processingOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(period, 'DELIVERED')">
              <span>Đã giao</span>
              <strong>{{ period.deliveredOrders }}</strong>
            </button>
            <button class="metric-tile success" type="button" @click="openOrders(period, 'COMPLETED')">
              <span>Hoàn thành</span>
              <strong>{{ period.completedOrders }}</strong>
            </button>
          </div>
        </a-card>
      </div>

      <div v-if="summary" class="two-col">
        <a-card title="Lịch giao việc">
          <div class="period-grid">
            <button class="metric-tile" type="button" @click="openOrders(summary.operations.deliveryToday)">
              <span>{{ summary.operations.deliveryToday.title }}</span>
              <strong>{{ summary.operations.deliveryToday.count }}</strong>
            </button>
            <button class="metric-tile warning" type="button" @click="openOrders(summary.operations.dueSoon)">
              <span>{{ summary.operations.dueSoon.title }}</span>
              <strong>{{ summary.operations.dueSoon.count }}</strong>
            </button>
          </div>
        </a-card>
      </div>

      <div v-if="summary" class="two-col">
        <a-card :title="`Đơn hàng ${summary.month.title.toLowerCase()}`">
          <div class="period-grid">
            <button class="metric-tile" type="button" @click="openOrders(summary.month)">
              <span>Tổng đơn</span>
              <strong>{{ summary.month.totalOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(summary.month, 'PENDING_APPROVAL')">
              <span>Chờ duyệt</span>
              <strong>{{ summary.month.pendingApprovalOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(summary.month, 'CREATED')">
              <span>Đã tạo</span>
              <strong>{{ summary.month.createdOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(summary.month, 'PROCESSING')">
              <span>Đang xử lý</span>
              <strong>{{ summary.month.processingOrders }}</strong>
            </button>
            <button class="metric-tile" type="button" @click="openOrders(summary.month, 'DELIVERED')">
              <span>Đã giao</span>
              <strong>{{ summary.month.deliveredOrders }}</strong>
            </button>
            <button class="metric-tile success" type="button" @click="openOrders(summary.month, 'COMPLETED')">
              <span>Hoàn thành</span>
              <strong>{{ summary.month.completedOrders }}</strong>
            </button>
          </div>
        </a-card>

        <a-card v-if="canViewMonthlyFinance" :title="`Tài chính ${summary.month.title.toLowerCase()}`">
          <div class="info-list">
            <p><span>Tổng doanh thu hoàn thành theo ngày giao</span><strong>{{ money(summary.month.totalRevenue) }}</strong></p>
            <p><span>Tổng thu</span><strong>{{ money(summary.month.totalIncome) }}</strong></p>
            <p><span>Tổng chi</span><strong>{{ money(summary.month.totalExpense) }}</strong></p>
            <p><span>Lợi nhuận tạm tính</span><strong>{{ money(summary.month.estimatedProfit) }}</strong></p>
          </div>
        </a-card>

        <a-card v-if="canViewMonthlyFinance" :title="`Doanh thu hoàn thành theo ngày giao - ${summary.month.title}`">
          <div class="table-wrap">
            <a-table :data-source="chart" :pagination="false" size="small" row-key="date">
              <a-table-column title="Ngày" key="date">
                <template #default="{ record }">
                  {{ new Date(record.date).toLocaleDateString('vi-VN') }}
                </template>
              </a-table-column>
              <a-table-column title="Doanh thu" key="revenue">
                <template #default="{ record }">
                  {{ money(record.revenue) }}
                </template>
              </a-table-column>
            </a-table>
          </div>
        </a-card>
      </div>
    </a-spin>
  </div>
</template>
