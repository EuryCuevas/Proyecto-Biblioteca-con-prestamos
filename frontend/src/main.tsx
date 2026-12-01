import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import App from './App'
import { ErrorApi } from './api/cliente'
import './index.css'
import { ProveedorDeSesion } from './sesion/SesionContext'
import { ProveedorDeAvisos } from './ui/Avisos'

const clienteDeConsultas = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 15_000,
      refetchOnWindowFocus: false,
      retry: (intentos, error) => {
        if (error instanceof ErrorApi && error.estado >= 400 && error.estado < 500) {
          return false
        }
        return intentos < 1
      },
    },
    mutations: {
      retry: false,
    },
  },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={clienteDeConsultas}>
      <BrowserRouter>
        <ProveedorDeSesion>
          <ProveedorDeAvisos>
            <App />
          </ProveedorDeAvisos>
        </ProveedorDeSesion>
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
)
