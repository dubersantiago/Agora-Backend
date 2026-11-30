# Agora-Backend

API en ASP.NET Core (.NET 10) con arquitectura por capas:

- `src/api` — host web, endpoints, OpenAPI (`/openapi/v1.json`) y Scalar (`/scalar`) en Development.
- `src/application` — casos de uso.
- `src/domain` — entidades y reglas de dominio.
- `src/infrastructure` — EF Core + MySQL (Pomelo), `AgoraDbContext`, migraciones en `Persistence/Migrations/`.
- `tests/UnitTests`, `tests/IntegrationTests` — xUnit.

Comandos: `dotnet build Agora.slnx` · `dotnet test Agora.slnx` · base de datos local con `docker compose up -d` (variables en `.env`, ver `.env.example`).

## Flujo de trabajo
Este proyecto usa dos metodologías. Elige una por solicitud, nunca las dos a la vez:

- **Por defecto, usa la skill `odd`** (Organic Driven Development) en toda solicitud. Configuración en `docs/odd/config.md`; documentos de feature en `docs/odd/tasks/`.
- **Usa la skill `sdd` solo si invoco `/sdd`** o si lo pido de forma explícita ("hazlo con SDD"). Mientras dure ese trabajo, `odd` no aplica: sigue el flujo de `sdd` (contexto en `docs/contexts/`, una tarea a la vez, commits míos).
- Si hay un contexto SDD abierto (`docs/contexts/*-context.md` sin cerrar) y retomo ese trabajo, continúa con `sdd`.
- Zonas sensibles: usa siempre `sdd`.
  - Migraciones y esquema de base de datos: `src/infrastructure/Persistence/Migrations/**`, cambios de modelo en `src/infrastructure/Persistence/AgoraDbContext.cs`.
  - Autenticación y autorización (cuando exista): `src/**/Auth/**`, configuración de JWT/Identity, políticas y permisos.
