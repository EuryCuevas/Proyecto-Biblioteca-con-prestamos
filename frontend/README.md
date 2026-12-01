# Frontend de la Biblioteca

Cliente web de la API de la biblioteca. Está construido con **React 19**, **Vite**,
**TypeScript**, **TanStack Query**, **React Router**, **React Hook Form + Zod** y
**Tailwind CSS 4**. Consume los endpoints reales con `Authorization: Bearer <token>`, respeta
los roles y lee/escribe JSON en `camelCase`.

## Desarrollo

La API debe estar escuchando en `http://localhost:8080` (ver el README de la raíz). Después:

```powershell
npm ci
npm run dev
```

Vite abre `http://localhost:5173` y su proxy reenvía `/api/*` al 8080, quitando el prefijo.
El prefijo evita que rutas del cliente como `/catalogo` o `/mis-prestamos` choquen con los
prefijos de la API al refrescar. La API no publica CORS, así que este proxy es la vía de
desarrollo. El puerto 5173 no se publica en la composición de Docker.

## Build de entrega

```powershell
npm run build
npm run lint
```

`npm run build` ejecuta `tsc -b` y genera `dist/`. En la imagen de Docker, `dist/` se copia a
`wwwroot` y la API lo sirve en `http://localhost:8080`, incluidas las rutas del cliente
(`/catalogo`, `/mis-prestamos`, `/bandeja`, etc.). Las rutas evitan los nombres que la API
ocupa en la raíz para que un refresco no caiga en un endpoint protegido.

## Estructura

```
src/
  api/            cliente fetch, tipos, servicios y claves de React Query
  componentes/    layout principal, marco público y protección de rutas
  paginas/        pantallas de la aplicación
  sesion/         contexto de sesión con token en localStorage
  ui/             botones, campos, modales, avisos, insignias y estados
  utils/          formato de fechas, moneda, archivos y operaciones
```

## Sesión y permisos

El token se guarda en `localStorage` bajo `biblioteca.token`. Un `401` lo borra y emite el
evento `biblioteca:sesion-expirada`, que limpia la caché de React Query y devuelve al acceso.
La navegación muestra sólo las secciones permitidas por rol, pero la autorización real la
aplica la API con `[RequiereOperacion]`; el cliente nunca decide una regla de negocio.

## Variables

`VITE_API_BASE_URL` es opcional. Sin definirla, en desarrollo se usa `/api` (el proxy de
Vite) y en el build de producción se usa el mismo origen, que es lo correcto al servir el
cliente desde la API. No debe contener secretos; apuntar a otro origen exigiría CORS, que la
API no publica.
