# Backend Altius

API ASP.NET Core 10 con capas `Domain`, `Application`, `Infrastructure` y `Controllers`. Dapper y MySqlConnector conectan con MySQL.

## Configuración local

No se guardan secretos en `appsettings.json`. Define estos valores en el entorno de ejecución:

- `ConnectionStrings__Altius`: cadena de conexión MySQL.
- `AdminApiKey`: clave para operaciones administrativas y gestión interna de cotizaciones. La recepción pública no la utiliza.
- `Cors__AllowedOrigins__0`: origen permitido del frontend, por ejemplo `http://localhost:5173`. Opcionalmente `Cors__AllowedOrigins__1` para `http://127.0.0.1:5173`.

La sección `Cors:AllowedOrigins` debe estar en la raíz de la configuración; si se usa `appsettings.Development.json`, no debe anidarse dentro de `Logging`. En Development no se aplica `UseHttpsRedirection` para no romper el preflight del frontend en HTTP.

En PowerShell, define las variables en la terminal que ejecutará la API; no las agregues a archivos versionados.

## Esquema

El script inicial está en `Altius.Api/Infrastructure/Database/schema.sql`. Ya se aplicó a la BD `Altius` (7 tablas y 6 relaciones FK, sin datos iniciales). La API no ejecuta DDL al arrancar; cualquier cambio posterior al esquema debe aplicarse de forma controlada.

La BD de desarrollo contiene datos identificados con `TEST`, lote `20261105-86b16d`: 6 categorías, 6 productos, 6 cotizaciones y 12 líneas. Las cotizaciones cubren estados borrador, enviada, aceptada, rechazada y expirada. No usar estos registros como datos reales.

## Ejecución y pruebas

Desde la raíz del repositorio:

```powershell
dotnet run --project Backend/Altius.Api
dotnet test ElevadoresAltius.slnx
```

Las pruebas unitarias no escriben en MySQL. Las pruebas de integración de CORS usan `WebApplicationFactory` y no requieren base de datos.

## API inicial

- `GET /api/catalog/categories`
- `POST`, `PUT` y `PATCH .../active` para administrar categorías; requieren `X-Admin-Api-Key`.
- `GET /api/catalog/products` con filtro opcional `categoryId`.
- `POST`, `PUT` y `PATCH .../active` para administrar productos; requieren `X-Admin-Api-Key`.
- `POST /api/quotes/requests` recibe solicitudes públicas y guarda borradores con productos activos y precios calculados desde el catálogo. No requiere `X-Admin-Api-Key`; limita 5 envíos por minuto y dirección IP.
- Las demás rutas `/api/quotes` permiten crear, consultar, versionar y cambiar estado; requieren `X-Admin-Api-Key`.

La clave compartida es una protección temporal de la API inicial. Antes de exponer la administración a Internet debe sustituirse por autenticación y autorización con usuarios/roles; el límite público por IP debe ajustarse a la infraestructura de producción y a su configuración de proxies confiables.