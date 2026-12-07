import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// En desarrollo, Vite reenvía /api y /v1 al backend: el navegador solo habla
// con un origen y no hace falta CORS.
const apiTarget = process.env.API_URL ?? 'http://localhost:5180'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': apiTarget,
      '/v1': apiTarget,
      // Documentación de la API (Scalar) servida por el backend
      '/scalar': apiTarget,
      '/openapi': apiTarget,
    },
  },
})
