import { createApp } from 'vue'
import App from './App.vue'
import { i18n } from './i18n'
import { buildRouter } from './router'
import './theme'
import './appearance'
import './style.css'

createApp(App).use(i18n).use(buildRouter()).mount('#app')
