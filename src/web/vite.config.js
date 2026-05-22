import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import process from 'node:process'

const apiGatewayUrl = process.env.VITE_API_GATEWAY_URL || 'http://localhost:5042'
const mapServiceUrl = process.env.VITE_MAP_API_PROXY_URL || process.env.VITE_MAP_API_BASE_URL || 'http://localhost:5105'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  cacheDir: "node_modules/.vite-user",
  optimizeDeps: {
    include: ["leaflet"],
  },
  server: {
    proxy: {
      '/api/map': {
        target: mapServiceUrl,
        changeOrigin: true,
      },
      '/api': {
        target: apiGatewayUrl,
        changeOrigin: true,
      },
    },
  },
})
