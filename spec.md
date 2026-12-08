# Spec — Elevadores Altius (React + Vite)

## Requirements

| # | Tarea | Prioridad | Estado | Notas |
|---|-------|-----------|--------|-------|
| 1 | Copia de https://www.elevadoresaltius.com/ en React + Vite con estructura y navegación idénticas | Alta | Completada | Ver sección "Delivered (Task-01)" |
| 2 | El globo de WhatsApp queda fuera de la línea de visión en varias resoluciones | Alta | Completada | Ver sección "Delivered (Task-02)" |
| 3 | Backend .NET 10 con ASP.NET Core, DDD, Dapper y MySQL | Alta | En progreso | Solución/API y capas iniciales listas; esquema aplicado a Altius (12 tablas, 14 relaciones FK). |
| 4 | Catálogo de productos administrable remotamente | Alta | En progreso | API de categorías/productos implementada parcialmente; faltan imágenes y aplicación administrativa. |
| 5 | Cotizaciones con seguimiento a partir del catálogo | Alta | Completada | Creación, versiones, estados, historial, snapshots, edición de importes en borrador, listado paginado y PDF para el cliente. Ver "Delivered (Tasks 10/12/13)" y "Cotizaciones implementadas". |
| 6 | Carrito y pagos para productos y anticipos | Alta | Cancelada | Cancelada por decisión del usuario (2026-11-14). Nunca se implementó y no hay código que retirar; la recepción pública no incluye pagos. Ver "Cancelled (Task-06)". |
| 7 | Página pública para solicitar cotizaciones a partir del catálogo | Alta | Completada | Página `/cotizaciones/` y captura de borradores; el listado/búsqueda administrativa se trasladó a la tarea 13. Ver "Delivered (Task-07)". |
| 8 | Convertir los cuadros del PDF de tarifa Symbio (320-1600 kg) en tablas relacionadas | Alta | Completada | 5 tablas nuevas en `Altius` con la capacidad (kg + personas) como llave: 8 capacidades, 112 filas de paradas/metros, 8 + 8 dimensiones de foso/huida y precio vacío. Ver "Delivered (Task-08)". |
| 9 | API de imágenes de producto y almacenamiento de archivos | Alta | Pendiente | La tabla `product_images` existe con 0 filas; faltan endpoints y almacenamiento. Depende de la tarea 4. |
| 10 | Aplicación administrativa con autenticación real | Alta | En progreso | Ya existe el área interna `/admin/cotizaciones/` (listado, filtro, detalle, edición de importes y PDF) protegida con `AdminApiKey` temporal. Falta sustituirla por autenticación con usuarios/roles y extenderla al catálogo. Ver "Delivered (Tasks 10/12/13)". |
| 11 | API y UI de configuración Symbio (capacidad → paradas → medidas) | Alta | En progreso | La solicitud pública ya pide personas y pisos y guarda la referencia con snapshot (ver "Delivered (Task-11A)"). Faltan el endpoint interno con medidas completas, el panel administrativo y capturar `price_amount`. |
| 12 | PDF de la cotización | Alta | Completada | Generado en el backend con PDFsharp-MigraDoc 6.2.4 (MIT) en `Infrastructure/Pdf/QuotePdfGenerator.cs`; incluye partidas, personas/pisos, totales y notas, sin kg, foso ni huida. `GET /api/quotes/{id}/versions/{version}/pdf`. Ver "Delivered (Tasks 10/12/13)". |
| 13 | Listado, búsqueda y paginación de cotizaciones | Media | Completada | `GET /api/quotes` con filtro por estatus, búsqueda por folio/cliente/correo y paginación (20 por defecto, máximo 100); muestra solo la última versión de cada cotización. Ver "Delivered (Tasks 10/12/13)". |
| 14 | Suplementos de la tarifa Symbio (páginas 13-28 del PDF) | Media | Pendiente | Cabinas, bajotechos, suelos, espejos, pasamanos, puertas, componentes, maniobras, máquina, foso/huida reducida, doble embarque y exceso de recorrido. |
| 15 | Pruebas de integración MySQL y CI | Media | Pendiente | Hoy solo la prueba de CORS es de integración; falta el pipeline de build y tests. |
| 16 | Publicación y despliegue (hosting, HTTPS, BD de producción) | Media | En progreso | Imágenes Docker separadas para API y web, nginx como origen único, `docker-compose.yml` y pruebas de redirección HTTPS (ver "Delivered (Task-16)"). Falta hosting real, TLS y base de producción. |

---

## In Progress (Tasks 03-05 — backend, catálogo y cotizaciones)

### Backend

