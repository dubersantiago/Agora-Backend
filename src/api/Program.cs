using api.ExceptionHandling;
using api.OpenApi;
using application;
using infrastructure;
using infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

// Carga el .env (buscando hacia arriba desde el directorio actual) como variables de entorno.
// NoClobber: las variables de entorno reales tienen prioridad sobre el .env.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Agora API";
        document.Info.Version = "v1";
        return Task.CompletedTask;
    });

    // Esquema Bearer (JWT) para enviar el token desde Scalar.
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecuritySchemeTransformer>();
});
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Valida el JWT de las peticiones con los mismos JWT_* con que se emite (USR-001 D-04). Solo exigen token los
// endpoints con [Authorize] (D-05).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtSettings>((options, jwt) =>
    {
        // Conserva los nombres de los claims del token (sub, email) en lugar de mapearlos a los de .NET.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.CreateSigningKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            // Con MapInboundClaims = false el rol llega como "role", no como ClaimTypes.Role: sin esto
            // [Authorize(Roles = ...)] nunca reconocería el rol.
            RoleClaimType = JwtTokenGenerator.RoleClaim,
            // El token lo emite este mismo servidor: sin margen, vence exactamente en expiresAt.
            ClockSkew = TimeSpan.Zero,
        };
        // Usuario desactivado o sello renovado: el token deja de servir aunque no haya vencido (BE-03 D-01).
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionValidator>();
                if (!await sessions.IsValidAsync(context.Principal!, context.HttpContext.RequestAborted))
                {
                    context.Fail("La sesión ya no es válida.");
                }
            },
        };
    });
builder.Services.AddAuthorization();

// CORS: solo los orígenes de CORS_ORIGINS (separados por coma, sin barra final). Vacío = ningún origen cruzado.
var corsOrigins = (builder.Configuration["CORS_ORIGINS"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Crea el rol Admin y el usuario admin de ADMIN_* si faltan (idempotente). dotnet ef no llega hasta aquí.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync();
}

// Excepciones no controladas (GlobalExceptionHandler) y respuestas de error sin cuerpo (404 de ruta, 405)
// responden con ProblemDetails (D-12).
app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Documentación interactiva en /scalar (lee el documento de /openapi/v1.json).
    app.MapScalarApiReference(options =>
    {
        options.Title = "Agora API";
        // Bearer queda seleccionado en el panel de autenticación: basta con pegar el token del login.
        options.AddPreferredSecuritySchemes([BearerSecuritySchemeTransformer.SchemeName]);
    });
}

app.UseHttpsRedirection();

// Antes de la autenticación: el preflight OPTIONS no lleva token.
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => "App corriendo")
    .WithName("Gethealth");

app.MapControllers();

app.Run();