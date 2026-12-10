<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { getCurrentUser } from '../api/auth.js'
import {
  assignWasteRequest, changeWasteRequestStatus, getAssignees, getWasteRequest,
} from '../api/wasteRequests.js'

const route = useRoute()
const request = ref(null)
const user = ref(null)
const engineers = ref([])
const assigneeId = ref(null)
const loading = ref(true)
const saving = ref(false)
const error = ref('')
const errorStatus = ref(null)

const canAssign = computed(() => request.value?.status === 'New'
  && ['LabHead', 'EcoResponsible'].includes(user.value?.role))

const nextStatus = computed(() => {
  if (user.value?.role === 'LabHead' && request.value?.status === 'New') return 'Cancelled'
  if (user.value?.role !== 'Engineer' || request.value?.assigneeUserId !== user.value.id) return null
  if (request.value?.status === 'New') return 'InProgress'
  if (request.value?.status === 'InProgress') return 'Closed'
  return null
})

const statusButton = {
  InProgress: 'Взять в работу',
  Closed: 'Закрыть заявку',
  Cancelled: 'Отменить заявку',
}

function showError(cause) {
  error.value = cause.message
  errorStatus.value = cause.status
}

watch(() => route.params.id, async (id, _, onCleanup) => {
  let active = true
  onCleanup(() => { active = false })
  loading.value = true
  request.value = null
  engineers.value = []
  error.value = ''
  errorStatus.value = null
  try {
    const [item, session] = await Promise.all([getWasteRequest(id), getCurrentUser()])
    if (!active) return
    request.value = item
    user.value = session
    assigneeId.value = item.assigneeUserId
    if (canAssign.value) {
      const options = await getAssignees()
      if (active) engineers.value = options
    }
  } catch (cause) {
    if (active) showError(cause)
  } finally {
    if (active) loading.value = false
  }
}, { immediate: true })

async function updateRequest(update) {
  if (saving.value) return
  const id = request.value.id
  saving.value = true
  error.value = ''
  errorStatus.value = null
  try {
    const result = await update(id)
    if (request.value?.id === id) request.value = result
  } catch (cause) {
    if (request.value?.id === id) showError(cause)
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section>
    <p><router-link to="/">К списку заявок</router-link></p>
    <p v-if="loading">Загрузка…</p>
    <p v-if="error" class="error" role="alert">
      {{ error }}
      <router-link v-if="errorStatus === 401" to="/login">Войти</router-link>
    </p>
    <template v-if="!loading && request">
      <h2>{{ request.number }}</h2>
      <p>{{ request.title }}</p>
      <p class="description">{{ request.description }}</p>
      <dl>
        <dt>ID заявки</dt><dd>{{ request.id }}</dd>
        <dt>Статус</dt><dd>{{ request.status }}</dd>
        <dt>ID исполнителя</dt><dd>{{ request.assigneeUserId ?? 'Пока нет' }}</dd>
      </dl>
      <form v-if="canAssign" @submit.prevent="updateRequest(id => assignWasteRequest(id, assigneeId))">
        <label for="request-assignee">Инженер</label>
        <select id="request-assignee" v-model="assigneeId" :disabled="saving" required>
          <option :value="null" disabled>Выберите инженера</option>
          <option v-for="engineer in engineers" :key="engineer.id" :value="engineer.id">
            {{ engineer.fullName }}
          </option>
        </select>
        <button type="submit" :disabled="saving || assigneeId === null">Назначить</button>
      </form>
      <button
        v-if="nextStatus"
        type="button"
        :disabled="saving"
        @click="updateRequest(id => changeWasteRequestStatus(id, nextStatus))"
      >
        {{ statusButton[nextStatus] }}
      </button>
    </template>
  </section>
</template>

<style scoped>
.description { overflow-wrap: anywhere; }
dl { display: grid; grid-template-columns: max-content auto; gap: 0.4rem 1rem; }
dd { margin: 0; }
form { margin-bottom: 1rem; }
select { margin: 0.35rem 0.5rem 0.35rem 0; }
</style>
