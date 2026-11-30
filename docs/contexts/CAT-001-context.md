# CAT-001 — Context: Administración de categorías (CRUD)

## 1. Estado general

- **ID:** CAT-001
- **Modo:** normal (incluye migración y cambio de modelo en `AgoraDbContext`: área siempre en modo normal)
- **Estado del contexto:** `IN_PROGRESS`
- **Spec / brief:** sin spec — descripción del usuario ("crear un CRUD de categorías") + respuestas del usuario del 2026-11-30
- **Área:** `src/domain`, `src/application`, `src/infrastructure` (incl. `Persistence/Migrations`), `src/api`, `tests/UnitTests`
- **Rama de trabajo:** `development`
- **Creado:** 2026-11-30
- **Última actualización:** 2026-11-30
- **Plan aprobado por el usuario:** sí (2026-11-30, bitácora fila 5)
- **Tarea activa:** T-01
- **Autorización de ejecución vigente:** T-01 (2026-11-30, bitácora fila 6)
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

### Estados

**Contexto:** `PLANNING` · `AWAITING_PLAN_APPROVAL` · `PLAN_APPROVED` · `IN_PROGRESS` · `BLOCKED` · `COMPLETED` (significados en la plantilla `sdd-planificacion/templates/context-template.md`).

**Tarea:** `PENDING` · `AUTHORIZED` · `IN_PROGRESS` · `READY_FOR_REVIEW` · `CHANGES_REQUESTED` · `APPROVED` (no autoriza la siguiente) · `BLOCKED` · `DESCOPED`.

## 2. Objetivo y alcance

### Objetivo
Exponer en la API una administración de categorías: crear, listar, obtener por id, actualizar y eliminar, persistidas en MySQL mediante EF Core y respetando la arquitectura por capas.

### Incluye
- Entidad de dominio `Category` con sus invariantes.
- Configuración EF Core, `DbSet` en `AgoraDbContext` y migración nueva que crea la tabla.
- Casos de uso en `application` (servicio + interfaz de repositorio + DTOs).
- Repositorio en `infrastructure` registrado en `DependencyInjection.cs`.
- `CategoriesController` en `src/api` (controllers, según el usuario) y su registro en `Program.cs`.
- Tests unitarios de dominio y de casos de uso.
- Peticiones de ejemplo en `src/api/api.http`.

### No incluye
- Autenticación/autorización de los endpoints (no existe aún en el proyecto).
- Jerarquía de categorías (categoría padre).
- Relación de categorías con otras entidades.
- Borrado lógico (el usuario eligió borrado físico).
- Tests de integración contra base de datos (ver D-07).

### Restricciones
- Dependencias por capas de `_config.md`: `domain` sin dependencias; acceso a datos solo en `infrastructure`.
- Esquema solo vía migración generada con `dotnet ef migrations add`; la migración se aplica únicamente a la base local de `compose.yaml`.
- `dotnet build` con 0 errores y 0 advertencias.

## 3. Fuentes consultadas

