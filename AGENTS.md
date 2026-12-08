# Contexto del proyecto: 

Desarrollar una sitio web que permita mostrar los productos y proyectos de elevadores altius a los potenciales clientes para atraer nuevas ventas 

## 1. Objetivo
- Qué es: Es un sitio web que permite mostrar tamnto los proyectos como los productos que se ofrecen a los potenciales clientes
- Para qué sirve: permite visualizar los tipos de elevadores que pueden instalarse asi como los proyectos ya realizados por la empresa
- Estado actual: en desarrollo.

## 2. Rol
- Actúa como programador que escribe código de C# el codigo debe er lo mas simple posible.

## 3. Alcance e hitos
- Crear un sitio web que permita a la empresa mostrar sus productos y las posibilidades existentes si contratas algun producto. 
 Funcionalidades iniciales:
  1. crear un sitio con la misma estructura que este "https://www.elevadoresaltius.com/" la pagina es mia asi que no infringes ninguna ley.
  2. crear una aplicacion con un catalogo de productos que pueda ser administrado remotamente sin hacer publicaciones. 
  3. crear un proceso de cotizaciones que permita dar seguimiento a las mismas, con los articulos publicados debe ser capaz de emitir la cotizacion correspondiente.
  4. ~~crear un carrito de compras que tepermita pagar tanto adelantos de una cotizacion como productos que incluyas del catalogo.~~ **Cancelado** (tarea 6): el alcance no incluye pagos ni carrito; la recepción pública solo crea borradores de cotización.
  
- Deben ser 2 proyectos separados: uno para la página web y otro para la aplicación de control de las rentas.
- Estructurar el proyecto con el patrón Domain-Driven Design (DDD).
- Tests para probar todo de manera unitaria.

## 4. Stack y estructura
- Lenguaje(s): C#
- Framework(s): .NET 10 (`net10.0`), ASP.NET Core Web API (con controladores).
- La base de datos es MySQL; el esquema inicial de catálogo/cotizaciones está en `Backend/Altius.Api/Infrastructure/Database/schema.sql` y ya fue aplicado a la BD activa `Altius` (12 tablas, 14 relaciones FK). Los datos de la tarifa Symbio se cargan con `Backend/Altius.Api/Infrastructure/Database/seed/elevator_sym_seed.sql` (idempotente). Los cambios de personas/pisos están en `Backend/Altius.Api/Infrastructure/Database/migrations/20261114_elevator_quote_config.sql` (también aplicada).
- las conexiones a la base de datos son mediante dapper.
- Frontend: React 19 + Vite + TypeScript en la carpeta `web/`.
- Contenedores: `Backend/Altius.Api/Dockerfile` y `web/Dockerfile` (imágenes separadas) más `docker-compose.yml`; nginx sirve la SPA y publica `/api/` hacia la API. MySQL queda fuera de Compose y se alcanza con `host.docker.internal`.
- Gestor de paquetes: dotnet (backend), npm (frontend).
- Solución: `ElevadoresAltius.slnx` (formato nuevo de .NET 10).


- Capas DDD (carpetas dentro de cada proyecto):
  - `Domain/` — entidades y puertos (interfaces).
  - `Application/` — casos de uso (services) y DTOs.
  - `Infrastructure/` — adaptadores ().
  - `Controllers/` — capa de presentación HTTP.
  - Comunicación: **API HTTP** entre Web y backend.

## 5. Cómo ejecutar

