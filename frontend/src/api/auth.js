import { getJson, postJson } from './http.js'

export function login(credentials) {
  return postJson('/api/auth/login', credentials)
}

export function logout() {
  return postJson('/api/auth/logout')
}

export async function getCurrentUser() {
  try {
    return await getJson('/api/auth/me')
  } catch (error) {
    if (error.status === 401) return null
    throw error
  }
}
