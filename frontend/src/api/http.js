const baseUrl = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '')

export class ApiError extends Error {
  constructor(message, status = null, errors = {}) {
    super(message)
    this.status = status
    this.errors = errors
  }
}

export function apiError(status, data = {}) {
  if (status === 400 && data?.errors) return new ApiError('Проверьте поля формы.', 400, data.errors)
  if (status === 400) return new ApiError('Запрос отклонён. Обновите страницу и попробуйте снова.', 400)
  if (status === 401) return new ApiError(data?.title || 'Сначала войдите.', 401)
  if (status === 403) return new ApiError('У этой учётной записи нет прав на действие.', 403)
  if (status === 404) return new ApiError(data?.detail || 'Заявка не найдена.', 404)
  if (status === 409) return new ApiError(data?.detail || 'Заявка уже изменилась.', 409)
  if (status === 429) return new ApiError('Слишком много попыток. Подождите минуту.', 429)
  if (status >= 500) return new ApiError('Сервер не смог обработать запрос. Попробуйте позже.', status)
  return new ApiError(`Запрос отклонён (HTTP ${status}).`, status)
}

async function fetchApi(path, options) {
  let response
  try {
    response = await fetch(`${baseUrl}${path}`, { credentials: 'include', ...options })
  } catch {
    throw new ApiError('Нет связи с сервером. Проверьте адрес и запуск API.')
  }
  if (response.status === 204) return null

  const data = await response.json().catch(() => undefined)
  if (!response.ok) throw apiError(response.status, data)
  if (data === undefined) throw new ApiError('Сервер вернул некорректный ответ.', response.status)
  return data
}

export function getJson(path) {
  return fetchApi(path)
}

async function writeJson(method, path, body) {
  const { token } = await getJson('/api/auth/csrf')
  const headers = { 'X-CSRF-Token': token }
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  return fetchApi(path, { method, headers, body: JSON.stringify(body) })
}

export function postJson(path, body) {
  return writeJson('POST', path, body)
}

export function patchJson(path, body) {
  return writeJson('PATCH', path, body)
}