- Solución `ElevadoresAltius.slnx` con API ASP.NET Core 10 y proyecto xUnit en `Backend/`.
- Capas organizadas dentro del API: `Domain`, `Application`, `Infrastructure` y `Controllers`.
- Dapper + MySqlConnector. La conexión se lee desde `ConnectionStrings:Altius`; en el entorno local está configurada en `Backend/Altius.Api/appsettings.Development.json` (ignorado por Git). También se puede definir con `ConnectionStrings__Altius`; no hay credenciales en `appsettings.json`.
- CORS lee `Cors:AllowedOrigins` (raíz de la configuración, no dentro de `Logging`) y aplica la política `Frontend` con `AllowAnyHeader`/`AllowAnyMethod`; no se permiten orígenes por defecto. En desarrollo se habilitan `http://localhost:5173` y `http://127.0.0.1:5173` desde `appsettings.Development.json` (ignorado por Git).
- `UseHttpsRedirection` solo se habilita fuera de Development y cuando `HttpsRedirection:Enabled` es `true` (valor por defecto), para que el preflight del frontend en HTTP no reciba redirecciones y para que el contenedor pueda servir HTTP detrás de un proxy TLS.
- Operaciones administrativas protegidas con `AdminApiKey` y el header `X-Admin-Api-Key`. Debe configurarse por entorno; esto es protección inicial, no reemplaza autenticación/roles para producción.
- El DDL está en `Backend/Altius.Api/Infrastructure/Database/schema.sql` y se aplicó a la BD `Altius`: 12 tablas y 14 relaciones FK verificadas. Los datos iniciales de categorías, productos y cotizaciones son de prueba (lote `20261105-86b16d`); la tarifa Symbio se carga con el seed idempotente `Infrastructure/Database/seed/elevator_sym_seed.sql`.

### Catálogo implementado

- Categorías: listado público de activas, consulta individual, creación/edición y archivo lógico.
- Productos: listado de activos por categoría, consulta, alta/edición y archivo lógico. Los productos de categorías archivadas tampoco aparecen en la lectura pública.
- SKU único, precio en MXN y referencia de categoría. El esquema incluye metadatos de imágenes, pero faltan endpoints de imágenes y almacenamiento de archivos.
- Rutas base: `GET/POST /api/catalog/categories`, `GET/PUT /api/catalog/categories/{id}`, `PATCH /api/catalog/categories/{id}/active`; `GET/POST /api/catalog/products`, `GET/PUT /api/catalog/products/{id}`, `PATCH /api/catalog/products/{id}/active`.

### Cotizaciones implementadas

- Crear y consultar cotizaciones versionadas; revisar una cotización enviada crea una nueva versión y conserva la anterior como `superseded`.
- Estados `draft`, `sent`, `accepted`, `rejected`, `expired` y `superseded` con historial. Transiciones inválidas se rechazan.
- Las líneas de catálogo toman nombre, SKU y precio vigentes del servidor; los conceptos manuales requieren precio propio. Cada línea conserva su snapshot y el desglose de impuesto. Los totales se calculan y persisten transaccionalmente.
- Rutas: `POST /api/quotes`, `GET /api/quotes/{id}?version=...`, `GET /api/quotes` (listado paginado), `POST /api/quotes/{id}/versions`, `PUT /api/quotes/{id}/versions/{version}/lines` (importes en borrador) y `PATCH /api/quotes/{id}/versions/{version}/status`.
- Las operaciones administrativas de cotización requieren `AdminApiKey`. La entrada pública `POST /api/quotes/requests` es una excepción limitada por IP; la clave nunca se envía al navegador. El formato del número de cotización (`COT-{año}-{16 caracteres hex}`) es provisional.
- El PDF para el cliente se genera en el backend (`GET /api/quotes/{id}/versions/{version}/pdf`) y no cambia el estado de la cotización. Faltan el catálogo administrativo (tarea 4), autenticación real con roles (tarea 10), datos de cliente reutilizables y pruebas de integración MySQL (tarea 15).

### Validación actual

- `dotnet test ElevadoresAltius.slnx --no-restore`: 52 pruebas aprobadas (48 unitarias + 2 de integración de CORS + 2 de integración de redirección HTTPS), incluidas las del servicio de cotizaciones, el generador de PDF y la serialización de estatus.
- El build de la solución se ejecuta como parte de `dotnet test` y termina correctamente.
- CORS verificado con `WebApplicationFactory`: preflight desde `http://localhost:5173` devuelve `Access-Control-Allow-Origin`, `-Methods` y `-Headers`; un origen desconocido no recibe cabeceras CORS. La política se evalúa al primer uso para que la configuración por entorno esté completa.
- En `Altius` se generaron datos de prueba con el lote `20261105-86b16d`: 6 categorías, 6 productos, 6 cotizaciones y 12 líneas.
- Estados sembrados: 2 `draft`, 1 `sent`, 1 `accepted`, 1 `rejected` y 1 `expired`.
- Verificación de datos: 0 discrepancias en subtotales/impuestos/totales y 0 discrepancias entre snapshots de catálogo y productos actuales.
- La única prueba de integración automatizada cubre CORS; la persistencia MySQL se comprobó con consultas de lectura a MySQL.
- Verificación HTTP en vivo (API en `http://localhost:5077`, origen `http://localhost:5173`): OPTIONS → 204 con `Access-Control-Allow-Origin: http://localhost:5173`; origen `https://evil.example` → 204 sin cabeceras CORS.
- Verificación E2E con Chrome DevTools en `/cotizaciones/`: 1440×900, 768×1024 y 375×812 (emulado), sin overflow horizontal ni errores de consola; el GET real del catálogo devolvió 200 con `access-control-allow-origin` y los 6 productos de prueba se renderizaron.

