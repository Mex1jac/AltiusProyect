# Elevadores Altius

Monorepositorio con el sitio público en React/Vite y la API de administración y cotizaciones en ASP.NET Core 10.

## Requisitos

- .NET 10 SDK.
- Node.js y npm compatibles con la versión de Vite declarada en `web/package.json`.
- MySQL 8 o posterior para ejecutar la API.

## Base de datos

La API usa MySQL mediante Dapper. Configura estos valores en el entorno local de la terminal que ejecutará la API, o en `Backend/Altius.Api/appsettings.Development.json` (archivo ignorado por Git):

- `ConnectionStrings__Altius`: cadena de conexión MySQL a la base `Altius`.
- `AdminApiKey`: clave para los endpoints administrativos y las operaciones internas de cotización; no se usa en la solicitud pública.
- `Cors__AllowedOrigins__0`: origen permitido del frontend; para desarrollo usa `http://localhost:5173`. Opcionalmente define `Cors__AllowedOrigins__1` con `http://127.0.0.1:5173` si abres el sitio con esa dirección.
- `VITE_API_BASE_URL`: URL base opcional de la API para el frontend; por defecto `http://localhost:5077`.

No escribas credenciales en este README ni en archivos versionados. En una terminal PowerShell puedes pedirlas interactivamente:

```powershell
$env:ConnectionStrings__Altius = Read-Host "Cadena de conexión MySQL"
$env:AdminApiKey = Read-Host "Clave administrativa"
$env:Cors__AllowedOrigins__0 = "http://localhost:5173"
```

Si prefieres configurarlo en `Backend/Altius.Api/appsettings.Development.json`, la sección debe estar en la raíz del archivo (`Cors`, no dentro de `Logging`).

El esquema está en [schema.sql](Backend/Altius.Api/Infrastructure/Database/schema.sql). Ya fue aplicado a la base de desarrollo `Altius`; en una base nueva debe revisarse y ejecutarse manualmente. La API no ejecuta DDL al arrancar. La base actual contiene datos de prueba marcados con `TEST`.

### Esquema y datos de la tarifa Symbio

El esquema tiene 12 tablas: las 7 de catálogo/cotizaciones y 5 de configuración de elevador
(`elevator_models`, `elevator_capacities`, `elevator_stop_prices`,
`elevator_standard_dimensions` y `elevator_minimum_dimensions`), con 14 relaciones FK. La
capacidad (`load_kg` + `persons`) es la llave que relaciona las paradas/metros con las medidas
de foso y huida.

Los productos configurables se marcan con `products.elevator_model_id`: la solicitud pública
pide **personas** y **pisos** y la cotización guarda la referencia a la capacidad y a la fila
de paradas con un snapshot de las medidas. El cambio está en la migración idempotente
`Backend/Altius.Api/Infrastructure/Database/migrations/20261114_elevator_quote_config.sql`,
ya aplicada a `Altius` y reflejada en `schema.sql`.

En una base nueva, aplica el esquema y luego los datos de la tarifa `TR.220.27.04`:

```powershell
mysql -h <host> -u <usuario> -p < Backend/Altius.Api/Infrastructure/Database/schema.sql
mysql -h <host> -u <usuario> -p Altius < Backend/Altius.Api/Infrastructure/Database/seed/elevator_sym_seed.sql
```

El seed es idempotente: se puede volver a ejecutar sin duplicar filas. Inserta 1 modelo,
8 capacidades (320 a 1600 kg), 112 filas de paradas/metros y 8 + 8 filas de medidas
estándar y mínimas. `price_amount` queda vacío (NULL) a propósito.

El PDF de origen (`TR.220.27.04 SYM 320-1600KG.pdf`) no se versiona: `.gitignore` excluye
los PDF de la raíz y mantiene los del frontend. Los datos extraídos ya están en el seed.

## Ejecutar frontend y API

Abre dos terminales en la raíz del repositorio.

### Terminal 1: API

Configura las variables anteriores en esta terminal y ejecuta:

```powershell
dotnet run --project Backend/Altius.Api --launch-profile http
```

La API escucha en `http://localhost:5077`.

### Terminal 2: sitio web

