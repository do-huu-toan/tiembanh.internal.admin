export interface OrderDeliveryTypeOption {
  value: string
  label: string
  color: string
}

export const orderDeliveryTypeOptions: OrderDeliveryTypeOption[] = [
  { value: 'PROVINCE_SHIPPING', label: 'Ship tỉnh', color: 'volcano' },
  { value: 'INNER_CITY_SHIPPING', label: 'Ship nội thành', color: 'green' },
  { value: 'STORE_PICKUP', label: 'Tại cửa hàng', color: 'purple' }
]

export const ORDER_DELIVERY_TYPE_UNSET_LABEL = 'Chưa gắn nhãn'

export const orderDeliveryTypeLabel = (value?: string | null): string =>
  orderDeliveryTypeOptions.find((option) => option.value === value)?.label ?? ORDER_DELIVERY_TYPE_UNSET_LABEL

export const orderDeliveryTypeColor = (value?: string | null): string =>
  orderDeliveryTypeOptions.find((option) => option.value === value)?.color ?? 'default'
