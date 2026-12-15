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
- Node.js 22+ (para el frontend)
- Docker (opcional, para los tests de integración con Testcontainers)

## Configuración (secretos)

La cadena de conexión y la clave JWT **no se suben al repositorio**. Se configuran con user-secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=Despensa;User Id=sa;Password=****;TrustServerCertificate=True;" --project src/Despensa.Api
dotnet user-secrets set "Jwt:Key" "<clave de al menos 32 caracteres>" --project src/Despensa.Api
```

En producción se pueden usar variables de entorno: `ConnectionStrings__DefaultConnection` y `Jwt__Key`.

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

La API aplica las migraciones de EF Core al iniciar, genera el usuario inicial `admin` / `Admin1234!` (cambiar en producción) y, en desarrollo, carga un catálogo de 18 productos de ejemplo si la tabla `Productos` está vacía (`Seed:DemoProducts` en `appsettings.Development.json`).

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

- Autenticación por cookie `HttpOnly` + `SameSite=Lax` (el token JWT no es accesible desde JavaScript).
- Rate limiting en login (10 intentos por minuto por IP).
- CORS restringido a orígenes configurados (`Cors:Origins`).
- Cabeceras de seguridad y HSTS/HTTPS en producción.
- Contraseñas con BCrypt.
