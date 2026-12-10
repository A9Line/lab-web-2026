import { createRouter, createWebHistory } from 'vue-router'
import WasteRequestList from './pages/WasteRequestList.vue'
import WasteRequestNew from './pages/WasteRequestNew.vue'
import WasteRequestDetails from './pages/WasteRequestDetails.vue'
import Login from './pages/Login.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: WasteRequestList },
    { path: '/new', component: WasteRequestNew },
    { path: '/requests/:id(\\d+)', name: 'request-details', component: WasteRequestDetails },
    { path: '/login', component: Login },
  ],
})