- **Brief:** descripción del usuario en chat (2026-11-30).
- **Documentos indicados con @:** ninguno.
- **Archivos del proyecto leídos:** `CLAUDE.md`, `docs/contexts/_config.md`, `compose.yaml`, `src/api/Program.cs`, `src/api/api.csproj`, `src/api/api.http`, `src/application/application.csproj`, `src/application/Class1.cs`, `src/domain/domain.csproj`, `src/domain/Class1.cs`, `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/infrastructure.csproj`, `src/infrastructure/Persistence/Migrations/*` (InitialCreate + snapshot), `tests/*/*.csproj`, `tests/*/UnitTest1.cs`.
- **Contratos e interfaces:**
  - Campos de `Category`: `Id`, `Name` (obligatorio, único), `Description` (opcional), `IsActive` → indicado por el usuario (2026-11-30).
  - Tipo de `Id`: `Guid` → indicado por el usuario.
  - DELETE = borrado físico → indicado por el usuario.
  - Estilo de endpoints: Controllers → indicado por el usuario.
  - Longitudes, fechas de auditoría, almacenamiento del Guid, paginación, validación, ruta y formato de errores → **no verificado** (no hay spec ni OpenAPI previo): convertidos en decisiones D-01 a D-06.
  - Contrato HTTP propuesto (pendiente de aprobar con D-04 y D-06):

    | Método | Ruta | Cuerpo | Respuestas |
    |---|---|---|---|
    | `GET` | `/api/categories` | — | 200 lista |
    | `GET` | `/api/categories/{id}` | — | 200 · 404 |
    | `POST` | `/api/categories` | `{ name, description?, isActive? }` (isActive por defecto `true`) | 201 + `Location` · 400 · 409 |
    | `PUT` | `/api/categories/{id}` | `{ name, description?, isActive }` | 200 · 400 · 404 · 409 |
    | `DELETE` | `/api/categories/{id}` | — | 204 · 404 |

    Respuesta de categoría: `{ id, name, description, isActive, createdAt, updatedAt }` (fechas sujetas a D-02).
- **Material de referencia:** no aplica.

## 4. Estado actual verificado

> Fuente: lectura de código. Nada se reprodujo en ejecución.

- `src/domain/Class1.cs:3` y `src/application/Class1.cs:3`: capas vacías (solo `Class1` de plantilla); no hay patrón previo de entidades, servicios ni repositorios que reutilizar.
- `src/infrastructure/Persistence/AgoraDbContext.cs:12`: ya aplica `ApplyConfigurationsFromAssembly`, así que una `IEntityTypeConfiguration<Category>` en `infrastructure` se recoge sola.
- `src/infrastructure/DependencyInjection.cs:12`: versión de MySQL fija 8.4.0 para generar migraciones sin conexión; Pomelo 9.0.0 (`infrastructure.csproj:11`).
- `src/infrastructure/Persistence/Migrations/20261130213727_InitialCreate.cs`: única migración; solo fija charset `utf8mb4`. No hay tablas.
- `compose.yaml:17-18`: collation `utf8mb4_unicode_ci` → un índice único sobre `Name` no distingue mayúsculas/minúsculas.
- `src/api/Program.cs:39`: único endpoint, `GET /health`, con minimal API. No hay `AddControllers`/`MapControllers`.
- `src/api/api.csproj:12`: `Microsoft.EntityFrameworkCore.Design` 9.0.23; herramienta global `dotnet-ef` 10.0.14 instalada.
- `tests/UnitTests/UnitTest1.cs`, `tests/IntegrationTests/UnitTest1.cs`: tests vacíos de plantilla; los proyectos de test **no referencian** ningún proyecto de `src`.

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | Longitud máxima de `Name` y `Description` | a) Name 100 / Description 500 · b) otras | a) suficiente para nombres de categoría y descripción corta a) `Name` = 100, `Description` = 500 | T-01 | `APPROVED` | 2026-11-30 | Usuario |
| D-02 | Fechas de auditoría | a) `CreatedAt` + `UpdatedAt` (UTC, `UpdatedAt` nulo hasta la primera edición) · b) ninguna | a) útil en administración y barato de añadir ahora (luego exige otra migración) | a) | T-01 | `APPROVED` | 2026-11-30 | Usuario |
| D-03 | Almacenamiento del `Guid` en MySQL | a) `char(36)` (por defecto en Pomelo) · b) `binary(16)` | a) legible en consultas y sin configuración extra | a) `char(36)` | T-02 | `APPROVED` | 2026-11-30 | Usuario |
| D-04 | Listado | a) lista completa sin paginar, filtro opcional `?isActive=` · b) paginado `page`/`pageSize` | a) las categorías suelen ser pocas | a) sin paginar, con filtro opcional `?isActive=` | T-03, T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-05 | Validación | a) invariantes en el dominio + DataAnnotations en los DTOs de request, sin librerías nuevas · b) FluentValidation | a) sin dependencias nuevas | b) FluentValidation: validadores en `application`, invocados por `CategoryService`; las invariantes del dominio (T-01) se mantienen como segunda barrera | T-03, T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-06 | Ruta y formato de errores | a) `/api/categories`, errores como ProblemDetails (RFC 9457), 409 por nombre duplicado · b) otra | a) estándar de ASP.NET Core | a) | T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-07 | Tests de integración | a) fuera de alcance: tests unitarios + prueba manual · b) `WebApplicationFactory` + Testcontainers MySQL · c) `WebApplicationFactory` + EF InMemory | a) b) añade Docker a los tests y paquetes; c) no valida el índice único | a) fuera de alcance | — | `APPROVED` | 2026-11-30 | Usuario |