## Cancelled (Task-06 — carrito y pagos)

Cancelada por decisión del usuario el **2026-11-14**. El alcance original era un carrito
para pagar anticipos de una cotización y productos del catálogo.

- No se implementó ninguna parte (backend, frontend ni tablas), así que no hay código ni
  migraciones que retirar.
- La recepción pública de solicitudes sigue sin pagos: crea borradores de cotización y no
  procesa cobros.
- Si se retoma, requiere las tareas 4 y 5 terminadas, más una pasarela de pago y
  autenticación real (tarea 10).

## Delivered (Task-08 — tablas de configuración Symbio)

Las páginas 3-10 del PDF `TR.220.27.04 SYM 320-1600KG.pdf` (tarifa Symbio, 320-1600 kg)
se convirtieron en 5 tablas relacionadas y ya están aplicadas en la BD `Altius`.
La capacidad (`load_kg` + `persons`, tomada del título de cada cuadro) es la llave que
agrupa las filas de paradas/metros y las dos tablas de Foso/Huida.

| Tabla | Filas | Contenido |
|-------|-------|-----------|
| `elevator_models` | 1 | `SYM` / `Symbio` / tarifa `TR.220.27.04`; `product_id` opcional |
| `elevator_capacities` | 8 | 320/4, 450/6, 630/8, 800/10, 1000/13, 1125/15, 1250/16 y 1600/21 personas, con `speed_mps` 1.00 y `source_title` |
| `elevator_stop_prices` | 112 | 14 filas por capacidad: paradas 2-15 y recorrido 3-42 m (`mts = 3 × (paradas − 1)`); `price_amount` vacío y `currency` MXN |
| `elevator_standard_dimensions` | 8 | Foso Estándar 1200 mm y Huida Estándar 3700 mm (1:1 con la capacidad) |
| `elevator_minimum_dimensions` | 8 | Foso mínimo 300 mm (320-800 kg) o 750 mm (1000-1600 kg); huida mínima 2300 mm, 2600 mm o `CONSULTAR` (1600 kg: `overhead_mm` NULL + `overhead_note`) |

- DDL en `Backend/Altius.Api/Infrastructure/Database/schema.sql`; datos en
  `Backend/Altius.Api/Infrastructure/Database/seed/elevator_sym_seed.sql`.
- El seed es idempotente (`ON DUPLICATE KEY UPDATE`) y se puede re-ejecutar sin duplicar filas.
- `price_amount` se dejó NULL a propósito: los precios del PDF no se importaron.
- Validaciones en `Backend/Altius.Tests/Database/ElevatorSymbioSeedTests.cs`: 8 capacidades,
  14 filas por capacidad, regla `mts = 3 × (paradas − 1)`, dimensiones 1:1 y precio vacío.
- Verificado en MySQL 8.0.46 (`Altius`): 1 modelo, 8 capacidades, 112 filas de paradas,
  8 + 8 dimensiones, 0 huérfanos, 0 filas con precio y 0 filas que violen la regla de distancia;
  la segunda ejecución del seed mantuvo los mismos conteos.
- Nota de origen: los suplementos del PDF usan `1.200 kg / 20 personas` mientras que los
  cuadros de precio usan `1250 kg / 16 personas`; se respetó el cuadro de precio.
- **No incluye** los suplementos de las páginas 13-28 (cabinas, bajotechos, suelos, puertas,
  maniobras, foso/huida reducida y exceso de recorrido).

## Delivered (Task-11A — personas y pisos en la solicitud pública)

Los productos configurables ya piden **personas** y **pisos** en `/cotizaciones/` y la
cotización guarda la referencia a la capacidad y a la fila de paradas de la tarifa Symbio.
Avance parcial de la tarea 11: falta el panel administrativo, el endpoint interno con las
medidas completas y capturar `price_amount`.

### Marcador de producto configurable

- `products.elevator_model_id` (FK opcional a `elevator_models`, `ON DELETE SET NULL`).
  Cuando es NULL el producto se comporta como un artículo normal.
- Los productos `Elevador residencial TEST` y `Elevador comercial TEST` apuntan al modelo
  `SYM`. Se administra desde `POST`/`PUT /api/catalog/products`.
- Migración idempotente con bloques `ALTER` protegidos en
  `Backend/Altius.Api/Infrastructure/Database/migrations/20261114_elevator_quote_config.sql`
  (aplicada a `Altius`); el DDL también está reflejado en `schema.sql`.

### Lógica de selección

- El cliente ve solo dos selects: **Personas** (valores de `elevator_capacities`) y
  **Pisos** (rango 2-15 de `elevator_stop_prices`). No se muestran kg, metros, foso, huida ni
  precios.
- `GET /api/catalog/elevator-models/{modelId}/options` (público) devuelve únicamente
  `persons[]`, `minFloors` y `maxFloors`.
- **1 piso = 1 parada.** La combinación `persons` + `floors` resuelve una capacidad y una fila
  de paradas; si no existe, la API responde 400 con
  `The selected persons and floors combination is not available for this product.`
