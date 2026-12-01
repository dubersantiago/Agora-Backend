# Configuración del flujo de trabajo — Agora-Backend

## Documentos de referencia

| Archivo | Cuándo consultarlo |
|---|---|
| `CLAUDE.md` | Siempre: arquitectura por capas, comandos, zonas sensibles |
| `.env.example` | Antes de agregar o cambiar variables de entorno |
| `compose.yaml` | Antes de tocar la base de datos local (MySQL 8.4) |

## Git

- **Rama base:** `origin/development` — la usa `/sdd limpiar`.
- **Archivos sensibles del working tree** (avisar que no entren en el commit de la tarea): `.env`, `src/api/appsettings.Development.json`, `src/api/Properties/launchSettings.json`
- **Rutas de `docs/` ignoradas por git** (se listan a mano al auditar): ninguna

## Planificación

- **Áreas siempre en modo normal:** migraciones y esquema de base de datos (`src/infrastructure/Persistence/Migrations/**`, modelo en `AgoraDbContext`); autenticación y autorización (`src/**/Auth/**`, JWT/Identity, políticas).
- **Fuente de los contratos e interfaces:** la spec o lo que indique el usuario, contrastada con el OpenAPI que genera la API (`/openapi/v1.json` en Development; endpoints en `src/api`). Lo que no esté en ninguna de las dos queda "no verificado".
- **Material de referencia:** no aplica
- **Recetas de exploración** (comandos para mapear el área afectada):

```bash
find src/<capa> -name "*.cs" -not -path "*/bin/*" -not -path "*/obj/*" | sort
grep -rn "<símbolo>" src tests --include="*.cs"
grep -rn "Map\(Get\|Post\|Put\|Patch\|Delete\)" src/api --include="*.cs"   # endpoints
ls src/infrastructure/Persistence/Migrations/                               # historial de migraciones
```

- **Reglas de arquitectura que el plan debe respetar:**
  - Dependencias por capas: `api` → `application`, `infrastructure`; `infrastructure` → `application`, `domain`; `application` → `domain`; `domain` no depende de nadie.
  - Acceso a datos solo desde `infrastructure` (EF Core / `AgoraDbContext`); los servicios se registran en `DependencyInjection.cs`.
  - Cambios de esquema siempre con migración de EF Core generada (`dotnet ef migrations add`), nunca editando la base a mano; no aplicar migraciones en entornos compartidos sin autorización.
  - Variables de configuración nuevas se documentan en `.env.example`.
  - Interfaces de repositorio en `domain/<Agregado>/`; las implementa `infrastructure`.
  - `application/<Agregado>/` separado por carpetas: `Commands/`, `UseCases/`, `Validators/`, `Dtos/`.
  - Un caso de uso = una clase concreta con un solo método `ExecuteAsync`. Commands solo para escrituras con cuerpo (crear/actualizar); lecturas y borrado reciben parámetros simples. Los requests HTTP viven en `src/api` y el controller los convierte en commands. Sin servicios con varios métodos.

## Implementación

- **Skills técnicas a cargar en `sdd-ejecucion`:** ninguna

## Verificación

- **Por tarea con cambios:**

```bash
dotnet build Agora.slnx                                   # compilación (0 errores, 0 advertencias)
dotnet format Agora.slnx --verify-no-changes              # formato
dotnet test Agora.slnx --filter "FullyQualifiedName~<Clase>"   # tests afectados
```

- **Buscar tests afectados:** `grep -rln "<Clase o símbolo>" tests --include="*.cs"`
- **Verificación global de cierre:** `dotnet build Agora.slnx && dotnet test Agora.slnx`
- **Fallas preexistentes conocidas** (build y tests en verde al 2026-11-30):
  - `dotnet format Agora.slnx --verify-no-changes` → `src/api/Program.cs(39,28)` y `(42,11)`: `error WHITESPACE` → espacios en `MapGet("/health", () =>"App corriendo")` y en `app.Run();`. Registrar `NOT_RUN`/preexistente hasta que se corrija con `dotnet format Agora.slnx`.
- **Pruebas manuales:** `docker compose up -d` (MySQL) → `dotnet run --project src/api` → `GET /health`, documentación en `/scalar` (requests de ejemplo en `src/api/api.http`)

### Revisores (subagentes de solo lectura)

Sin revisores propios por ahora: `sdd-verificacion` usa su revisor genérico.
