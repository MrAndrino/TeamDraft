# TeamDraft

**Español** · [English](README.md)

**Aplicación web full stack para formar equipos mediante un draft durante hackatones empresariales.**

TeamDraft nació como mi proyecto final del ciclo de Desarrollo de Aplicaciones Web (DAW), durante las prácticas en Diverxia Consulting. Responde a una necesidad real: organizar a los participantes en equipos, permitir a los líderes seleccionar integrantes y facilitar a los organizadores el control del evento.

La aplicación se desplegó y utilizó en un evento empresarial real con aproximadamente 50 usuarios simultáneos. Esta edición de portfolio puede ejecutarse en local sin contratar alojamiento ni depender de servicios externos.

## Capturas de pantalla

Interfaz en español. Las capturas muestran usuarios ficticios de la edición local; las imágenes del carrusel conservan el contexto original del proyecto.

| Selección de participantes | Display de última elección |
| --- | --- |
| [![Selección de participantes](docs/screenshots/draft.png)](docs/screenshots/draft.png) | [![Display de última elección](docs/screenshots/display.png)](docs/screenshots/display.png) |

| Gestión de usuarios | Detalle de equipo |
| --- | --- |
| [![Gestión de usuarios](docs/screenshots/users.png)](docs/screenshots/users.png) | [![Detalle de equipo](docs/screenshots/teams.png)](docs/screenshots/teams.png) |

| Administración del evento | Perfil de usuario |
| --- | --- |
| [![Administración del evento](docs/screenshots/system.png)](docs/screenshots/system.png) | [![Perfil de usuario](docs/screenshots/profile.png)](docs/screenshots/profile.png) |

| Inicio de sesión | Registro |
| --- | --- |
| [![Inicio de sesión](docs/screenshots/login.png)](docs/screenshots/login.png) | [![Registro](docs/screenshots/register.png)](docs/screenshots/register.png) |

## Funcionalidades

- Registro como participante o líder, con fotografía de perfil y valoración de habilidades.
- Creación automática de equipos al registrar un líder.
- Autenticación JWT y autorización basada en roles.
- Búsqueda, filtrado, ordenación y paginación de participantes.
- Selección de integrantes (draft), con mecanismos para evitar asignaciones duplicadas.
- Apertura y pausa del draft, historial de elecciones y posibilidad de deshacerlas.
- Ventana independiente de display que muestra la última elección y su fotografía, se actualiza cada cinco segundos y permanece abierta al navegar entre pestañas.
- Administración de usuarios y equipos, creación de coordinadores y reinicio del evento.
- Interfaz responsive, mobile-first, actualmente en español.

## Roles

| Rol | Responsabilidades |
| --- | --- |
| Administrador | Gestionar coordinadores, usuarios, equipos, draft y reinicio del evento. |
| Coordinador | Gestionar usuarios y equipos, controlar el draft, display e historial. |
| Líder | Seleccionar participantes disponibles cuando el draft está abierto y consultar equipos. |
| Participante | Consultar su equipo asignado y los demás equipos. |

## Tecnologías

| Capa | Tecnologías |
| --- | --- |
| Frontend | React 19, TypeScript, Vite 8, React Router, CSS |
| Backend | C#, ASP.NET Core Web API (.NET 8), Swagger / OpenAPI |
| Persistencia | MySQL 8, Entity Framework Core 8, Pomelo |
| Autenticación | Tokens JWT, hash de contraseñas de ASP.NET Core |
| Fotografías | Almacenamiento local en desarrollo; Cloudinary en producción |
| Despliegue | Docker, Render, Cloudflare Pages, Aiven MySQL |

## Arquitectura

```mermaid
flowchart LR
    A[React + TypeScript] -->|HTTP / JSON + JWT| B[ASP.NET Core Web API]
    B --> C[Entity Framework Core]
    C --> D[(MySQL)]
    B --> E[Servicio de fotografías]
    E --> F[Almacenamiento local / Cloudinary]
```