- Si falta personas o pisos en un producto configurable:
  `Persons and floors are required for this product.`
- Precio de la línea: `elevator_stop_prices.price_amount ?? products.unit_price`. Con
  `price_amount` vacío hoy se usa el precio del catálogo.
- Las medidas completas (kg, paradas, metros, foso mínimo y huida mínima) se resuelven en el
  servidor y quedan disponibles para administración/PDF; nunca se envían a la vista pública.

### Persistencia en `quote_items`

| Columna | Contenido |
|---------|-----------|
| `elevator_capacity_id` | FK a `elevator_capacities` (`ON DELETE SET NULL`) |
| `elevator_stop_price_id` | FK a `elevator_stop_prices` (`ON DELETE SET NULL`) |
| `elevator_persons` | Personas seleccionadas |
| `elevator_load_kg` | Carga de la capacidad |
| `elevator_stops` | Paradas (= pisos) |
| `elevator_travel_meters` | Recorrido de la fila de paradas |
| `elevator_pit_mm` | Foso mínimo (o estándar si falta el mínimo) |
| `elevator_overhead_mm` | Huida mínima (NULL para 1600 kg) |

Se guarda el identificador **y** el snapshot completo, así una cotización emitida no cambia
si luego se edita la tarifa.

### Frontend y pruebas

- `QuoteRequestPage.tsx` quitó precios de la vista (siguen en la API y la BD), pide personas y
  pisos por producto configurable, resume `N × Producto — 8 personas, 6 pisos` y valida antes
  de enviar. Al confirmar un envío exitoso se limpian productos, selecciones y datos de
  contacto, así que una segunda solicitud no reenvía los artículos anteriores (corregido tras
  reporte del usuario; lo cubre una prueba de regresión). **Nueva cotización** limpia también
  la referencia mostrada.
- Backend: 34 pruebas (`QuoteServiceTests` incluye personas/pisos requeridos, combinación
  inválida, snapshot, precio de tarifa y producto normal).
- Frontend: 75 pruebas (8 de `QuoteRequestPage`, incluidas las aserciones de que no se
  muestran precios ni medidas y la de que un segundo envío solo incluye el producto nuevo).
- Verificación HTTP real: `POST /api/quotes/requests` con `persons: 8, floors: 6` guardó
  capacity 3 (630 kg / 8 personas), stop_price 33 (6 paradas / 15 m), foso 300 mm, huida
  2300 mm y precio 185000. E2E en Chrome DevTools a 1440, 768 y 375 px sin overflow, sin
  errores de consola y sin precios ni medidas visibles.
- Los datos de prueba generados durante la verificación se eliminaron.

## Delivered (Tasks 10/12/13 — panel administrativo, PDF y listado)

Panel interno en `/admin/cotizaciones/` para que el personal consulte cotizaciones, filtre por
estatus, ajuste importes de un borrador y descargue el PDF que se entrega al cliente. La
autenticación sigue siendo la clave temporal `AdminApiKey`; la tarea 10 continúa abierta por
usuarios/roles y por el catálogo administrativo.

### Listado y búsqueda (tarea 13)

- `GET /api/quotes` devuelve solo la **última versión** de cada cotización con
  `status`, `search`, `page` y `pageSize`. `search` busca en folio, nombre y correo del cliente.
- `page` se normaliza a 1 como mínimo y `pageSize` a 20 si llega fuera de 1-100.
- Respuesta `QuotePageView`: `items[]`, `page`, `pageSize`, `totalCount` y `totalPages`.
- `QuoteSummaryView` incluye `itemCount`, totales, moneda, fechas y datos de contacto.
- Los estatus se serializan como texto camelCase (`draft`, `sent`, `accepted`, `rejected`,
  `expired`, `superseded`) mediante `JsonStringEnumConverter` configurado en `Program`, para
  que el frontend use claves estables; la deserialización acepta también el valor numérico.
- La consulta usa un CTE con `MAX(version_number)` por `quote_id` y ordena por fecha descendente.

### Edición de importes (tarea 5)

- `PUT /api/quotes/{id}/versions/{version}/lines` acepta `{ lines: [{ itemId, quantity, unitPrice }] }`.
- Solo se permite en estatus `draft`; fuera de ese estado responde **409**.
- Debe enviarse **cada** línea existente exactamente una vez; si falta o sobra alguna responde **400**.
- El servidor recalcula subtotal, IVA (tarifa guardada por línea) y total con `QuoteCalculator`,
  actualiza `quote_items` y `quote_versions` en una transacción y devuelve la cotización completa.
- No cambia estatus, versiones ni snapshots de configuración de elevador.

### PDF de la cotización (tarea 12)

- `GET /api/quotes/{id}/versions/{version}/pdf` responde `application/pdf` con
  `Content-Disposition: attachment; filename="{folio}-v{versión}.pdf"` y `Cache-Control: no-store`.
- Generado en el servidor con **PDFsharp-MigraDoc 6.2.4** (licencia MIT) en
  `Infrastructure/Pdf/QuotePdfGenerator.cs`. Se eligió 6.2.4 porque 6.5.0 pasó a AGPL o
  licencia comercial de pago y lanza `PdfSharpLicenseException` sin cargar licencia.
