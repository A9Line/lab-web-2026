<script setup>
import { onMounted } from 'vue'
import { currentUser, getCurrentUser } from '../api/auth.js'
import { useMock } from '../api/wasteRequests.js'

onMounted(() => {
  if (!useMock) getCurrentUser().catch(() => {})
})
</script>

<template>
  <header>
    <h1>Вывоз отходов лаборатории</h1>
    <nav aria-label="Основное меню">
      <router-link to="/">Список</router-link>
      <router-link v-if="useMock || currentUser?.role === 'LabHead'" to="/new">Создать</router-link>
      <router-link to="/login">Вход</router-link>
    </nav>
  </header>
</template>