Estados de decisión: `PENDING` · `APPROVED` · `REJECTED` · `SUPERSEDED`.

## 6. Plan de tareas

### T-01 — Entidad de dominio `Category`
- **Estado:** `READY_FOR_REVIEW`
- **Objetivo:** modelar la categoría con sus invariantes.
- **Alcance:** clase `Category` (Id `Guid` generado en el dominio, `Name`, `Description?`, `IsActive`, fechas según D-02) con fábrica `Create(...)` y métodos `Update(...)`/`Activate()`/`Deactivate()`; `Name` obligatorio, recortado y con longitud máxima (D-01); `Description` vacía se guarda como `null`. Eliminar `src/domain/Class1.cs`. Referencia de `tests/UnitTests` a `domain` y tests de la entidad.
- **Archivos previstos:** `src/domain/Categories/Category.cs` (nuevo), `src/domain/Class1.cs` (eliminar), `tests/UnitTests/UnitTests.csproj`, `tests/UnitTests/Domain/CategoryTests.cs` (nuevo).
- **Dependencias:** ninguna
- **Decisiones requeridas:** D-01, D-02
- **Criterios de aceptación:**
  - [x] Crear con nombre vacío/espacios o más largo que el máximo lanza excepción de dominio.
  - [x] El nombre se guarda recortado; una descripción en blanco queda `null`.
  - [x] `Update` cambia los datos y, si D-02 = a, fija `UpdatedAt`.
  - [x] `domain` sigue sin referencias a otros proyectos ni paquetes.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes` (falla preexistente en `Program.cs`, ver `_config.md`)
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~CategoryTests"`
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Hecho:** entidad `Category` (`domain.Categories`) con `Id` `Guid` generado en `Create`, `Name` (obligatorio, recortado, máx. 100), `Description` (opcional, recortada, en blanco → `null`, máx. 500), `IsActive` (por defecto `true`), `CreatedAt` UTC y `UpdatedAt` UTC nulo hasta la primera edición (D-01, D-02). Métodos `Create(name, description, isActive = true)`, `Update(name, description)` (valida ambos campos antes de asignar: si falla, la entidad no cambia), `Activate()`/`Deactivate()` (solo fijan `UpdatedAt` si el estado cambia). Constructor privado sin parámetros y setters privados para EF Core (T-02). Las invariantes lanzan `DomainException`. 22 tests unitarios.
  - **Archivos:**
    - Creados: `src/domain/Categories/Category.cs`, `src/domain/Common/DomainException.cs`, `tests/UnitTests/Domain/CategoryTests.cs`
    - Modificados: `tests/UnitTests/UnitTests.csproj` (`ProjectReference` a `domain`)
    - Eliminados: `src/domain/Class1.cs` (confirmado por el usuario, fila 6)
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Nombre vacío/espacios/`null` o > 100 lanza excepción | `Create_WithBlankName_Throws` (3 casos), `Create_WithNameLongerThanMax_Throws`, `Update_WithBlankName_ThrowsAndKeepsState`, `Update_WithNameLongerThanMax_ThrowsAndKeepsState` | `PASS` |
    | Nombre recortado; descripción en blanco → `null` | `Create_TrimsNameAndDescription`, `Create_WithBlankDescription_StoresNull` (3 casos), `Create_WithNameAtMaxAfterTrim_Succeeds` | `PASS` |
    | `Update` cambia datos y fija `UpdatedAt` | `Update_ChangesDataAndSetsUpdatedAt` y tests de `Activate`/`Deactivate` | `PASS` |
    | `domain` sin referencias | `src/domain/domain.csproj` sin cambios (sin `ProjectReference` ni `PackageReference`); confirmado por el revisor | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 2; solo `Program.cs(39,28)` y `(42,11)` `error WHITESPACE` (preexistente, `_config.md`); ningún archivo de T-01 | `NOT_RUN` (falla preexistente conocida) |
    | `dotnet test Agora.slnx --filter "FullyQualifiedName~CategoryTests"` | exit 0; UnitTests 22/22 (IntegrationTests sin tests que coincidan) | `PASS` |
    | Revisor genérico | 0 críticos, 3 menores (ver desvíos) | `PASS` |
  - **Limitaciones / desvíos:**
    - Ajuste menor: `src/domain/Common/DomainException.cs` no estaba en "Archivos previstos"; se creó para la "excepción de dominio" que piden los criterios (fila 7).
    - Revisor, menor (corregido): `Update_WithNameLongerThanMax_Throws` no comprobaba que el estado se conserve → renombrado a `Update_WithNameLongerThanMax_ThrowsAndKeepsState` con los asserts de estado.
    - Revisor, menor (para T-02, no se cambia T-01): `DateTime` con `Kind = Utc` solo en memoria; Pomelo lee `datetime(6)` como `Unspecified`. Anotado en §7 Riesgos.
  - **Commit:** pendiente.