- Contenido: encabezado, folio/versión/fecha/vigencia, datos del cliente, partidas con
  personas/pisos, subtotal, IVA, total, notas y pie de contacto.
- **No incluye** kg, foso ni huida: son medidas internas. Tampoco cambia el estado de la cotización.
- `Infrastructure/Pdf/AltiusFontResolver.cs` resuelve Arial/Courier en Windows y
  Liberation/DejaVu en Linux, porque PDFsharp 6 ya no lee fuentes del sistema automáticamente.
- CORS expone `Content-Disposition` para que el navegador conserve el nombre del archivo.

### Interfaz administrativa (tarea 10, parcial)

- Ruta `/admin/cotizaciones/` (con `/admin/` redirigiendo) y layout propio: **sin** header,
  footer ni widget de WhatsApp del sitio público.
- La clave se captura en pantalla, se guarda en `sessionStorage` y se envía como
  `X-Admin-Api-Key`. Un **401** borra la clave y vuelve a pedirla.
- Listado con filtro por estatus, búsqueda con retardo de 350 ms, paginación y acciones
  **Ver** y **PDF** por fila.
- Detalle con cliente, vigencia, partidas, totales, notas e historial. Solo los borradores
  muestran campos editables (cantidad y precio unitario) y el botón **Guardar cambios**;
  el total se previsualiza antes de guardar.
- Descarga del PDF como blob con `Content-Disposition`, sin recargar la página.
- Archivos: `web/src/infrastructure/adminQuoteApi.ts`,
  `web/src/presentation/pages/AdminQuotesPage.tsx`,
  `web/src/presentation/components/admin/AdminLayout.tsx` y `App.tsx` (rutas públicas/administrativas).

### Pruebas y verificación

- Backend: **52 pruebas** (48 unitarias + 2 de CORS + 2 de redirección HTTPS). Incluyen listado/validaciones del
  servicio, actualización de líneas, un generador de PDF que abre el documento resultante y la
  serialización de `QuoteStatus` como texto camelCase (`draft`, `sent`, …).
- Frontend: **82 pruebas en 15 archivos**; 7 cubren el panel: clave, filtro, búsqueda, PDF,
  edición por línea, detalle y rechazo 401.
- `npm run lint` y `npm run build` sin errores.
- E2E con Chrome DevTools contra la **API real y MySQL `Altius`**: **1440×900, 768×1024 y
  375×812**, sin overflow horizontal ni errores de consola. Se verificaron clave, listado
  (19 cotizaciones), filtro `sent`, búsqueda `Ana`, detalle, guardado sin cambios y descarga
  del PDF.
- Endpoints verificados con HTTP real: listado paginado (19 cotizaciones, 7 páginas con
  `pageSize=3`), filtro por estatus, búsqueda, `401` sin clave, `409` al editar una cotización
  enviada, `400` al omitir una línea, `PUT` de líneas sin alterar totales y PDF `200` de 84 KB.
- PDF real revisado visualmente: folio completo en una línea, partidas con personas/pisos y
  totales dentro del margen, sin kg/foso/huida.

## Delivered (Task-16 — contenedores Docker)

Avance de la tarea 16: las dos aplicaciones se empaquetan por separado y se ejecutan juntas con
Compose. Siguen pendientes el hosting real, el certificado TLS y la base de producción.

### Imágenes

- `Backend/Altius.Api/Dockerfile`: multi-stage `sdk:10.0` → `aspnet:10.0`; publica en Release,
  instala `fonts-dejavu-core` para `AltiusFontResolver`, corre como usuario `app` y escucha en el
  puerto `8080`. `.dockerignore` excluye `bin`, `obj`, `appsettings.Development.json` y
  `Infrastructure/Database`.
- `web/Dockerfile`: `node:24-alpine` ejecuta `npm ci` y `npm run build` con
  `VITE_API_BASE_URL=""`; `nginx:stable-alpine` sirve `dist` y hace proxy de `/api/` a
  `http://api:8080`. `.dockerignore` excluye `node_modules`, `dist` y `.env*`.
- `web/nginx.conf`: fallback de SPA para `/`, `/cotizaciones/` y `/admin/cotizaciones/`,
  `Cache-Control` inmutable para `/assets/`, `no-cache` para `index.html` y resolución por
  petición del nombre `api` con el DNS de Docker. Conserva `X-Forwarded-Proto` del proxy TLS del
  host.

### Compose

- `docker-compose.yml` con servicios `api` y `web`, red `altius`, imágenes `altius-api:latest` y
  `altius-web:latest`, `restart: unless-stopped` y healthchecks (TCP 8080 para la API y HTTP para
  nginx).
- La API no publica puertos. Solo `web` expone `${ALTIUS_WEB_PORT:-8080}:80`.
- MySQL queda fuera de Compose: `extra_hosts: host.docker.internal:host-gateway` permite alcanzar
  la instancia instalada en el host.
