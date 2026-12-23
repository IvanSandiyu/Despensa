# Despensa Teo

Sistema de gestión para Despensa Teo.

## Estructura

```
Despensa.slnx
src/
  Despensa.Domain          # Entidades y reglas, sin dependencias
  Despensa.Application     # Casos de uso, validaciones, interfaces
  Despensa.Infrastructure  # EF Core, auth, integraciones externas
  Despensa.Api             # Endpoints, middleware, inyección de dependencias
  Despensa.Web             # Frontend Angular
tests/
  Despensa.Domain.Tests
  Despensa.Application.Tests
  Despensa.Api.IntegrationTests
```

## Requisitos

- .NET SDK 10+
- SQL Server (instancia accesible en `localhost`, base `Despensa`)
- Node.js 22.12+ (para el frontend, Angular 21)
- Docker (opcional, para los tests de integración con Testcontainers)

## Configuración (secretos)

La cadena de conexión y la clave JWT **no se suben al repositorio**. Se configuran con user-secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=Despensa;User Id=sa;Password=****;TrustServerCertificate=True;" --project src/Despensa.Api
dotnet user-secrets set "Jwt:Key" "<clave de al menos 32 caracteres>" --project src/Despensa.Api
dotnet user-secrets set "Seed:AdminUsuario" "admin" --project src/Despensa.Api
dotnet user-secrets set "Seed:AdminPassword" "<contraseña de al menos 12 caracteres>" --project src/Despensa.Api
```

En producción se pueden usar variables de entorno: `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Seed__AdminUsuario`, `Seed__AdminPassword` y `AllowedHosts` (por defecto la API solo acepta `localhost` y `127.0.0.1`; agregá el dominio real en producción). `Cors:Origins` debe contener orígenes `http/https` explícitos del frontend (se rechaza `*`).

## Ejecutar

API (http://localhost:5164):

```powershell
dotnet run --project src/Despensa.Api/Despensa.Api.csproj --launch-profile http
```

Frontend (http://localhost:4200):

```powershell
cd src/Despensa.Web
npm start
```

La API aplica las migraciones de EF Core al iniciar y, en desarrollo, carga un catálogo de 18 productos de ejemplo si la tabla `Productos` está vacía (`Seed:DemoProducts` en `appsettings.Development.json`).

El usuario administrador inicial se crea únicamente si configurás `Seed:AdminUsuario` y `Seed:AdminPassword` (la contraseña debe tener al menos 12 caracteres y no puede ser la contraseña histórica por defecto). No hay credenciales fijas en el código. Si tu base local ya existía con el usuario `admin` y la contraseña por defecto anterior, configurá `Seed:AdminUsuario=admin` y una `Seed:AdminPassword` nueva para rotarla automáticamente en el próximo arranque.

El frontend toma la URL de la API desde `src/environments/environment.ts` en desarrollo (`http://localhost:5164/api`) y desde `src/environments/environment.production.ts` en producción (`/api`, mismo origen). Además, en producción se puede sobrescribir sin recompilar editando `config.js` en `dist/despensa.web/browser/config.js` (`apiUrl`). Si apuntás a otro dominio, agregá ese origen a `connect-src` en la CSP de `src/index.html` o configurá la cabecera CSP desde el servidor/proxy.

En producción la API sirve el frontend compilado desde su carpeta `wwwroot` (copiar el contenido de `src/Despensa.Web/dist/despensa.web/browser` a `src/Despensa.Api/wwwroot` antes de publicar, o dentro del publish final). Las rutas del SPA caen a `index.html` y las rutas `/api/*` desconocidas devuelven 404.

Para crear migraciones nuevas (el manifiesto de herramientas locales ya está en el repo):

```powershell
dotnet tool restore
dotnet dotnet-ef migrations add NombreMigracion --project src/Despensa.Infrastructure --startup-project src/Despensa.Api --output-dir Persistence\Migrations
```

## Módulo Productos