### T-02 — Persistencia y migración `AddCategories` (zona sensible)
- **Estado:** `PENDING`
- **Objetivo:** crear la tabla `Categories`.
- **Alcance:** `CategoryConfiguration : IEntityTypeConfiguration<Category>` (clave, longitudes, `IsRequired`, índice único sobre `Name`, tipo de Guid según D-03); `DbSet<Category> Categories` en `AgoraDbContext`; migración generada con `dotnet ef migrations add AddCategories --project src/infrastructure --startup-project src/api --output-dir Persistence/Migrations`. Aplicarla **solo** a la base local (`docker compose up -d` + `dotnet ef database update`).
- **Archivos previstos:** `src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs` (nuevo), `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/Persistence/Migrations/<timestamp>_AddCategories.cs` + `.Designer.cs` (nuevos, generados), `AgoraDbContextModelSnapshot.cs` (regenerado).
- **Dependencias:** T-01
- **Decisiones requeridas:** D-03
- **Criterios de aceptación:**
  - [ ] La migración la genera `dotnet ef`, no se escribe a mano.
  - [ ] El SQL generado crea `Categories` con las columnas, longitudes y el índice único esperados, y `Down` la elimina.
  - [ ] La migración se aplica sin errores sobre la base local.
- **Verificaciones requeridas:**
  - [ ] `dotnet build Agora.slnx`
  - [ ] `dotnet format Agora.slnx --verify-no-changes`
  - [ ] `dotnet ef migrations script InitialCreate AddCategories --project src/infrastructure --startup-project src/api` → revisar el SQL y adjuntarlo al resultado
  - [ ] `dotnet ef database update` sobre la base local (el usuario puede preferir ejecutarlo él)
  - [ ] Revisor genérico de `sdd-verificacion`
- **Resultado:** pendiente.

