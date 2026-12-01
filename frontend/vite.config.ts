import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// La API no publica CORS: en desarrollo el proxy de Vite hace que el navegador
// hable siempre con el mismo origen. El prefijo /api evita que rutas del cliente
// como /catalogo o /prestamos se confundan con los prefijos de la API; el rewrite
// las deja como las espera el servidor. En producción el build vive en wwwroot y
// la API lo sirve en el mismo 8080.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:8080',
        changeOrigin: true,
        rewrite: (ruta) => ruta.replace(/^\/api/, ''),
      },
    },
  },
})
