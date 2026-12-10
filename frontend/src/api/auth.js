import { shallowRef } from 'vue'
import { getJson, postJson } from './http.js'

export const currentUser = shallowRef(null)

export async function login(credentials) {
  const user = await postJson('/api/auth/login', credentials)
  currentUser.value = user
  return user
}

export async function logout() {
  await postJson('/api/auth/logout')
  currentUser.value = null
}

export async function getCurrentUser() {
  const before = currentUser.value
  let user
  try {
    user = await getJson('/api/auth/me')
  } catch (error) {
    if (error.status !== 401) throw error
    user = null
  }
  if (currentUser.value === before) currentUser.value = user
  return currentUser.value
}