### T-03 — Casos de uso en `application`
- **Estado:** `PENDING`
- **Objetivo:** lógica de crear, listar, obtener, actualizar y eliminar, independiente de EF.
- **Alcance:** `ICategoryRepository` (contrato de persistencia), `ICategoryService` + `CategoryService`, DTOs (`CreateCategoryRequest`, `UpdateCategoryRequest`, `CategoryResponse` con mapeo manual `FromEntity`, sin AutoMapper), resultado con errores tipados (no encontrada, nombre duplicado, validación con el detalle por campo); validadores FluentValidation `CreateCategoryRequestValidator` y `UpdateCategoryRequestValidator` (D-05) que `CategoryService` ejecuta antes de tocar el repositorio; comprobación de nombre duplicado antes de guardar; registro `AddApplication()` (servicio + `AddValidatorsFromAssembly`). Sin `FluentValidation.AspNetCore` (validación automática en MVC, en desuso). Eliminar `src/application/Class1.cs`. Tests unitarios del servicio con un repositorio falso en memoria (sin librerías de mocks) y de los validadores.
- **Archivos previstos:** `src/application/Categories/*.cs` (nuevos), `src/application/DependencyInjection.cs` (nuevo), `src/application/application.csproj` (paquetes `FluentValidation` y `FluentValidation.DependencyInjectionExtensions`, versión estable vigente al instalar, se registra en el resultado), `src/application/Class1.cs` (eliminar), `tests/UnitTests/UnitTests.csproj`, `tests/UnitTests/Application/CategoryServiceTests.cs` y `CategoryValidatorsTests.cs` (nuevos).
- **Dependencias:** T-01
- **Decisiones requeridas:** D-04, D-05
- **Criterios de aceptación:**
  - [ ] Crear con un nombre ya existente devuelve error de duplicado (sin distinguir mayúsculas).
  - [ ] Obtener/actualizar/eliminar un id inexistente devuelve "no encontrada".
  - [ ] Actualizar con el mismo nombre de la propia categoría no cuenta como duplicado.
  - [ ] Listar devuelve todas las categorías o solo las activas/inactivas si se pasa `isActive` (D-04).
  - [ ] Un request inválido (nombre vacío, longitudes de D-01) devuelve error de validación con los campos afectados y no llama al repositorio.
- **Verificaciones requeridas:**
  - [ ] `dotnet build Agora.slnx`
  - [ ] `dotnet format Agora.slnx --verify-no-changes`
  - [ ] `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` (incluye regresión de `CategoryTests`)
  - [ ] Revisor genérico de `sdd-verificacion`
- **Resultado:** pendiente.

### T-04 — Repositorio EF Core
- **Estado:** `PENDING`
- **Objetivo:** implementar `ICategoryRepository` sobre `AgoraDbContext`.
- **Alcance:** `CategoryRepository` (consultas de lectura con `AsNoTracking`, existencia de nombre, alta, guardado, borrado); traducir la violación del índice único (carrera entre dos altas) a error de duplicado; registro en `AddInfrastructure`.
- **Archivos previstos:** `src/infrastructure/Persistence/Repositories/CategoryRepository.cs` (nuevo), `src/infrastructure/DependencyInjection.cs`.
- **Dependencias:** T-02, T-03
- **Decisiones requeridas:** ninguna
- **Criterios de aceptación:**
  - [ ] El repositorio queda registrado como scoped.
  - [ ] Ninguna clase fuera de `infrastructure` usa `AgoraDbContext`.
- **Verificaciones requeridas:**
  - [ ] `dotnet build Agora.slnx`
  - [ ] `dotnet format Agora.slnx --verify-no-changes`
  - [ ] `dotnet test Agora.slnx` (regresión)
  - [ ] Revisor genérico de `sdd-verificacion`
  - [ ] Sin test automático propio (D-07 = a): se cubre con la prueba manual de T-05.
- **Resultado:** pendiente.