- Variables `ALTIUS_DB_CONNECTION`, `ALTIUS_ADMIN_KEY` y `ALTIUS_WEB_PORT` desde `.env` (ignorado
  por Git). Ninguna credencial se guarda en las imágenes ni en archivos versionados.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` conserva IP y esquema reales; el puerto de la API no
  está publicado, así que no se aceptan encabezados de proxies externos.
- `HttpsRedirection__Enabled=false` desactiva la redirección HTTPS dentro del contenedor; TLS
  termina en el proxy del host.

### Cambio de código

- `Program.cs` solo llama `UseHttpsRedirection()` fuera de Development **y** cuando
  `HttpsRedirection:Enabled` es `true` (valor por defecto). El comportamiento local no cambia y
  Compose puede servir HTTP interno.
- Pruebas nuevas en `Backend/Altius.Tests/Integration/HttpsRedirectionTests.cs`: en Production con
  la bandera activa responde `307` hacia `https://`; con la bandera desactivada no redirige y
  devuelve `401` por falta de clave administrativa.

### Verificación

- `dotnet build ElevadoresAltius.slnx`: 0 errores, 0 advertencias.
- `dotnet test ElevadoresAltius.slnx`: **52 pruebas aprobadas**.
- `cd web && npm test`: **82 pruebas en 15 archivos**; `npm run lint` y `npm run build` sin errores.
- `docker compose up -d --build --wait`: ambos servicios `healthy`.
- Smoke HTTP en `http://localhost:8080`: `/`, `/cotizaciones/` y `/admin/cotizaciones/` → 200;
  `/api/quotes` sin clave → 401; `/api/quotes/requests` inválido → 400 y el sexto envío → 429
  (límite por IP conservado detrás de nginx); `/api/catalog/products` → 500 sin MySQL.
- Chrome DevTools en 1440×900, 768×1024 y 375×812: sin overflow horizontal, header/footer/WhatsApp
  presentes y sin errores de consola; el único error de red es el 500 esperado del catálogo sin BD.
- No se pudo validar catálogo, cotizaciones ni PDF contra MySQL desde este equipo porque no hay una
  instancia local en el puerto 3306; queda para el servidor o una conexión remota.

## Delivered (Task-01 — réplica del sitio público)

Réplica funcional de las **5 páginas del menú principal** del sitio original
(WordPress + Elementor), construida desde cero en React 19 + Vite + TypeScript
con arquitectura DDD.

### Rutas y páginas (idénticas a los slugs originales)

| Ruta | Página | Título (`document.title`) |
|------|--------|---------------------------|
| `/` | Inicio (hero slideshow, acerca de nosotros, banner de productos, 4 tipos de elevadores, CTA FAQ, pre-footer social) | Inicio - Elevadores Altius |
| `/quienes-somos/` | Quienes somos (hero, Misión/Visión/Valores, contadores 250/10/200, calidad, certificados TÜV/ISO/UNE, video YouTube, CTA + barra de privacidad) | Quienes Somos - Elevadores Altius |
| `/productos/` | Productos (hero solo-imagen, intro, grid 4×3 con 12 tarjetas, barras 60/20/10/10, catálogo PDF, CTA) | Productos - Elevadores Altius |
| `/proyectos-especiales-en-america-latina/` | Proyectos (hero, elevadores inclinados + 8 áreas de aplicación + 2 columnas + video, escaleras eléctricas con fondo + 2 tarjetas + video, CTA) | Proyectos - Elevadores Altius |
| `/contacto/` | Contacto (hero, oficinas con iconos, "Solicitud de cotización", 10 redes sociales, mapa Google, video) | Contacto - Elevadores Altius |

Fuera de alcance (según decisión del usuario): 12 páginas de detalle de
productos, FAQ, Aviso de Privacidad y catálogo PDF → sus enlaces apuntan al
sitio original `https://www.elevadoresaltius.com/...`.

### Estructura DDD (`web/src`)

```
domain/entities/site.ts            # Tipos de contenido (HomeContent, NavItem, SocialLink, …)
domain/ports/contentRepository.ts  # Puerto ContentRepository
application/services/siteService.ts# Servicio único de acceso al contenido
infrastructure/data/*.ts           # Contenido estático (copy exacto del original)
infrastructure/staticContentRepository.ts # Adaptador que implementa el puerto
presentation/                      # React: páginas, componentes, hooks, contexto
  siteContext.tsx                  # Composition root inyecta SiteService (DI por contexto)
  components/  Header, Footer, WhatsAppWidget, Slideshow, SocialLinks, RichTextView
  pages/       HomePage, AboutPage, ProductsPage, ProjectsPage, ContactPage
  hooks/       useReveal (animación al hacer scroll), useCountUp (contadores)
```

- El composition root (`App.tsx`) arma `StaticContentRepository → SiteService → SiteContext.Provider`.
  Un repositorio respaldado por API puede sustituirlo sin tocar aplicación ni presentación.

### Detalles de fidelidad

- **Imágenes:** 45 archivos descargados a `web/public/images` (6.1 MB); el sitio
  no depende del CDN del original en desarrollo.
