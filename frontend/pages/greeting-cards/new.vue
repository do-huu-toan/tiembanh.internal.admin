<script setup lang="ts">
definePageMeta({ middleware: ['auth', 'greeting-cards'] })
</script>
<template><GreetingCardEditor :card-id="null" /></template>

