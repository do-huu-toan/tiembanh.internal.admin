<script setup lang="ts">
definePageMeta({ middleware: ['auth', 'greeting-cards'] })
const route = useRoute()
const cardId = computed(() => Number(route.params.id))
</script>
<template><GreetingCardEditor :card-id="cardId" /></template>