La API REST separa controladores, DTOs, entidades y servicios. Las migraciones de EF Core gestionan el esquema de la base de datos. Las elecciones utilizan transacciones explícitas y restricciones de base de datos para proteger la integridad de las asignaciones. El display utiliza consultas HTTP periódicas, no WebSockets.

```text
backend/TeamDraft.Api/   API ASP.NET Core, migraciones y servicios
frontend/              Aplicación React, componentes y clientes de API
Dockerfile             Configuración del contenedor del backend
```

## Instalación y ejecución local

### Requisitos

- SDK de .NET 8
- MySQL Server 8 en ejecución
- Node.js 24 y npm (probado con Node 24.14.0)
- CLI de Entity Framework 8 (`dotnet-ef`)
- Git (opcional si se descarga el código como ZIP)

Los comandos siguientes utilizan PowerShell en Windows. Parte de la raíz del repositorio después de clonarlo o descomprimirlo. No necesitas ninguna cuenta de servicios cloud.

### 1. Crear la base de datos

Conéctate a MySQL local mediante tu cliente habitual y ejecuta:

```sql
CREATE DATABASE IF NOT EXISTS teamdraft_portfolio
CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

Utiliza una cuenta local de MySQL con permisos para crear y modificar tablas en esta base de datos.

### 2. Configurar y arrancar el backend

```powershell
cd backend/TeamDraft.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=teamdraft_portfolio;User=TU_USUARIO_MYSQL;Password=TU_CONTRASENA_MYSQL;"
$bytes = New-Object byte[] 64
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
$rng.Dispose()
```

Sustituye los valores de ejemplo de MySQL por tus credenciales locales. Elige una contraseña propia de administrador de al menos 12 caracteres y ejecuta:

```powershell
dotnet user-secrets set "Jwt:Key" "$jwtKey"
dotnet user-secrets set "BootstrapAdmin:Password" "TU_CONTRASENA_SEGURA_ADMIN"
dotnet restore
# Si dotnet-ef no está instalado:
# dotnet tool install --global dotnet-ef --version 8.0.8
dotnet ef database update
dotnet run --urls http://localhost:5000
```

El backend crea el usuario inicial `admin` en el primer arranque. La configuración inicial no sobrescribe la contraseña de un administrador existente.

- Estado de la API: http://localhost:5000/health
- Swagger: http://localhost:5000/swagger

### 3. Arrancar el frontend

Abre una segunda terminal en la raíz del repositorio:

```powershell
cd frontend
npm ci
Set-Content -Path .env.local -Value "VITE_API_BASE_URL=http://localhost:5000"
npm run dev -- --port 5173 --strictPort
```

Accede a http://localhost:5173 e inicia sesión como `admin` con la contraseña elegida en el paso 2. Mantén ambas terminales abiertas.

### 4. Probar el draft

Crea un coordinador desde el panel de administrador. Registra al menos un líder (indicando un nombre de equipo) y varios participantes. Abre el draft desde el panel de organización, abre el display de elecciones e inicia sesión como líder en otra sesión del navegador para elegir participantes.

## Verificación y despliegue

La edición de portfolio se probó manualmente en local el 30 de noviembre de 2026: registro, roles, creación de equipos, fotografías, elecciones, deshacer elecciones, pausa y reapertura del draft y navegación con el display activo. El frontend y el backend compilaron correctamente y las auditorías de npm y NuGet no detectaron vulnerabilidades conocidas en ese momento. Estas comprobaciones no constituyen una auditoría de seguridad exhaustiva ni garantizan la capacidad en producción.

El despliegue original utilizó Render, Cloudflare Pages, Aiven y Cloudinary. No es necesaria una demo alojada permanentemente para ejecutar esta edición. Mantén los secretos fuera del control de versiones y no incluyas fotografías personales subidas por usuarios en el repositorio.

## Autoría y contexto

Desarrollado como proyecto final de DAW en colaboración con Diverxia Consulting. Este repositorio presenta la edición de portfolio de la aplicación, conservando su contexto empresarial original.
