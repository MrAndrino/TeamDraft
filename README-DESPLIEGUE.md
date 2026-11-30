# TeamDraft — repositorio limpio para despliegue

Esta carpeta contiene una copia del código de TeamDraft (ZIP proporcionado por el usuario + parche de producción v1) sin el historial Git original ni los secretos de configuración del desarrollo.

**No sobrescribe tu proyecto actual.** Crea un repositorio privado nuevo de GitHub usando esta carpeta como contenido inicial. Revisa los archivos antes de publicarlos. El paquete aún no ha sido compilado en este entorno: la versión del parche sí compiló y arrancó en el ordenador del usuario.

## No incluidos
- Directorio `.git` e historial antiguo.
- `appsettings.Development.json`, `.env.development`, claves, perfiles, imágenes subidas y contenido académico.
- Dependencias y compilaciones (`node_modules`, `bin`, `obj`, `dist`).

## Servicios previstos
- Render: desplegar como Web Service con Dockerfile ubicado en la raíz; plan Free.
- Aiven: MySQL Free (`defaultdb`) con SSL.
- Cloudinary: fotos WebP persistentes.
- Cloudflare Pages: proyecto de GitHub, directorio `frontend`, comando `npm ci && npm run build`, salida `dist`.

## Variables de Render
- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection=Server=HOST;Port=PUERTO;Database=defaultdb;User ID=USUARIO;Password=PASSWORD;SslMode=Required;` (secretos solo en panel Render)
- `Database__MySqlVersion=<versión MySQL de Aiven>`
- `Jwt__Key=<cadena criptográficamente aleatoria de 32 bytes o más>`
- `Jwt__Issuer=TeamDraft`
- `Jwt__Audience=TeamDraft`
- `Jwt__ExpiresInMinutes=240`
- `BootstrapAdmin__Password=<contraseña inicial fuerte>` (retirar una vez creado el administrador)
- `Frontend__AllowedOrigins=https://<frontend>.pages.dev`
- `Cloudinary__CloudName=...`
- `Cloudinary__ApiKey=...`
- `Cloudinary__ApiSecret=...`

**Nunca envíes cadenas de conexión ni contraseñas al chat o a GitHub.**

## Variables de Cloudflare Pages
- `VITE_API_BASE_URL=https://<backend>.onrender.com`.

## Verificación
Después del despliegue, revisar `/health`, arranque y migraciones MySQL, login, registro con foto, Cloudinary, CORS y picks. Simular concurrencia antes de usar el evento real.

Advertencia: Render Free tiene suspensión por inactividad y no garantiza disponibilidad de producción.
