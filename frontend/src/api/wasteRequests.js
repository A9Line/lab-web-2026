import { mockGetWasteRequests, mockCreateWasteRequest } from './mockWasteRequests.js'
import { apiError, getJson, patchJson, postJson } from './http.js'

export const useMock = import.meta.env.VITE_USE_MOCK === 'true'
const path = '/api/waste-requests'

async function readMock(result) {
  const response = await result
  if (!response.ok) throw apiError(response.status, response.data)
  return response.data
}

export function getWasteRequests() {
  return useMock ? readMock(mockGetWasteRequests()) : getJson(path)
}

export function createWasteRequest(body) {
  return useMock ? readMock(mockCreateWasteRequest(body)) : postJson(path, body)
}

export function getWasteRequest(id) {
  return getJson(`${path}/${id}`)
}

export function getAssignees() {
  return getJson(`${path}/assignees`)
}

export function assignWasteRequest(id, assigneeUserId) {
  return patchJson(`${path}/${id}/assignee`, { assigneeUserId })
}

export function changeWasteRequestStatus(id, status) {
  return patchJson(`${path}/${id}/status`, { status })
}