### T-05 — `CategoriesController` y registro en la API
- **Estado:** `PENDING`
- **Objetivo:** exponer el CRUD por HTTP.
- **Alcance:** `CategoriesController` (`[ApiController]`, ruta según D-06) con los 5 endpoints del contrato de §3; mapeo de errores del servicio a 400 (`ValidationProblem` con los errores de FluentValidation por campo)/404/409 con ProblemDetails; `GET` acepta `?isActive=` opcional (D-04); `AddControllers()`, `AddProblemDetails()`, `AddApplication()` y `MapControllers()` en `Program.cs`; peticiones de ejemplo en `api.http`.
- **Archivos previstos:** `src/api/Controllers/CategoriesController.cs` (nuevo), `src/api/Program.cs`, `src/api/api.http`.
- **Dependencias:** T-04
- **Decisiones requeridas:** D-04, D-05, D-06
- **Criterios de aceptación:**
  - [ ] Los 5 endpoints aparecen en `/openapi/v1.json` y en `/scalar`.
  - [ ] Códigos de estado según la tabla de §3.
  - [ ] `GET /health` sigue respondiendo.
- **Verificaciones requeridas:**
  - [ ] `dotnet build Agora.slnx`
  - [ ] `dotnet format Agora.slnx --verify-no-changes`
  - [ ] `dotnet test Agora.slnx` (regresión)
  - [ ] Prueba manual (agente o usuario): `docker compose up -d` → `dotnet run --project src/api` → ejecutar el flujo completo de `api.http` (crear, duplicado → 409, listar, obtener, actualizar, id inexistente → 404, eliminar → 204) y `GET /health`
  - [ ] Revisor genérico de `sdd-verificacion`
- **Resultado:** pendiente.

## 7. Impacto y riesgos

- **Tipo de cambio:** aditivo (nueva tabla, nuevos endpoints); el esquema cambia con una migración.
- **Archivos que NO cambian:** `compose.yaml`, `.env.example` (no hay variables nuevas), `20261130213727_InitialCreate*.cs`, `tests/IntegrationTests/**` (salvo que D-07 cambie), `GetConnectionString` de `DependencyInjection.cs`.
- **Tests que pueden fallar:** ninguno existente (los actuales están vacíos).
- **Dependencias externas afectadas:** ninguna; no hay otros consumidores de la API.
- **Riesgos:**
  - `dotnet-ef` 10.0.14 frente a `EF Core Design` 9.0.23 / Pomelo 9.0.0 → si la herramienta falla al generar, registrar `BLOCKED` y proponer instalar un `dotnet-ef` 9.x como herramienta local, sin cambiar las versiones del proyecto.
  - Generar la migración arranca `AddInfrastructure`, que exige las variables `MYSQL_*` (`DependencyInjection.cs:40-42`) → necesita el `.env` local (ya se usó para `InitialCreate`).
  - Índice único sobre `Name` sin distinguir mayúsculas por la collation → coherente con la regla de duplicado de T-03; si la base se creara con otra collation, cambiaría el comportamiento.
  - Tocar `Program.cs` en T-05 → `dotnet format` corregirá de paso la falla de formato preexistente de las líneas 39 y 42 (ajuste menor; se registrará).
  - (Revisor T-01) `CreatedAt`/`UpdatedAt` son `DateTime` UTC solo en memoria: Pomelo/MySqlConnector las rehidrata con `Kind = Unspecified` y la API las serializaría sin `Z`. Opción para T-02: `ValueConverter` en `CategoryConfiguration` con `DateTime.SpecifyKind(v, DateTimeKind.Utc)` al leer. Decidir al iniciar T-02.