- **Frontend (dev):** `cd web && npm run dev` → `http://localhost:5173`.
- **Build de producción:** `cd web && npm run build` (tsc + vite).
- **Tests:** `cd web && npm test` (Vitest, 15 archivos / 82 tests).
- **Lint:** `cd web && npm run lint` (oxlint).
- Backend API: `dotnet run --project Backend/Altius.Api` (solución `ElevadoresAltius.slnx`). Configura `ConnectionStrings__Altius`, `AdminApiKey` y `Cors__AllowedOrigins__0` por entorno.
- **Ejecución conjunta:** consulta `README.md` en la raíz para levantar frontend y API en terminales separadas.
- **Tests backend:** `dotnet test ElevadoresAltius.slnx` (xUnit). **Tests frontend:** `cd web && npm test` (Vitest).
- **Docker:** crea `.env` con `ALTIUS_DB_CONNECTION`, `ALTIUS_ADMIN_KEY` y, opcionalmente, `ALTIUS_WEB_PORT`; luego `docker compose up -d --build`. El sitio queda en `http://localhost:${ALTIUS_WEB_PORT:-8080}` y la API solo es accesible por la red interna. Consulta `README.md`, sección "Ejecutar con Docker".

## 6. Convenciones
- Estilo: camelCase.
- Idiomas: código en inglés, comentarios en inglés.
- Ramas/commits: se deben hacer commits en https://github.com/Mex1jac/AltiusProyect
- No subir: archivos con datos de conexiones o credenciales.

## 7. Reglas para ti (el agente)
- Siempre: añade/actualiza tests al cambiar la lógica.
- Después de cada cambio en código, esquema de base de datos, configuración o documentación, ejecuta las pruebas y verificaciones pertinentes antes de terminar. Al finalizar, muestra una lista de cada prueba/comando ejecutado y su resultado; si alguno no aplica o no pudo ejecutarse, indícalo y explica por qué.
- Nunca: no modifiques credenciales ni archivos `.env`.
- Verificación antes de terminar: corre `dotnet build` (y `dotnet test`) y muéstrame la salida.
- Si algo es ambiguo: pregúntame antes de asumir.
- cada vez que haya un cambio actualizar con la informacion mas reciente tanto el backlog como spec.md. 
- usar skill  vercel-react-best-practices para la parte web siempre.
- usar el mcp chrome-devtools para probar con almenos 3 resoluciones diferentes. 
- Siemre muestrame una lista de los test ejecutados y el resultado.
- siempre actualiza el readme.md con los pasos a seguir para ejecutar el proyecto