- **Tokens medidos del original:** fondo `#F8F7F3`, texto `#62615C`, títulos
  `#1E1810`, acento `#F9C349` (píldoras radius 100px), WhatsApp `#2DB742`,
  Montserrat 400/700, heroes 901/901/721/853/666 px, h1 70 px, header 110 px.
- **Header:** transparente absoluto sobre el hero, logo 100×100, nav con
  subrayado amarillo en la ruta activa; hamburguesa ≤900 px (menú oscuro con 5 links).
- **Slideshow CSS puro** (cross-fade + Ken Burns, 15 s para 3 slides) en el hero
  y en la sección de productos; respeta `prefers-reduced-motion`.
- **Widget WhatsApp:** burbuja fija 56 px + tooltip (oculto <600 px) + popup de
  351 px con cabecera verde "Permítanos atenderle" y los 3 agentes reales
  (Sofía Prieto / Bernardo Hernández / Ventas) con sus números y textos.
- **Iconos:** Font Awesome 7.3.1 (`@fortawesome/fontawesome-free`), mismas
  clases `fab/fas/far` que el original.
- **Videos embebidos:** `sBqS7nBP6cI` (quienes somos), `GzO-l3-z7ns` y
  `sCjQSCiMYd8` (proyectos), `yNvHjSVQK3Y` con `controls=0` (contacto).
- **Mapa:** iframe de Google Maps con la dirección real (C. Nicolás Bravo 1936, Metepec).

### Decisiones

1. **Formulario "Solicitud de cotización":** el widget del original renderiza
   vacío (roto en WordPress). Se replica como título, sin campos.
2. **Badge "NORMAS INTERNACIONALES":** no existe en el DOM en vivo (artefacto
   transitorio de Elementor) → no se replica.
3. **Contadores:** valores reales 250 / 10 / 200 (los del AJAX del original).
4. **Aviso de Privacidad / FAQ / catálogo / detalle de productos:** enlaces al
   sitio original (fuera del alcance de las 5 páginas).
5. **`useReveal` / `useCountUp`:** si `IntersectionObserver` no existe (jsdom)
   o hay `prefers-reduced-motion`, muestran el estado final de inmediato
   (contenido nunca queda oculto y los tests son deterministas).
6. **Contenido institucional estático:** el contenido vive en `infrastructure/data`.
  La página de cotizaciones (Task-07) consume endpoints públicos del catálogo y
  de recepción de solicitudes; no sustituye el repositorio de contenido del sitio.

### Tests (Vitest + Testing Library — jsdom)

13 archivos, **67 tests, todos en verde**:

| Archivo | Cubre |
|---------|-------|
| `src/test/siteService.test.ts` | Servicio: 5 nav items, rutas internas, contenido por página, agentes WhatsApp, redes, privacidad |
| `src/test/staticContentRepository.test.ts` | Integridad de datos: slugs únicos, imágenes locales, 12 tarjetas externas, barras = 100 %, contadores, 8 áreas, 6 grupos de oficinas, teléfonos únicos, colores/íconos de redes |
| `src/test/appRouting.test.tsx` | Las 5 rutas renderizan + `document.title` correcto, navegación por el header, ruta desconocida → home, chrome permanente en todas las páginas |
| `Header.test.tsx` | Logo + 5 links, ruta activa, hamburguesa (aria-expanded) |
| `Footer.test.tsx` | Copyright + powered by |
| `WhatsAppWidget.test.tsx` | Apertura/cierre, 3 agentes, hrefs `api.whatsapp.com` con cada teléfono, clase `is-open` (habilita el tope del popup) |
| `RichTextView.test.tsx` | Texto plano, `<strong>`, enlaces inline |
| `Slideshow.test.tsx` | 1 div por slide, delays escalonados, duración total, aria-hidden |
| `HomePage.test.tsx` | Hero + CTA, acerca de, 3 blurbs, 4 tarjetas, FAQ externo, redes + píldora |
| `AboutPage.test.tsx` | Hero, 3 pilares, contadores finales, 3 columnas de calidad, 3 certificados, video, CTA/privacidad |
| `ProductsPage.test.tsx` | Hero sin texto, intro, 12 tarjetas externas, 4 barras, PDF, CTA |
| `ProjectsPage.test.tsx` | Hero con línea amarilla, 8 áreas, 2 videos, 2 tarjetas de escaleras, CTA |
| `ContactPage.test.tsx` | 6 grupos de oficinas, heading sin formulario, 10 redes, mapa, video `controls=0` |

### Verificación E2E (chrome-devtools)

- **1920×1080:** captura full-page de las 5 páginas; sin errores de consola
  (solo mensajes de Vite/React); popup de WhatsApp abierto y verificado por
  píxeles (cabecera `#2DB742` + cuerpo blanco); mapa y videos YouTube cargan.
- **768×1024:** sin overflow horizontal en las 5 páginas; layout de tablet
  (hamburguesa, grid 2 columnas, blurbs apilados).
- **375×812 (emulación móvil):** sin overflow horizontal en las 5 páginas;
  hamburguesa abre/cierra con 5 links táctiles de 51 px; tooltip de WhatsApp
  oculto (<600 px); todo el contenido legible.

