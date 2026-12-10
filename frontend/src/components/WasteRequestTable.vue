<script setup>
import { useMock } from '../api/wasteRequests.js'

defineProps({ items: { type: Array, required: true } })
</script>

<template>
  <table>
    <thead>
      <tr>
        <th>ID</th><th>Номер</th><th>Тема</th><th>Лаборатория</th><th>Тип отхода</th><th>Исполнитель (ID)</th><th>Статус</th><th>Описание</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="item in items" :key="item.id">
        <td>{{ item.id }}</td>
        <td>
          <router-link v-if="!useMock" :to="{ name: 'request-details', params: { id: item.id } }">{{ item.number }}</router-link>
          <span v-else>{{ item.number }}</span>
        </td>
        <td>{{ item.title }}</td>
        <td>{{ item.laboratoryId }}</td>
        <td>{{ item.wasteTypeId }}</td>
        <td>{{ item.assigneeUserId ?? 'Пока нет' }}</td>
        <td>{{ item.status }}</td>
        <td class="description">{{ item.description }}</td>
      </tr>
    </tbody>
  </table>
</template>

<style scoped>
.description { overflow-wrap: anywhere; }
</style>