```powershell
Set-Location web
npm install
npm run dev
```

Vite muestra la URL local al iniciar; normalmente es `http://localhost:5173`. Si ese puerto está ocupado, usa la URL que indique la terminal.

El contenido institucional del sitio sigue siendo estático. La página `/cotizaciones/` sí consume el catálogo público y envía solicitudes a la API; al confirmar, el formulario se limpia automáticamente (productos, personas/pisos y contacto) y solo queda la referencia, así que una nueva solicitud no reenvía los productos anteriores. Los productos configurables piden personas y pisos y **no muestran precios ni medidas**; esos datos quedan en la API y la base. Configura CORS para el origen del frontend. La recepción pública crea borradores, está limitada a 5 envíos por minuto e IP y no requiere la clave administrativa.

### Administración de cotizaciones

Abre `http://localhost:5173/admin/cotizaciones/` (la raíz `/admin/` redirige ahí). Es un área
interna con layout propio: **no** muestra el header, el footer ni el widget de WhatsApp del sitio.

1. Captura la clave configurada en `AdminApiKey`. Se guarda solo en la pestaña
   (`sessionStorage`) y se envía como `X-Admin-Api-Key`; si la API responde 401, la clave se
   borra y se vuelve a pedir.
2. Filtra por estatus o busca por folio, cliente o correo. El listado muestra solo la última
   versión de cada cotización y pagina de 20 en 20.
3. **Ver** abre el detalle con cliente, vigencia, partidas, totales, notas e historial.
4. En cotizaciones **en borrador** puedes editar cantidad y precio unitario por partida; el
   total se recalcula en el servidor al guardar. Fuera de borrador los importes son de solo lectura.
5. **PDF** descarga la cotización para el cliente. No cambia el estatus y no incluye medidas
   internas (kg, foso ni huida).

El envío por correo no está incluido: la entrega al cliente es descargando el PDF. La clave
compartida es protección temporal; usuarios y roles quedan pendientes en la tarea 10.

## Pruebas y verificaciones

Desde la raíz, para el backend:

```powershell
dotnet build ElevadoresAltius.slnx
dotnet test ElevadoresAltius.slnx
```

Para el frontend:

```powershell
Set-Location web
npm test
npm run lint
npm run build
```

Estado actual: **43 pruebas backend** (41 unitarias + 2 de integración de CORS) y **82 pruebas
frontend en 15 archivos**. El backend no necesita MySQL para las pruebas unitarias ni para CORS;
sí lo necesita la API en ejecución para catálogo y cotizaciones.

## Endpoints iniciales

- `GET http://localhost:5077/api/catalog/categories`
- `GET http://localhost:5077/api/catalog/products` (incluye `elevatorModelId` para saber si el producto es configurable)
- `GET http://localhost:5077/api/catalog/elevator-models/{modelId}/options` devuelve solo `persons`, `minFloors` y `maxFloors` (sin kg, medidas ni precios).
- `POST http://localhost:5077/api/quotes/requests` recibe una solicitud pública con contacto, IDs de producto, cantidades y, para productos configurables, `persons` y `floors`; el servidor obtiene precios del catálogo y crea un borrador.
- `GET http://localhost:5077/api/quotes?status=&search=&page=1&pageSize=20` lista la última versión de cada cotización (folio, cliente o correo). Requiere `X-Admin-Api-Key`.
- `GET http://localhost:5077/api/quotes/{id}?version={n}` devuelve el detalle con partidas, totales e historial. Requiere `X-Admin-Api-Key`.
- `PUT http://localhost:5077/api/quotes/{id}/versions/{version}/lines` actualiza cantidad y precio unitario de un borrador; el servidor recalcula totales. Requiere `X-Admin-Api-Key`.
- `GET http://localhost:5077/api/quotes/{id}/versions/{version}/pdf` descarga el PDF del cliente sin cambiar el estatus. Requiere `X-Admin-Api-Key`.
- Las operaciones de escritura del catálogo y las rutas administrativas de cotización requieren el header `X-Admin-Api-Key` con el valor local de `AdminApiKey`.

Más detalle de la API y su configuración está en [Backend/README.md](Backend/README.md).