### Comandos

La guía de ejecución conjunta del frontend y la API está en `README.md` en la raíz del repositorio.

```bash
cd web
npm install
npm run dev        # http://localhost:5173
npm run lint       # oxlint
npm run build      # tsc -b && vite build
npm test           # vitest run (13 archivos / 67 tests)
npm run test:coverage
```

---

## Delivered (Task-02 — widget WhatsApp siempre visible)

**Problema reportado:** "en varias resoluciones el globo de WhatsApp queda por
debajo de la línea de visión del usuario".

**Diagnóstico (medido con chrome-devtools):** el FAB cerrado estaba siempre
visible en las 5 páginas × 9 resoluciones (1920→360 px), se mantenía `fixed`
al hacer scroll y sin elementos encima (`elementFromPoint`). El fallo real era
el **popup abierto**: crecía hacia arriba desde el FAB sin límite y se salía
por el borde superior en pantallas bajas o landscape:

| Viewport | top del popup (antes) | top (después) |
|---|---|---|
| 1440×700 | 92 ✓ | 164 ✓ |
| 1024×600 | **−8 ✗** | 64 ✓ |
| 812×375 (landscape) | **−233 ✗** | 16 ✓ |
| 744×390 (landscape) | **−218 ✗** | 16 ✓ |
| 1366×768 / 768×1024 / 375×812 / 360×640 / 1920×1080 | ✓ | ✓ |

**Solución (solo `WhatsAppWidget.css` + clase `is-open` ya existente):**

1. `.whatsapp-popup` con `max-height: calc(100dvh - 182px)` (reserva: FAB 56 +
   gap 14 + offset inferior 96 + margen superior 16) y `display: flex` en
   columna; cabecera y aviso con `flex-shrink: 0`.
2. `.whatsapp-agents` con `overflow-y: auto` → en viewports cortos la lista de
   agentes hace scroll dentro del popup (evidencia: 812×375).
3. `.whatsapp-widget.is-open .whatsapp-tooltip { display: none }` → el tooltip
   es redundante con el popup abierto (conducta del original, que lo oculta) y
   libera 72 px de altura.
4. `@media (max-width: 600px)`: `max-height: calc(100dvh - 110px)` (menor
   offset inferior: 24 px, sin tooltip).

**Verificación E2E (chrome-devtools):**

- Popup abierto `fullyVisible: true` en 9 resoluciones: 1920×1080, 1440×700,
  1366×768, 1024×768, **1024×600**, 768×1024, **812×375**, **744×390**,
  375×812 y 360×640.
- Screenshots de evidencia: `wa-fix-open-1024x600.png`, `wa-fix-open-812x375.png`,
  `wa-fix-open-1366x768.png`.
- Sin errores de consola al abrir/cerrar el popup en 1920×1080, 768×1024 y
  375×812.
- Test nuevo: `marks the widget as open so CSS can hide the tooltip and cap
  the popup height` → **13 archivos / 67 tests en verde**.

---

## Delivered (Task-07 — solicitud pública de cotización)

- Se agregó la entrada **Cotizaciones** al menú y la ruta `/cotizaciones/`.
- La página mantiene el hero, la paleta, tipografía y controles del sitio; carga productos activos desde `GET /api/catalog/products`, permite buscar, seleccionar productos y ajustar cantidades, y solicita nombre más correo o teléfono.
- Después de enviar correctamente, muestra la referencia y el botón **Nueva cotización**, que limpia los productos y datos de contacto para iniciar otra solicitud.
- `POST /api/quotes/requests` acepta únicamente contacto, IDs de producto y cantidades. El backend valida contacto y líneas, vuelve a comprobar que cada producto esté activo y usa el precio/nombre vigentes del catálogo para guardar una cotización `draft`. La respuesta confirma el número, sin enviar una cotización formal al cliente.
- El endpoint público no requiere ni expone `AdminApiKey`; está limitado a 5 envíos por minuto y dirección IP. Las demás operaciones de cotización mantienen la protección administrativa.
- El frontend usa `VITE_API_BASE_URL` y, si no se define, `http://localhost:5077`.
- El listado/búsqueda interna de borradores se trasladó a la tarea 13; la recepción pública no incluye panel administrativo, PDF ni pagos (tarea 6 cancelada).
- Pruebas agregadas: snapshot de catálogo y validación de datos en `QuoteServiceTests`; navegación, carga, selección/cantidad y envío sin precios del cliente en `QuoteRequestPage.test.tsx`.
- Suite posterior al cambio: 14 archivos / 71 pruebas frontend y 23 pruebas backend (29 tras la tarea 8).
- Verificación E2E con Chrome DevTools: 1440×1000, 768×1024 y 375×812; sin overflow horizontal, hero/logo cargados y consola sin errores. El catálogo cargó los 6 productos reales de desarrollo; seleccionar y editar cantidad actualizó el resumen.
- Prueba HTTP sin insertar datos: cinco solicitudes inválidas devolvieron 400 y el sexto envío devolvió 429. El GET real permitió detectar y corregir el mapeo Dapper de `IsActive` en el catálogo.
