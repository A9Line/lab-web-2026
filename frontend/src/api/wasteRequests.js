import { mockGetWasteRequests, mockCreateWasteRequest } from './mockWasteRequests.js'
import { apiError, getJson, postJson } from './http.js'

const USE_MOCK = import.meta.env.VITE_USE_MOCK === 'true'
const path = '/api/waste-requests'

async function readMock(result) {
  const response = await result
  if (!response.ok) throw apiError(response.status, response.data)
  return response.data
}

export function getWasteRequests() {
  return USE_MOCK ? readMock(mockGetWasteRequests()) : getJson(path)
}

export function createWasteRequest(body) {
  return USE_MOCK ? readMock(mockCreateWasteRequest(body)) : postJson(path, body)
}
