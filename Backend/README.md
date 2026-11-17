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

El script inicial está en `Altius.Api/Infrastructure/Database/schema.sql`. Ya se aplicó a la BD `Altius` (12 tablas y 14 relaciones FK). La API no ejecuta DDL al arrancar; cualquier cambio posterior al esquema debe aplicarse de forma controlada.

La migración `Altius.Api/Infrastructure/Database/migrations/20261114_elevator_quote_config.sql`
(ya aplicada, idempotente) agregó `products.elevator_model_id` y ocho columnas
`elevator_*` en `quote_items` con sus FK `ON DELETE SET NULL`. Marca un producto como
configurable y guarda la referencia y el snapshot de la selección de personas/pisos.

La configuración de la tarifa Symbio (`elevator_models`, `elevator_capacities`, `elevator_stop_prices`, `elevator_standard_dimensions` y `elevator_minimum_dimensions`) se carga con `Altius.Api/Infrastructure/Database/seed/elevator_sym_seed.sql`. El seed es idempotente: 8 capacidades, 14 filas de paradas/metros por capacidad (112 en total), medidas de foso/huida por capacidad y `price_amount` vacío.

La BD de desarrollo contiene datos identificados con `TEST`, lote `20261105-86b16d`: 6 categorías, 6 productos, 6 cotizaciones y 12 líneas. Las cotizaciones cubren estados borrador, enviada, aceptada, rechazada y expirada. No usar estos registros como datos reales.

## Ejecución y pruebas

Desde la raíz del repositorio:

```powershell
dotnet run --project Backend/Altius.Api
dotnet test ElevadoresAltius.slnx
```

Las pruebas unitarias no escriben en MySQL. Las pruebas de integración de CORS y de serialización usan `WebApplicationFactory` y no requieren base de datos. Estado actual: **50 pruebas** (48 unitarias + 2 de CORS).

Los estatus de cotización se serializan como texto camelCase (`draft`, `sent`, `accepted`, `rejected`, `expired`, `superseded`) con `JsonStringEnumConverter` configurado en `Program`; la deserialización acepta también el número del enum.

## PDF de la cotización

`Infrastructure/Pdf/QuotePdfGenerator.cs` genera el documento para el cliente con
**PDFsharp-MigraDoc 6.2.4 (licencia MIT)**: encabezado, folio/versión/fechas, datos del cliente,
partidas con personas/pisos, subtotal, IVA, total, notas y pie de contacto. **No incluye kg,
foso ni huida** porque son medidas internas.

- `Infrastructure/Pdf/AltiusFontResolver.cs` resuelve Arial/Courier en Windows y
  Liberation/DejaVu en Linux; PDFsharp 6 ya no lee fuentes del sistema por sí solo.
- No actualizar a 6.5+ sin licencia: esa versión es AGPL o comercial y lanza
  `PdfSharpLicenseException` si no se carga una licencia.
- El endpoint responde como descarga (`Content-Disposition`) y no modifica el estatus.

## API inicial

- `GET /api/catalog/categories`
- `POST`, `PUT` y `PATCH .../active` para administrar categorías; requieren `X-Admin-Api-Key`.
- `GET /api/catalog/products` con filtro opcional `categoryId`; incluye `elevatorModelId` (NULL = producto normal).
- `GET /api/catalog/elevator-models/{modelId}/options` público: solo `persons`, `minFloors` y `maxFloors`, sin pesos, medidas ni precios.
- `POST`, `PUT` y `PATCH .../active` para administrar productos; requieren `X-Admin-Api-Key`. `elevatorModelId` define si el producto pide personas y pisos.
- `POST /api/quotes/requests` recibe solicitudes públicas y guarda borradores con productos activos y precios calculados desde el catálogo. Para productos configurables exige `persons` y `floors` (1 piso = 1 parada) y guarda la capacidad, la fila de paradas y el snapshot de medidas en `quote_items`; el precio es `elevator_stop_prices.price_amount` si existe, o el del catálogo. No requiere `X-Admin-Api-Key`; limita 5 envíos por minuto y dirección IP.
- `GET /api/quotes?status=&search=&page=&pageSize=` lista solo la última versión de cada cotización con búsqueda por folio, cliente o correo. `pageSize` va de 1 a 100 (20 por defecto).
- `GET /api/quotes/{id}?version={n}` devuelve el detalle con partidas, totales e historial.
- `PUT /api/quotes/{id}/versions/{version}/lines` actualiza cantidad y precio unitario de **cada** línea de un borrador en una transacción; el servidor recalcula subtotal, IVA y total. Fuera de `draft` responde 409.
- `GET /api/quotes/{id}/versions/{version}/pdf` descarga el PDF del cliente sin cambiar el estatus.
- Las demás rutas `/api/quotes` permiten crear, consultar, versionar y cambiar estado; requieren `X-Admin-Api-Key`, igual que el listado, la edición de líneas y el PDF.

La clave compartida es una protección temporal de la API inicial. Antes de exponer la administración a Internet debe sustituirse por autenticación y autorización con usuarios/roles; el límite público por IP debe ajustarse a la infraestructura de producción y a su configuración de proxies confiables.