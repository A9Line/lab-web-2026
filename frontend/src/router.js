import { createRouter, createWebHistory } from 'vue-router'
import { getCurrentUser } from './api/auth.js'
import { useMock } from './api/wasteRequests.js'
import WasteRequestList from './pages/WasteRequestList.vue'
import WasteRequestNew from './pages/WasteRequestNew.vue'
import WasteRequestDetails from './pages/WasteRequestDetails.vue'
import Login from './pages/Login.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: WasteRequestList },
    {
      path: '/new',
      component: WasteRequestNew,
      async beforeEnter() {
        if (useMock) return true
        try {
          const user = await getCurrentUser()
          if (!user) return '/login'
          return user.role === 'LabHead' ? true : '/'
        } catch {
          return '/'
        }
      },
    },
    { path: '/requests/:id(\\d+)', name: 'request-details', component: WasteRequestDetails },
    { path: '/login', component: Login },
  ],
})