- **Observaciones fuera de alcance (no tocar sin pedirlo):**
  - `src/api/api.http:3` todavía apunta a `/weatherforecast/`, que no existe. T-05 solo añade peticiones; borrar esa línea requiere tu confirmación.
  - `tests/*/UnitTest1.cs` son tests vacíos de plantilla.

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-11-30 | — | `PLANNING` | Contexto creado a partir de la descripción del usuario. Respuestas del usuario: campos Name + Description + IsActive, borrado físico, Id `Guid`, Controllers. | `docs/contexts/CAT-001-context.md` | Lectura de los archivos de §3; `dotnet tool list -g` (dotnet-ef 10.0.14); `dotnet --version` (10.0.113) | Agente | — |
| 2 | 2026-11-30 | — | `DECISION` | Respuesta del usuario: "1) 100 2) a 3) a 4) sin paginado, con filtro activo 5) Fluent 6) a 7) a". D-02, D-03, D-04 (a), D-05 (b, FluentValidation), D-06, D-07 → `APPROVED`. D-01: `Name` = 100; longitud de `Description` sin confirmar → sigue `PENDING`. | `docs/contexts/CAT-001-context.md` §5 | — | Usuario | — |
| 3 | 2026-11-30 | T-03, T-05 | `PLANNING` | Plan ajustado por D-05 = b (aún sin aprobar): T-03 añade validadores FluentValidation, paquetes `FluentValidation` + `FluentValidation.DependencyInjectionExtensions` en `application` y tests de validadores; T-05 devuelve `ValidationProblem` por campo y acepta `?isActive=`. Mapeo DTO manual (sin AutoMapper). | `docs/contexts/CAT-001-context.md` §6 | — | Agente | — |
| 4 | 2026-11-30 | — | `DECISION` | Usuario: "description 500". D-01 → `APPROVED` (`Name` 100, `Description` 500). No quedan decisiones `PENDING`. | `docs/contexts/CAT-001-context.md` §5 | — | Usuario | — |
| 5 | 2026-11-30 | — | `PLAN_APPROVED` | Usuario: "apruebo el plan" (plan con los ajustes de las filas 2-4). Ninguna tarea autorizada. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 6 | 2026-11-30 | T-01 | `TASK_AUTHORIZED` | Usuario: "empecemos con T-01". Comprobaciones previas OK (plan aprobado, sin dependencias, D-01 y D-02 `APPROVED`, ninguna otra tarea abierta). Usuario confirma borrar `src/domain/Class1.cs`. T-01 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 7 | 2026-11-30 | T-01 | `SCOPE_CHANGE` | Menor: nuevo `src/domain/Common/DomainException.cs` (fuera de "Archivos previstos") para la excepción de dominio de los criterios. No cambia objetivo ni decisiones. | `src/domain/Common/DomainException.cs` | — | Agente | — |
| 8 | 2026-11-30 | T-01 | `IMPLEMENTATION` | Entidad `Category` + `DomainException` + 22 tests; referencia de `UnitTests` a `domain`; `Class1.cs` eliminado. Tras el revisor: test de `Update` con nombre largo ahora comprueba que el estado se conserva. Riesgo de `DateTimeKind` anotado en §7 para T-02. | `src/domain/Categories/Category.cs`, `src/domain/Common/DomainException.cs`, `src/domain/Class1.cs` (eliminado), `tests/UnitTests/UnitTests.csproj`, `tests/UnitTests/Domain/CategoryTests.cs` | — | Agente | — |
| 9 | 2026-11-30 | T-01 | `VERIFICATION` | `dotnet build Agora.slnx` → exit 0, 0 advertencias/0 errores (`PASS`) · `dotnet format Agora.slnx --verify-no-changes` → exit 2, solo `Program.cs(39,28)`/`(42,11)` preexistentes (`NOT_RUN`) · `dotnet test Agora.slnx --filter "FullyQualifiedName~CategoryTests"` → 22/22 (`PASS`) · revisor genérico → 0 críticos, 3 menores (1 corregido, 1 registrado como ajuste, 1 riesgo de T-02) | — | ver Resultado de T-01 | Agente | — |
| 10 | 2026-11-30 | T-01 | `READY_FOR_REVIEW` | T-01 entregada para revisión del usuario. | `docs/contexts/CAT-001-context.md` | — | Agente | — |

## 9. Cierre

El contexto pasa a `COMPLETED` solo si se cumplen todas las condiciones:

- [ ] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario.
- [ ] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`.
- [ ] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx`.
- [ ] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora.
- [ ] La bitácora está al día.

**Excepciones aceptadas:** ninguna

**Commits:**

| Commit | Tareas |
|---|---|
| — | — |
