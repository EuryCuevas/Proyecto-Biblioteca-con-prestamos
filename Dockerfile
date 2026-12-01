# Frontend --------------------------------------------------------------------------
# El build del cliente viaja dentro de la misma imagen y se sirve desde wwwroot en
# el 8080. Así la entrega no abre un segundo puerto ni necesita CORS.
FROM node:24-alpine AS frontend
WORKDIR /frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# Compilación -----------------------------------------------------------------------
# La imagen de SDK compila y publica; la de runtime sólo ejecuta. Así la imagen
# final no arrastra SDKs ni código fuente, y es más pequeña y con menos superficie.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /src

# Primero sólo los proyectos y la restauración: mientras no cambie ningún .csproj,
# Docker reutiliza la capa y la restauración no se repite en cada build.
COPY src/Biblioteca.Nucleo/Biblioteca.Nucleo.csproj src/Biblioteca.Nucleo/
COPY src/Biblioteca.Identidad/Biblioteca.Identidad.csproj src/Biblioteca.Identidad/
COPY src/Biblioteca.Correo/Biblioteca.Correo.csproj src/Biblioteca.Correo/
COPY src/Biblioteca.Biblioteca/Biblioteca.Biblioteca.csproj src/Biblioteca.Biblioteca/
COPY src/Biblioteca.Permisos/Biblioteca.Permisos.csproj src/Biblioteca.Permisos/
COPY src/Biblioteca.Documentos/Biblioteca.Documentos.csproj src/Biblioteca.Documentos/
COPY src/Biblioteca.Notificaciones/Biblioteca.Notificaciones.csproj src/Biblioteca.Notificaciones/
COPY src/Biblioteca.Reportes/Biblioteca.Reportes.csproj src/Biblioteca.Reportes/
COPY src/Biblioteca.Auditoria/Biblioteca.Auditoria.csproj src/Biblioteca.Auditoria/
COPY src/Biblioteca.Api/Biblioteca.Api.csproj src/Biblioteca.Api/
COPY tools/Biblioteca.Correo.Enviador/Biblioteca.Correo.Enviador.csproj tools/Biblioteca.Correo.Enviador/
RUN dotnet restore src/Biblioteca.Api/Biblioteca.Api.csproj
RUN dotnet restore tools/Biblioteca.Correo.Enviador/Biblioteca.Correo.Enviador.csproj

# Después el resto del código y la publicación. Las pruebas no se compilan: la
# restauración y la publicación van por el proyecto de la API, no por la solución
# completa, y así tests/ puede quedarse fuera del contexto (.dockerignore).
COPY src/ src/
COPY tools/ tools/
RUN dotnet publish src/Biblioteca.Api/Biblioteca.Api.csproj -c Release -o /app --no-restore
# El enviador viaja en la MISMA imagen, pero como ejecutable aparte (RF-NOT-09):
# la composición lo lanza con otro entrypoint y sin publicar puertos.
RUN dotnet publish tools/Biblioteca.Correo.Enviador/Biblioteca.Correo.Enviador.csproj -c Release -o /app/enviador --no-restore

# Ejecución -------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS ejecucion
WORKDIR /app

# curl sólo para el healthcheck de la composición (GET /salud).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# La carpeta de documentos vive en /var/biblioteca/documentos: en la composición es
# el volumen con nombre «documentos» (RF-DOC-05). Crearla aquí, con dueño el usuario
# sin privilegios, hace que el volumen recién montado herede el propietario correcto.
RUN mkdir -p /var/biblioteca/documentos && chown -R app:app /var/biblioteca

COPY --from=compilacion /app .
COPY --from=compilacion /app/enviador ./enviador
COPY --from=frontend /frontend/dist ./wwwroot

# El proceso corre sin privilegios de root y escucha en 8080: el único puerto que
# la composición publica.
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Biblioteca.Api.dll"]
