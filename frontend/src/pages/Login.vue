<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { getCurrentUser, login, logout } from '../api/auth.js'

const router = useRouter()
const username = ref('')
const password = ref('')
const user = ref(null)
const busy = ref(true)
const error = ref('')

onMounted(async () => {
  try {
    user.value = await getCurrentUser()
  } catch (e) {
    error.value = e.message
  } finally {
    busy.value = false
  }
})

async function onLogin() {
  if (busy.value) return
  busy.value = true
  error.value = ''
  try {
    user.value = await login({ login: username.value.trim(), password: password.value })
    password.value = ''
    await router.push('/')
  } catch (e) {
    error.value = e.message
  } finally {
    busy.value = false
  }
}

async function onLogout() {
  if (busy.value) return
  busy.value = true
  error.value = ''
  try {
    await logout()
    user.value = null
  } catch (e) {
    error.value = e.message
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <section>
    <h2>Вход</h2>
    <p v-if="error" class="error" role="alert">{{ error }}</p>
    <template v-if="user">
      <p>Вы вошли как {{ user.login }}.</p>
      <button type="button" :disabled="busy" @click="onLogout">Выйти</button>
    </template>
    <form v-else @submit.prevent="onLogin">
      <p>
        <label for="login">Логин</label>
        <input id="login" v-model="username" type="text" autocomplete="username" required maxlength="100" />
      </p>
      <p>
        <label for="password">Пароль</label>
        <input id="password" v-model="password" type="password" autocomplete="current-password" required maxlength="256" />
      </p>
      <button type="submit" :disabled="busy">Войти</button>
    </form>
  </section>
</template>
