using application;
using infrastructure;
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
});
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Documentación interactiva en /scalar (lee el documento de /openapi/v1.json).
    app.MapScalarApiReference(options =>
    {
        options.Title = "Agora API";
    });
}

app.UseHttpsRedirection();

app.MapGet("/health", () => "App corriendo")
    .WithName("Gethealth");

app.MapControllers();

app.Run();