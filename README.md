# Despensa

Sistema de gestión de despensa.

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

Para crear migraciones nuevas (el manifiesto de herramientas locales ya está en el repo):

```powershell
dotnet tool restore
dotnet dotnet-ef migrations add NombreMigracion --project src/Despensa.Infrastructure --startup-project src/Despensa.Api --output-dir Persistence\Migrations
```

## Módulo Productos

El front de Productos (`/admin/productos`) está conectado a la API real; junto con Ventas y caja son los únicos módulos conectados al backend. El resto de los paneles sigue usando datos de demostración.

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/productos?busqueda=&categoria=&soloBajoStock=` | Listar productos con filtros |
| GET | `/api/productos/{id}` | Obtener un producto por id |
| POST | `/api/productos` | Crear producto |
| PUT | `/api/productos/{id}` | Actualizar datos del catálogo |
| PATCH | `/api/productos/{id}/estado` | Activar o desactivar |

Todos los endpoints requieren la cookie de sesión. Reglas principales:

- El código de barras es opcional, pero si se informa no puede repetirse.
- Los productos no se eliminan: se desactivan para conservar el historial de ventas.
- El stock solo se define al crear el producto; editar el producto no lo modifica. Las ventas lo descuentan y las anulaciones lo reponen generando movimientos; el resto de los ajustes se hará desde el módulo Stock.
- Los importes y cantidades usan `decimal`.

## Módulo Ventas y caja

El front de Ventas y caja (`/admin/ventas`) está conectado a la API real. La migración `VentasYCaja` agrega las tablas `Ventas`, `VentaLineas`, `MovimientosStock` y `MovimientosCaja`.

| Método | Ruta | Caso de uso |
|---|---|---|
| GET | `/api/ventas` | Listar ventas con sus líneas (más recientes primero) |
| GET | `/api/ventas/{id}` | Obtener una venta por id |
| POST | `/api/ventas` | Cobrar una venta |
| POST | `/api/ventas/{id}/anular` | Anular una venta sin eliminarla |

Todos los endpoints requieren la cookie de sesión. Al cobrar se envía `cliente` (opcional), `medioPago` (`Efectivo`, `Tarjeta`, `Transferencia` o `Fiado`) y `lineas` con `productoId` y `cantidad`.

Reglas principales:

- El precio, el nombre y el tipo de venta de cada línea se toman del producto en el momento de la venta y quedan guardados como historial; el comando del cliente nunca envía precios.
- Cada venta recibe un número correlativo (`V-000001`, `V-000002`, …) generado por la base de datos.
- Al cobrar se validan todos los productos antes de modificar stock: deben existir, estar activos, tener stock suficiente y respetar la cantidad (entero para productos por unidad, hasta 3 decimales para productos por peso).
- Una venta, el descuento de stock y los movimientos de stock (`Salida`) y caja (`Ingreso`) se guardan en un único `SaveChanges` de EF Core, dentro de una transacción atómica.
- Las ventas no se borran: se anulan cambiando su estado a `Anulada`. La anulación repone el stock con movimientos de `Entrada` y registra un `Egreso` en caja por el mismo medio de pago y monto; no se puede anular dos veces.
- Una venta fiada exige un nombre de cliente distinto de «Consumidor final». Mientras el módulo Fiado siga siendo una demostración, la venta se registra en caja con medio `Fiado` y el cliente indicado, sin generar deuda ni cuenta corriente.

## Pruebas

```powershell
dotnet test Despensa.slnx
```

- `Despensa.Domain.Tests`: reglas de `Producto`, `Venta`, `MovimientoStock` y `MovimientoCaja` con xUnit.
- `Despensa.Application.Tests`: handlers y validadores con NSubstitute (Productos, Ventas y caja).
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