## 8. Tareas / backlog
Lee el archivo spec.md para cada una de las funcionalidades que no estén completadas y actualiza spec.md y este archivo cuando se completen
| # | Tarea | Prioridad | Estado | Notas |
|---|-------|-----------|--------|-------|
| 1 | hacer una copia exacta de la pagina  "https://www.elevadoresaltius.com/" en react + vite la estructura y navegacion deben ser identicas    | Alta          | Completada | Ver spec.md sección "Delivered (Task-01)": 5 páginas con rutas idénticas a los slugs originales, DDD (`domain/application/infrastructure/presentation`), 45 imágenes locales, Font Awesome, widget WhatsApp, 67 tests en verde, E2E chrome-devtools en 1920/768/375 px sin overflow ni errores de consola. |
| 2 | en varias resoluciones el globo de whatsup queda por debajo de la linea de vision del usuario | Alta | Completada | Ver spec.md sección "Delivered (Task-02)": el popup abierto se salía del viewport en pantallas bajas/landscape (1024×600, 812×375, 744×390). Fix en `WhatsAppWidget.css` (max-height con `dvh`, lista con scroll, tooltip oculto con popup abierto). Popup `fullyVisible` en 10 resoluciones, 67 tests en verde. |
| 3 | Crear el backend .NET 10 como proyecto separado (ASP.NET Core Web API + DDD + Dapper + MySQL, solución `ElevadoresAltius.slnx`) | Alta | En progreso | Solución, API por capas, conexión MySQL por configuración (desarrollo en `appsettings.Development.json`, ignorado por Git), CORS verificado con pruebas de integración y tests creados. Esquema aplicado a `Altius`: 12 tablas y 14 relaciones FK. Ver `spec.md`, sección "In Progress (Tasks 03-05)". |
| 4 | Aplicación de control con catálogo de productos administrado remotamente (sin publicaciones) | Alta | En progreso | API de categorías y productos (lectura, alta, edición y archivo lógico), precios MXN, SKU y filtro por categoría. 6 productos de prueba en `Altius`, lote `20261105-86b16d`. Falta API de imágenes (tarea 9) y aplicación administrativa del catálogo (tarea 10); la administración de cotizaciones ya existe. Ver `spec.md`. |
| 5 | Proceso de cotizaciones con seguimiento y emisión a partir de artículos del catálogo | Alta | Completada | API para crear/consultar/versionar cotizaciones, transiciones e historial; líneas con snapshot y cálculo de impuestos. Listado paginado, edición de importes en borrador y PDF para el cliente (tareas 12 y 13). 6 cotizaciones de prueba en `Altius`, lote `20261105-86b16d`. Falta documento PDF firmado o envío por correo (fuera de alcance) y pruebas de integración MySQL (tarea 15). Ver `spec.md`, "Delivered (Tasks 10/12/13)". |
| 6 | Carrito de compras para pagar adelantos de una cotización y productos del catálogo | Alta | Cancelada | Cancelada por decisión del usuario (2026-11-14). No se implementó y no hay código ni tablas que retirar. Ver `spec.md`, sección "Cancelled (Task-06)". |
| 7 | Añadir al sitio público una página de solicitud de cotización con catálogo desde la API, selección de productos y cantidades, datos de contacto y envío de la solicitud. | Alta | Completada | `/cotizaciones/` y `POST /api/quotes/requests` crean borradores con precios obtenidos del catálogo; botón "Nueva cotización" reinicia el formulario tras el envío. Los productos configurables piden personas y pisos y no muestran precios ni medidas (ver tarea 11 y "Delivered (Task-11A)"). Tras un envío exitoso la selección y el contacto se limpian, así que la siguiente solicitud no reenvía los productos anteriores. El endpoint no usa `AdminApiKey` y limita 5 envíos/minuto por IP. 75 tests frontend y 34 backend al cerrar la tarea (hoy 82 y 52); E2E en 1440/768/375 px sin overflow. El listado/búsqueda interna se trasladó a la tarea 13. Ver `spec.md`, sección "Delivered (Task-07)". |
| 8 | Convertir los cuadros del PDF de tarifa Symbio (TR.220.27.04, 320-1600 kg) en tablas relacionadas usando kg + personas como llave | Alta | Completada | 5 tablas nuevas en `Altius` (`elevator_models`, `elevator_capacities`, `elevator_stop_prices`, `elevator_standard_dimensions`, `elevator_minimum_dimensions`): 1 modelo, 8 capacidades, 112 filas de paradas/metros, 8 + 8 dimensiones de foso/huida y `price_amount` vacío. Seed idempotente en `Infrastructure/Database/seed/elevator_sym_seed.sql`; 6 tests nuevos (`ElevatorSymbioSeedTests`), 29 backend en verde. Ver `spec.md`, sección "Delivered (Task-08)". |
| 9 | API de imágenes de producto y almacenamiento de archivos | Alta | Pendiente | La tabla `product_images` existe con 0 filas; faltan endpoints y almacenamiento. Depende de la tarea 4. |
| 10 | Aplicación administrativa con autenticación real | Alta | En progreso | Ya existe el área interna `/admin/cotizaciones/` con clave temporal `AdminApiKey` (guardada en `sessionStorage`, enviada como `X-Admin-Api-Key`): listado, filtro por estatus, búsqueda, detalle, edición de importes en borrador y descarga de PDF. Falta autenticación real con usuarios/roles y extenderla al catálogo. Ver `spec.md`, "Delivered (Tasks 10/12/13)". |
| 11 | API y UI de configuración Symbio (capacidad → paradas → medidas) | Alta | En progreso | La solicitud pública ya pide personas y pisos, expone `GET /api/catalog/elevator-models/{modelId}/options` y guarda en `quote_items` la referencia a capacidad/paradas con snapshot (ver `spec.md`, "Delivered (Task-11A)"). Faltan el endpoint interno con medidas completas, el panel administrativo y capturar `price_amount`. |
| 12 | PDF de la cotización | Alta | Completada | Generado en el backend con **PDFsharp-MigraDoc 6.2.4 (MIT)** en `Infrastructure/Pdf/QuotePdfGenerator.cs` y `AltiusFontResolver.cs`. `GET /api/quotes/{id}/versions/{version}/pdf` responde `application/pdf` como descarga y no cambia el estado. Incluye partidas, personas/pisos, totales y notas; **sin kg, foso ni huida**. 6.5.0 se descartó por licencia AGPL/comercial. Ver `spec.md`, "Delivered (Tasks 10/12/13)". |
| 13 | Listado, búsqueda y paginación de cotizaciones | Media | Completada | `GET /api/quotes` con `status`, `search` (folio/cliente/correo), `page` y `pageSize` (20 por defecto, máximo 100); muestra solo la última versión de cada cotización. Consumido por `/admin/cotizaciones/`. Ver `spec.md`, "Delivered (Tasks 10/12/13)". |
| 14 | Suplementos de la tarifa Symbio (páginas 13-28 del PDF) | Media | Pendiente | Cabinas, bajotechos, suelos, espejos, pasamanos, puertas, componentes, maniobras, máquina, foso/huida reducida, doble embarque y exceso de recorrido. |
| 15 | Pruebas de integración MySQL y CI | Media | Pendiente | Ya hay pruebas de integración de CORS y de redirección HTTPS; faltan las de MySQL y el pipeline de build y tests. |
| 16 | Publicación y despliegue (hosting, HTTPS, BD de producción) | Media | En progreso | Imágenes Docker separadas (`Backend/Altius.Api/Dockerfile`, `web/Dockerfile`), `web/nginx.conf` como origen único con proxy `/api/`, `docker-compose.yml` y pruebas de redirección HTTPS. La API no publica puertos y MySQL del host se alcanza con `host.docker.internal`. Falta hosting real, TLS y base de producción. Ver `spec.md`, "Delivered (Task-16)". |






