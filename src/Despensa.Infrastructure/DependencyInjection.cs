using System.Text;
using Despensa.Application.Common.Interfaces;
using Despensa.Domain.Usuarios;
using Despensa.Infrastructure.Autenticacion;
using Despensa.Infrastructure.Persistence;
using Despensa.Infrastructure.Persistence.Repositories;
using Despensa.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Despensa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var jwtOptions = new JwtOptions
        {
            Key = jwtSection["Key"] ?? string.Empty,
            Issuer = jwtSection["Issuer"] ?? string.Empty,
            Audience = jwtSection["Audience"] ?? string.Empty,
            ExpirationMinutes = int.TryParse(jwtSection["ExpirationMinutes"], out var minutes) ? minutes : 480
        };

        if (string.IsNullOrWhiteSpace(jwtOptions.Key) || Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key no está configurada o es demasiado corta (mínimo 32 caracteres). " +
                "Configurala con 'dotnet user-secrets set \"Jwt:Key\" \"...\"' o la variable de entorno Jwt__Key.");
        }

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'. " +
                "Configurala con 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"' " +
                "o la variable de entorno ConnectionStrings__DefaultConnection.");
        }

        services.Configure<JwtOptions>(options =>
        {
            options.Key = jwtOptions.Key;
            options.Issuer = jwtOptions.Issuer;
            options.Audience = jwtOptions.Audience;
            options.ExpirationMinutes = jwtOptions.ExpirationMinutes;
        });

        services.AddDbContext<DespensaDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IMovimientoStockRepository, MovimientoStockRepository>();
        services.AddScoped<IMovimientoCajaRepository, MovimientoCajaRepository>();
        services.AddScoped<IClienteFiadoRepository, ClienteFiadoRepository>();
        services.AddScoped<IMovimientoFiadoRepository, MovimientoFiadoRepository>();
        services.AddScoped<IProveedorRepository, ProveedorRepository>();
        services.AddScoped<ICompraRepository, CompraRepository>();
        services.AddScoped<IResumenNegocioRepository, ResumenNegocioRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DespensaDbContext>());
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        var key = Encoding.UTF8.GetBytes(jwtOptions.Key);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token) &&
                            context.Request.Cookies.TryGetValue(AuthCookieDefaults.CookieName, out var cookieToken))
                        {
                            context.Token = cookieToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }

    public static async Task SeedDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DespensaDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Despensa.Seed");

        try
        {
            await context.Database.MigrateAsync();

            var seedAdminUsuario = configuration["Seed:AdminUsuario"]?.Trim().ToLowerInvariant();
            var seedAdminPassword = configuration["Seed:AdminPassword"];
            var seedAdminNombre = configuration["Seed:AdminNombre"]?.Trim();

            var hayUsuarioAdminConfigurado = !string.IsNullOrWhiteSpace(seedAdminUsuario)
                || !string.IsNullOrWhiteSpace(seedAdminPassword);

            if (hayUsuarioAdminConfigurado)
            {
                if (string.IsNullOrWhiteSpace(seedAdminUsuario) || string.IsNullOrWhiteSpace(seedAdminPassword))
                {
                    throw new InvalidOperationException(
                        "Seed:AdminUsuario y Seed:AdminPassword deben configurarse juntos.");
                }

                if (seedAdminPassword.Length < 12 ||
                    string.Equals(seedAdminPassword, "Admin1234!", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Seed:AdminPassword debe tener al menos 12 caracteres y no puede ser la contraseña por defecto.");
                }

                var admin = await context.Usuarios.FirstOrDefaultAsync(x => x.Email == seedAdminUsuario);
                if (admin is null)
                {
                    admin = new Usuario(
                        Guid.NewGuid(),
                        string.IsNullOrWhiteSpace(seedAdminNombre) ? "Administrador" : seedAdminNombre,
                        seedAdminUsuario,
                        hasher.Hash(seedAdminPassword),
                        RolUsuario.Admin);

                    context.Usuarios.Add(admin);
                    await context.SaveChangesAsync();
                    logger.LogInformation("Usuario administrador inicial creado: {Usuario}.", seedAdminUsuario);
                }
                else if (hasher.Verify("Admin1234!", admin.PasswordHash))
                {
                    // Migración de bases locales que quedaron con la contraseña por defecto del seed anterior.
                    admin.ActualizarPasswordHash(hasher.Hash(seedAdminPassword));
                    await context.SaveChangesAsync();
                    logger.LogWarning(
                        "El administrador {Usuario} tenía la contraseña por defecto; se actualizó con Seed:AdminPassword.",
                        seedAdminUsuario);
                }
            }
            else
            {
                var hayAdminActivo = await context.Usuarios.AnyAsync(x => x.Rol == RolUsuario.Admin && x.Activo);
                if (!hayAdminActivo)
                {
                    logger.LogWarning(
                        "No hay usuarios administradores activos. Configurá Seed:AdminUsuario y Seed:AdminPassword para crear uno.");
                }
            }

            var administradoresActivos = await context.Usuarios
                .Where(x => x.Rol == RolUsuario.Admin && x.Activo)
                .ToListAsync();

            foreach (var admin in administradoresActivos)
            {
                if (hasher.Verify("Admin1234!", admin.PasswordHash))
                {
                    logger.LogWarning(
                        "El administrador {Usuario} sigue usando la contraseña por defecto. Configurá Seed:AdminUsuario con ese usuario y una Seed:AdminPassword nueva para rotarla.",
                        admin.Email);
                }
            }

            var seedDemoProducts = bool.TryParse(configuration["Seed:DemoProducts"], out var seed) && seed;
            if (seedDemoProducts && !await context.Productos.AnyAsync())
            {
                var productosDemo = ProductosDemoSeed.Crear();
                context.Productos.AddRange(productosDemo);
                await context.SaveChangesAsync();
                logger.LogInformation("Catálogo de productos de demostración cargado ({Cantidad} productos).", productosDemo.Count);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "No se pudo conectar/inicializar la base de datos. Verificá que SQL Server esté en ejecución y que la cadena de conexión sea correcta.");
            throw;
        }
    }
}
