using application.Users;
using domain.Audit;
using domain.Categories;
using domain.Products;
using infrastructure.Identity;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace infrastructure;

public static class DependencyInjection
{
    // Versión del servidor fija para no necesitar conexión al generar migraciones.
    private static readonly MySqlServerVersion ServerVersion = new(new Version(8, 4, 0));

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = GetConnectionString(configuration);

        services.AddDbContext<AgoraDbContext>(options =>
            options.UseMySql(connectionString, ServerVersion));

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();

        // Identity sin cookies ni UI: la API autentica con JWT (USR-001). Política de contraseña por defecto,
        // email único y sin bloqueo por intentos fallidos (D-03).
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // UserName = email: sin restricción de caracteres para no rechazar emails válidos como o'brien@…
                // o josé@…; el formato lo valida application (D-06).
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Lockout.AllowedForNewUsers = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AgoraDbContext>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>();

        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<AdminSeeder>();
        services.AddScoped<SessionValidator>();

        // Se lee aquí para que la app falle al iniciar si faltan las variables JWT_* (igual que las MYSQL_*).
        services.AddSingleton(JwtSettings.FromConfiguration(configuration));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

        return services;
    }

    /// <summary>
    /// Usa ConnectionStrings:DefaultConnection si está definida; si no, la arma
    /// con las variables MYSQL_* (las mismas del .env que usa compose.yaml).
    /// </summary>
    private static string GetConnectionString(IConfiguration configuration)
    {
        var explicitConnectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(explicitConnectionString))
        {
            return explicitConnectionString;
        }

        var builder = new MySqlConnectionStringBuilder
        {
            Server = configuration["MYSQL_HOST"] ?? "localhost",
            Port = uint.TryParse(configuration["MYSQL_PORT"], out var port) ? port : 3306,
            Database = Required(configuration, "MYSQL_DATABASE"),
            UserID = Required(configuration, "MYSQL_USER"),
            Password = Required(configuration, "MYSQL_PASSWORD"),
        };

        return builder.ConnectionString;
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Falta la variable de configuración '{key}'. Revisa tu archivo .env (ver .env.example).");
}