## 9. Notas y decisiones
- El frontend es una **SPA React** servida aparte por Vite en desarrollo; en producción se puede publicar en `wwwroot`.
- **Administración:** `/admin/cotizaciones/` usa un layout propio (sin header, footer ni WhatsApp públicos) y la clave temporal `AdminApiKey` en `sessionStorage` enviada como `X-Admin-Api-Key`. Un 401 limpia la clave. Sustituir por usuarios/roles en la tarea 10.
- **PDF:** se genera en el backend con **PDFsharp-MigraDoc 6.2.4 (MIT)**. No subir a 6.5+ sin licencia: esa versión es AGPL o comercial y lanza `PdfSharpLicenseException`. `AltiusFontResolver` cubre Arial/Courier en Windows y Liberation/DejaVu en Linux.
- **JSON:** los enums (p. ej. `QuoteStatus`) se serializan como texto camelCase (`draft`, `sent`, …) con `JsonStringEnumConverter` global en `Program`; el frontend usa esas claves.
- **Alcance de correo:** el envío por SMTP está fuera de alcance; la entrega al cliente es descargando el PDF.
- **Configuración por entorno:** CORS se controla con la sección `Cors:AllowedOrigins` en `appsettings.json` (vacío por defecto). El origen del frontend en dev (`http://localhost:5173`, opcional `http://127.0.0.1:5173`) se define en `appsettings.Development.json`, en la raíz del archivo (no dentro de `Logging`) o con `Cors__AllowedOrigins__N`. La política se evalúa al primer uso para incluir la configuración completa; `UseHttpsRedirection` solo aplica fuera de Development.
- **Credenciales:** la cadena de conexión solo vive en `appsettings.Development.json` (ignorado por git) o en la variable de entorno `ConnectionStrings__Altius`. Nunca en el código ni en `appsettings.json`. La API key administrativa también se configura solo por entorno (`AdminApiKey`).