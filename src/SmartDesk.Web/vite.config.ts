import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // the website calls /api and /hubs on its own address; pass them to the local API
    proxy: {
      '/api': 'http://localhost:5089',
      '/hubs': { target: 'http://localhost:5089', ws: true },
    },
  },
})