El front de Productos (`/admin/productos`) está conectado a la API real. También están conectados a la API: Panel (métricas), Ventas y caja, Stock, Fiado, Proveedores y Compras. Facturación electrónica sigue como módulo pendiente/demo.

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/productos?busqueda=&categoria=&soloBajoStock=&pagina=&tamanoPagina=` | Listar productos con filtros (paginado si se envían `pagina`/`tamanoPagina`) |
| GET | `/api/productos/{id}` | Obtener un producto por id |
| POST | `/api/productos` | Crear producto |
| PUT | `/api/productos/{id}` | Actualizar datos del catálogo |
| PATCH | `/api/productos/{id}/estado` | Activar o desactivar |
| POST | `/api/productos/importar-excel` | Importar lista de precios `.xlsx` (solo rol `Admin`) |
| GET | `/api/productos/exportar-excel` | Exportar catálogo a Excel (solo rol `Admin`) |

Todos los endpoints requieren la cookie de sesión. Reglas principales:

- El código de barras es opcional, pero si se informa no puede repetirse.
- Los productos no se eliminan: se desactivan para conservar el historial de ventas.
- El stock solo se define al crear el producto; editar el producto no lo modifica. Las ventas lo descuentan y las anulaciones lo reponen generando movimientos; el resto de los ajustes (entradas, salidas, mermas y conteos) se registran desde el módulo Stock.
- Los importes y cantidades usan `decimal`.
- Cada producto puede guardar proveedor, precio de costo y código de proveedor (`CodigoProveedor`).
- `UnidadesPorCaja` (opcional) indica cuántas unidades trae una caja (por ejemplo, alfajores de a 24). En la compra, toda línea de producto por unidad muestra la opción **Compra por caja**: si el producto ya tiene unidades configuradas se precargan y la marca viene activada; si no, se pueden indicar las unidades de la caja en la misma línea y quedan guardadas en el producto al registrar la compra. Se puede desmarcar para comprar unidades sueltas. Con la caja marcada, la cantidad se carga en cajas, el precio es por caja y el stock ingresa en unidades (cajas × unidades por caja). El detalle de la compra conserva cuántas cajas y cuántas unidades ingresaron.
- En la pantalla de productos se puede ordenar por precio o por stock (menor/mayor) haciendo clic en las columnas Precio o Stock.
- Al crear/editar, el campo **Ganancia %** permite calcular automáticamente el precio de venta a partir del costo (y también recalcula el % si se modifica el precio con un costo cargado). El porcentaje se guarda en el producto (`GananciaPorcentaje`) y se usa para las compras por caja.
- Al registrar una compra por caja se calcula el costo unitario (precio de la caja ÷ unidades por caja) y, si el producto tiene un margen de ganancia guardado, se actualiza su precio público por unidad. Ambos valores se pueden editar luego desde el catálogo.

### Importación y exportación de Excel

La importación acepta archivos `.xlsx` de hasta 10 MB. Se procesa una hoja por proveedor y se toma **solo la tabla principal** de cada hoja (la que empieza en la cabecera superior); las tablas laterales y las secciones inferiores con otro título se ignoran. También se omiten las filas sin precio público mayor a cero.

- El proveedor se toma del nombre de la hoja (o de una columna `Proveedor` si existe, como en el archivo exportado) y se crea si no existe.
- Se reconocen cabeceras habituales como `Producto`, `Public.`/`Publico`/`Sugerido`, `P. unit.`/`Prec.`/`P. Fina` y `N°`/`Nº`/`Nª`. Las hojas sin columna `Producto` (por ejemplo `TREGAR` o `STOCK`) infieren la columna de descripción a la izquierda del precio público.
- Los productos se agrupan por proveedor + nombre normalizado. Si ya existen se actualizan precio de venta, precio de costo y código de proveedor, conservando categoría, forma de venta, stock y stock mínimo. Si el mismo producto aparece repetido en la importación, gana la última fila.
- Si existe un único producto manual sin proveedor con el mismo nombre, se vincula a ese proveedor; si hay varios con ese nombre, se dejan intactos y se crea el producto del proveedor.
- Los productos nuevos se crean en categoría `Almacén`, forma de venta `Unidad`, stock inicial 0 y stock mínimo 3. Toda la importación se guarda en un único `SaveChanges`.
- La exportación genera `productos-YYYY-MM-DD.xlsx` con una hoja `Catálogo` (incluye proveedor) y una hoja por proveedor. El archivo puede reimportarse.

Los endpoints de importación/exportación son solo para rol `Admin`. El frontend de Productos ofrece los botones «Importar Excel» y «Exportar Excel» y muestra un resumen con filas creadas, actualizadas, vinculadas, omitidas y errores.

## Módulo Ventas y caja

El front de Ventas y caja (`/admin/ventas`) está conectado a la API real. La migración `VentasYCaja` agrega las tablas `Ventas`, `VentaLineas`, `MovimientosStock` y `MovimientosCaja`.

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/ventas?pagina=&tamanoPagina=` | Listar ventas con sus líneas (más recientes primero; paginado si se envían `pagina`/`tamanoPagina`) |
| GET | `/api/ventas/{id}` | Obtener una venta por id |
| POST | `/api/ventas` | Cobrar una venta |
| POST | `/api/ventas/{id}/anular` | Anular una venta sin eliminarla |

Todos los endpoints requieren la cookie de sesión. Al cobrar se envía `cliente` (opcional), `medioPago` (`Efectivo`, `Tarjeta`, `Transferencia` o `Fiado`) y `lineas` con `productoId` y `cantidad`.

Los listados de ventas, compras, proveedores, fiado y productos aceptan `pagina` y `tamanoPagina` como parámetros opcionales. Sin esos parámetros mantienen la respuesta como array (compatibilidad); con ellos devuelven `items`, `total`, `pagina`, `tamanoPagina` y `totalPaginas`. Los valores se normalizan (página mínima 1, tamaño entre 1 y 100).

Reglas principales:

- El precio, el nombre y el tipo de venta de cada línea se toman del producto en el momento de la venta y quedan guardados como historial; el comando del cliente nunca envía precios.
- Cada venta recibe un número correlativo (`V-000001`, `V-000002`, …) generado por la base de datos.
- Al cobrar se validan todos los productos antes de modificar stock: deben existir, estar activos, tener stock suficiente y respetar la cantidad (entero para productos por unidad, hasta 3 decimales para productos por peso).
- Una venta, el descuento de stock y los movimientos de stock (`Salida`) y caja (`Ingreso`) se guardan en un único `SaveChanges` de EF Core, dentro de una transacción atómica.
- Las ventas no se borran: se anulan cambiando su estado a `Anulada`. La anulación repone el stock con movimientos de `Entrada` y registra un `Egreso` en caja por el mismo medio de pago y monto; no se puede anular dos veces.
- Una venta fiada exige un nombre de cliente distinto de «Consumidor final». Mientras el módulo Fiado siga siendo una demostración, la venta se registra en caja con medio `Fiado` y el cliente indicado, sin generar deuda ni cuenta corriente.

## Módulo Stock

El front de Stock (`/admin/stock`) está conectado a la API real y trabaja con los movimientos persistidos en `MovimientosStock` (incluye los generados por ventas, anulaciones y compras).

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/stock/movimientos?busqueda=&tipo=&pagina=&tamanoPagina=` | Listar movimientos paginados y filtrables por producto/motivo y tipo (`Entrada`, `Salida`, `Merma` o `Conteo`) |
| GET | `/api/stock/resumen` | Totales de hoy (día local argentino): movimientos, entradas y salidas (incluye mermas) |
| POST | `/api/stock/ajustes` | Registrar un ajuste manual (solo rol `Admin`) |

Reglas principales:

- `Entrada` suma stock, `Salida` y `Merma` restan stock (validando stock suficiente) y `Conteo` fija el stock físico final (puede ser `0`). Cada ajuste guarda un movimiento con su motivo y se confirma en un único `SaveChanges`.
- El tipo `Conteo` se persiste como `Ajuste` y se muestra como `Conteo` en la API y en pantalla.
- No se permite ajustar productos inactivos y las cantidades respetan la precisión del dominio (hasta 3 decimales, máximo permitido por `Producto.CantidadMaxima`).
- El día de los resúmenes se calcula con la zona horaria de Argentina (`America/Argentina/Buenos_Aires`, UTC-3), no en UTC.

## Módulo Reportes / Panel

El Panel (`/admin`) consume métricas reales desde la API.

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/reportes/resumen` | Resumen de métricas del negocio |

Incluye: ventas de hoy/semana/mes/histórico y ticket promedio, ventas por medio de pago, serie de últimos 7 días, productos más vendidos, productos con stock bajo/sin stock, valor de inventario (venta/costo), ganancia potencial y deuda de fiado. Las sumas y agrupaciones se resuelven en SQL y los listados del resumen están acotados (`Take`), sin cargar tablas completas en memoria. "Hoy", la semana y el mes se calculan según el día local de Argentina.

## Pruebas

```powershell
dotnet test Despensa.slnx
```

- `Despensa.Domain.Tests`: reglas de `Producto`, `Venta`, `MovimientoStock` y `MovimientoCaja` con xUnit.
- `Despensa.Application.Tests`: handlers y validadores con NSubstitute (Productos, Ventas, Compra, Fiado, Stock, Reportes y paginación).
- `Despensa.Api.IntegrationTests`: endpoints con `WebApplicationFactory` + Testcontainers (SQL Server 2022). Requieren Docker activo; si Docker no está disponible se marcan como omitidos.

## Seguridad

- Autenticación por cookie `HttpOnly` + `SameSite=Lax` (el token JWT no es accesible desde JavaScript); en producción la cookie es siempre `Secure`.
- El frontend no guarda la sesión en `localStorage`: mantiene solo el estado en memoria y lo valida contra `/api/auth/me` al cargar.
- Sin credenciales fijas: el administrador inicial se crea desde `Seed:AdminUsuario` / `Seed:AdminPassword`.
- Rate limiting en login (10 intentos por minuto por IP) y verificación BCrypt con tiempo constante para usuarios inexistentes.
- Operaciones sensibles (alta/edición/baja de productos y proveedores, compras y condonación de deuda fiada) requieren rol `Admin`.
- CORS restringido a orígenes configurados (`Cors:Origins`), sin `*`; `AllowedHosts` restringido por defecto a loopback.
- Cabeceras de seguridad y HSTS/HTTPS en producción, más CSP básica en el `index.html` del frontend (para `frame-ancestors` y cabeceras completas conviene configurarlas también en el servidor/proxy que sirva el frontend).
- Contraseñas con BCrypt; paquetes .NET actualizados a versiones sin vulnerabilidades conocidas.
- `.gitignore` excluye secretos locales, `.env`, logs, bases de datos, certificados y artefactos de compilación.
