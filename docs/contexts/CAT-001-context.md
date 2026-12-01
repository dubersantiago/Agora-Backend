# CAT-001 — Context: Administración de categorías (CRUD)

## 1. Estado general

- **ID:** CAT-001
- **Modo:** normal (incluye migración y cambio de modelo en `AgoraDbContext`: área siempre en modo normal)
- **Estado del contexto:** `COMPLETED` (2026-12-01, bitácora fila 96)
- **Spec / brief:** sin spec — descripción del usuario ("crear un CRUD de categorías") + respuestas del usuario del 2026-11-30
- **Área:** `src/domain`, `src/application`, `src/infrastructure` (incl. `Persistence/Migrations`), `src/api`, `tests/UnitTests`
- **Rama de trabajo:** `development`
- **Creado:** 2026-11-30
- **Última actualización:** 2026-12-01
- **Plan aprobado por el usuario:** sí para T-01 a T-05 (2026-11-30, bitácora fila 5; plan ajustado: filas 25 y 48); ampliación T-06 a T-09: sí (2026-12-01, fila 56)
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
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
- Interfaz de repositorio en `domain` y casos de uso en `application` (un caso de uso por operación con `ExecuteAsync`, commands, validadores, DTO de respuesta).
- Repositorio en `infrastructure` registrado en `DependencyInjection.cs`.
- `CategoriesController` en `src/api` (controllers, según el usuario) y su registro en `Program.cs`.
- Tests unitarios de dominio y de casos de uso.
- Peticiones de ejemplo en `src/api/api.http`.
- Ampliación (fila 54, aprobada en la fila 56; reducida en la fila 83): manejo global de excepciones con ProblemDetails (T-06), claves de errores de FluentValidation en camelCase (T-07) y concurrencia simple en Update/Delete (T-09). T-08 (OpenAPI) descartada.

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
    | `POST` | `/api/categories` | `{ name, description? }` (siempre se crea activa; antes `isActive?`, cambiado por D-11) | 201 + `Location` · 400 · 409 |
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
| D-05 | Validación | a) invariantes en el dominio + DataAnnotations en los DTOs de request, sin librerías nuevas · b) FluentValidation | a) sin dependencias nuevas | b) FluentValidation: validadores en `application`, invocados por `CategoryService`; las invariantes del dominio (T-01) se mantienen como segunda barrera | T-03, T-05 | `SUPERSEDED` (por D-10, fila 25) | 2026-11-30 | Usuario |
| D-06 | Ruta y formato de errores | a) `/api/categories`, errores como ProblemDetails (RFC 9457), 409 por nombre duplicado · b) otra | a) estándar de ASP.NET Core | a) | T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-07 | Tests de integración | a) fuera de alcance: tests unitarios + prueba manual · b) `WebApplicationFactory` + Testcontainers MySQL · c) `WebApplicationFactory` + EF InMemory | a) b) añade Docker a los tests y paquetes; c) no valida el índice único | a) fuera de alcance | — | `APPROVED` | 2026-11-30 | Usuario |
| D-08 | Fechas UTC al leer de MySQL (Pomelo devuelve `Kind = Unspecified`) | a) `ValueConverter` en `CategoryConfiguration` con `DateTime.SpecifyKind(v, DateTimeKind.Utc)` al leer · b) no resolverlo ahora | a) no cambia tipo de columna ni SQL; queda en T-02 | a) | T-02 | `APPROVED` | 2026-11-30 | Usuario |
| D-09 | Regla de nombre duplicado frente a acentos (`Name` quedó en `utf8mb4_0900_ai_ci`, verificado en fila 18) | a) aceptar: duplicado = mismo nombre sin distinguir mayúsculas ni acentos · b) distinguir acentos (collation `_as_ci` + migración nueva, replanificar) | a) coincide con lo que ya aplica la base, sin cambios de esquema | a) | T-03, T-04 | `APPROVED` | 2026-11-30 | Usuario |
| D-10 | Arquitectura de `application` (reemplaza a D-05 en quién valida) | a) servicio `CategoryService` con varios métodos · b) interfaz de repositorio en `domain`; un caso de uso por operación (clase concreta, un solo `ExecuteAsync`); carpetas por tipo `Commands/`, `UseCases/`, `Validators/`, `Dtos/`; commands solo para Create/Update, Get/List/Delete con parámetros simples; requests HTTP en `src/api` convertidos en commands; FluentValidation sobre los commands, invocado por cada caso de uso; invariantes del dominio como segunda barrera | b) pedida por el usuario | b) | T-03, T-04, T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-11 | `isActive` al crear (fila 45) | a) solo quitarlo del request HTTP · b) quitarlo del request y de `CreateCategoryCommand` · c) b + quitar el parámetro `isActive` de `Category.Create` | b) contrato limpio sin tocar el dominio | c) toda categoría nace activa; se quita de API, application y dominio | T-05 (retoca código de T-01 y T-03) | `APPROVED` | 2026-11-30 | Usuario |

| D-12 | Manejo de excepciones no controladas (fila 54) | a) `UseExceptionHandler()` + `UseStatusCodePages()` de ASP.NET Core con `AddProblemDetails` · b) `IExceptionHandler` propio (`GlobalExceptionHandler` en `src/api`) que registra la excepción y responde 500 ProblemDetails genérico, + `UseStatusCodePages()` | b) punto único para traducir excepciones conocidas (lo puede usar T-09) sin exponer detalles internos | b) | T-06 | `APPROVED` | 2026-12-01 | Usuario |
| D-13 | Claves de `errors` en los 400 (fila 54) | a) camelCase solo en los errores de FluentValidation (en `ToModelState` del controller) · b) a + normalizar los errores de binding de MVC (`$.isActive` → `isActive`) con `InvalidModelStateResponseFactory` · c) `PropertyNameResolver` global de FluentValidation en `application` | b) un único formato de claves para el cliente; c acopla `application` a la convención JSON | b) | T-07 | `SUPERSEDED` por D-16 (fila 83) | 2026-12-01 | Usuario |
| D-14 | Campos obligatorios en OpenAPI (fila 54) | a) transformador de esquema en `AddOpenApi` + atributo marcador en los requests: `required` y no nullable solo en el documento, runtime sin cambios · b) campos no nullable con `[Required]`/`required`: MVC/System.Text.Json rechazan antes que FluentValidation (otros mensajes y claves; deshace el diseño de T-05) · c) dejarlo así | a) corrige la documentación sin cambiar el comportamiento | a) | T-08 | `REJECTED` (fila 83: T-08 descartada) | 2026-12-01 | Usuario |
| D-15 | Concurrencia entre `GetByIdAsync` y `SaveChangesAsync` (§7, filas 36 y 54) | a) el repositorio traduce `DbUpdateConcurrencyException` a una excepción de dominio y Update/Delete responden 404 · b) a + concurrencia optimista (columna de versión con migración, `version`/ETag en el contrato, 409/412 al editar con versión vieja) · c) traducirla en el handler de T-06 a 409 genérico · d) aceptarla (500 ProblemDetails tras T-06) | a) cierra el 500 sin migración ni cambio de contrato; b como trabajo aparte si habrá edición simultánea | a) | T-09 | `APPROVED` | 2026-12-01 | Usuario |
| D-16 | Claves de `errors` en los 400 (reemplaza a D-13, fila 83) | a) solo los errores de FluentValidation en camelCase, con una línea en `ToModelState` del controller; los de binding de MVC quedan como `$.campo` · b) mantener `ValidationProblemResponseFactory` · c) revertir a PascalCase | a) mínimo suficiente; el usuario considera b sobreingeniería | a) | T-07 | `APPROVED` | 2026-12-01 | Usuario |

Estados de decisión: `PENDING` · `APPROVED` · `REJECTED` · `SUPERSEDED`.

## 6. Plan de tareas

### T-01 — Entidad de dominio `Category`
- **Estado:** `APPROVED` (2026-11-30, bitácora fila 11)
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
  - **Commit:** `76a9bb2` (bitácora fila 12).

### T-02 — Persistencia y migración `AddCategories` (zona sensible)
- **Estado:** `APPROVED` (2026-11-30, bitácora fila 19)
- **Objetivo:** crear la tabla `Categories`.
- **Alcance:** `CategoryConfiguration : IEntityTypeConfiguration<Category>` (clave, longitudes, `IsRequired`, índice único sobre `Name`, tipo de Guid según D-03); `DbSet<Category> Categories` en `AgoraDbContext`; migración generada con `dotnet ef migrations add AddCategories --project src/infrastructure --startup-project src/api --output-dir Persistence/Migrations`. Aplicarla **solo** a la base local (`docker compose up -d` + `dotnet ef database update`).
- **Archivos previstos:** `src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs` (nuevo), `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/Persistence/Migrations/<timestamp>_AddCategories.cs` + `.Designer.cs` (nuevos, generados), `AgoraDbContextModelSnapshot.cs` (regenerado).
- **Dependencias:** T-01
- **Decisiones requeridas:** D-03, D-08
- **Criterios de aceptación:**
  - [x] La migración la genera `dotnet ef`, no se escribe a mano.
  - [x] El SQL generado crea `Categories` con las columnas, longitudes y el índice único esperados, y `Down` la elimina.
  - [x] La migración se aplica sin errores sobre la base local. — usuario (fila 18).
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet ef migrations script InitialCreate AddCategories --project src/infrastructure --startup-project src/api` → revisar el SQL y adjuntarlo al resultado
  - [x] `dotnet ef database update` sobre la base local — la ejecuta el usuario (bitácora fila 14; resultado fila 18)
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Hecho:** `CategoryConfiguration` (tabla `Categories`, clave `Id` con `ValueGeneratedNever`, `Name` requerido 100, `Description` 500 opcional, `IsActive` requerido, índice único `IX_Categories_Name`, `ValueConverter` que marca `CreatedAt`/`UpdatedAt` como UTC al leer según D-08); `DbSet<Category> Categories` en `AgoraDbContext`; migración `20261130234443_AddCategories` generada con `dotnet ef migrations add` (sin ediciones manuales). Migración **no aplicada** (la aplica el usuario).
  - **Archivos:**
    - Creados: `src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs`, `src/infrastructure/Persistence/Migrations/20261130234443_AddCategories.cs`, `src/infrastructure/Persistence/Migrations/20261130234443_AddCategories.Designer.cs`
    - Modificados: `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/Persistence/Migrations/AgoraDbContextModelSnapshot.cs`
  - **SQL** (`dotnet ef migrations script InitialCreate AddCategories`):

    ```sql
    START TRANSACTION;
    CREATE TABLE `Categories` (
        `Id` char(36) COLLATE ascii_general_ci NOT NULL,
        `Name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `Description` varchar(500) CHARACTER SET utf8mb4 NULL,
        `IsActive` tinyint(1) NOT NULL,
        `CreatedAt` datetime(6) NOT NULL,
        `UpdatedAt` datetime(6) NULL,
        CONSTRAINT `PK_Categories` PRIMARY KEY (`Id`)
    ) CHARACTER SET=utf8mb4;

    CREATE UNIQUE INDEX `IX_Categories_Name` ON `Categories` (`Name`);

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261130234443_AddCategories', '9.0.23');

    COMMIT;
    ```

    `Down`: `DropTable("Categories")`.
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Migración generada por `dotnet ef` | `dotnet ef migrations add AddCategories ...` → exit 0, "Done." | `PASS` |
    | SQL con columnas, longitudes, índice único; `Down` elimina | script SQL de arriba + lectura de `Up`/`Down`; revisor confirma migración, Designer y snapshot coherentes | `PASS` |
    | Migración aplicada sin errores en la base local | usuario: "apliqué la migración, salió bien"; agente: `dotnet ef migrations list` y `__EFMigrationsHistory` incluyen `20261130234443_AddCategories` (fila 18) | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 2; solo `Program.cs(39,28)` y `(42,11)` (preexistente, `_config.md`); 0 errores en otros archivos | `NOT_RUN` (falla preexistente conocida) |
    | `dotnet test Agora.slnx` (regresión) | UnitTests 23/23, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos, 1 menor (comentario de collation, corregido) | `PASS` |
  - **Limitaciones / desvíos:**
    - Ajuste menor (D-08, fila 14): `ValueConverter` UTC en `CategoryConfiguration`; no cambia el esquema (el snapshot no registra converters). Lectura real con `Kind = Utc` no verificada en ejecución.
    - Revisor, menor (corregido): el comentario del índice afirmaba collation `utf8mb4_unicode_ci`. El SQL declara `CHARACTER SET utf8mb4` sin `COLLATE`, así que MySQL usa la collation por defecto del charset (probablemente `utf8mb4_0900_ai_ci`, no verificado). Comentario corregido.
    - Observación para el usuario (no es un error de T-02): con una collation `_ai_ci` el índice único tampoco distingue acentos ("Electronica" choca con "Electrónica"). Ninguna decisión lo cubre. Comprobar tras aplicar: `SHOW FULL COLUMNS FROM Categories;`.
    - Corrección de §4: la herramienta global `dotnet-ef` instalada es 9.0.11, no 10.0.14 (`dotnet tool list -g`). Generó la migración sin error (solo aviso de versión menor que el runtime 9.0.23).
  - **Commit:** `6303970` (bitácora fila 27).

### T-03 — Casos de uso en `application`
- **Estado:** `APPROVED` (2026-11-30, bitácora fila 32)
- **Objetivo:** lógica de crear, listar, obtener, actualizar y eliminar, independiente de EF.
- **Alcance (ajustado por D-10, fila 25):**
  - `domain/Categories/`: `ICategoryRepository` (`ListAsync(bool? isActive)`, `GetByIdAsync`, `NameExistsAsync(name, excludeId)`, `Add`, `Remove`, `SaveChangesAsync`) y `CategoryNameConflictException` (la lanza el repositorio al chocar con el índice único).
  - `application/Categories/Commands/`: `CreateCategoryCommand(Name, Description, IsActive?)`, `UpdateCategoryCommand(Id, Name, Description, IsActive?)`.
  - `application/Categories/UseCases/`: `CreateCategoryUseCase`, `UpdateCategoryUseCase`, `DeleteCategoryUseCase` (`Guid id`), `GetCategoryByIdUseCase` (`Guid id`), `ListCategoriesUseCase` (`bool? isActive`); clases concretas con un solo `ExecuteAsync`, que validan su command antes de tocar el repositorio y comprueban el nombre duplicado antes de guardar.
  - `application/Categories/Validators/`: `CreateCategoryCommandValidator`, `UpdateCategoryCommandValidator` (FluentValidation).
  - `application/Categories/Dtos/`: `CategoryResponse` con mapeo manual `FromEntity` (sin AutoMapper).
  - `application/Common/Result.cs`: resultado con errores tipados (validación con detalle por campo, no encontrada, conflicto).
  - `AddApplication()`: los 5 casos de uso como scoped + `AddValidatorsFromAssembly`. Sin `FluentValidation.AspNetCore`.
  - Eliminar `src/application/Class1.cs`. Tests unitarios por caso de uso con repositorio falso en memoria (sin librerías de mocks) y de los validadores.
  - Se descarta lo escrito antes del ajuste (`CategoryService`, `ICategoryService`, `*Request` en `application`, `ICategoryRepository` y la excepción en `application`).
- **Archivos previstos:** `src/domain/Categories/ICategoryRepository.cs`, `src/domain/Categories/CategoryNameConflictException.cs` (nuevos), `src/application/Categories/{Commands,UseCases,Validators,Dtos}/*.cs` (nuevos), `src/application/Common/Result.cs` (nuevo), `src/application/DependencyInjection.cs` (nuevo), `src/application/application.csproj` (paquetes `FluentValidation` y `FluentValidation.DependencyInjectionExtensions` 12.2.0), `src/application/Class1.cs` (eliminar), `tests/UnitTests/UnitTests.csproj`, `tests/UnitTests/Application/*.cs` (nuevos).
- **Dependencias:** T-01
- **Decisiones requeridas:** D-04, D-09, D-10
- **Criterios de aceptación:**
  - [x] Crear con un nombre ya existente devuelve error de duplicado (sin distinguir mayúsculas).
  - [x] Obtener/actualizar/eliminar un id inexistente devuelve "no encontrada".
  - [x] Actualizar con el mismo nombre de la propia categoría no cuenta como duplicado.
  - [x] Listar devuelve todas las categorías o solo las activas/inactivas si se pasa `isActive` (D-04).
  - [x] Un command inválido (nombre vacío, longitudes de D-01) devuelve error de validación con los campos afectados y no llama al repositorio.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` (incluye regresión de `CategoryTests`)
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Hecho:** contrato `ICategoryRepository` y `CategoryNameConflictException` en `domain/Categories/`; en `application/Categories/`: commands `CreateCategoryCommand`/`UpdateCategoryCommand`, 5 casos de uso con un solo `ExecuteAsync` (`CreateCategoryUseCase`, `UpdateCategoryUseCase`, `DeleteCategoryUseCase(Guid)`, `GetCategoryByIdUseCase(Guid)`, `ListCategoriesUseCase(bool?)`), validadores FluentValidation sobre los commands (reglas compartidas en `CategoryRules`), `CategoryResponse.FromEntity`; `Result`/`Result<T>` con `Error` tipado (validación por campo, no encontrada, conflicto); `AddApplication()` (5 casos de uso scoped + validadores). Crear/actualizar validan antes de tocar el repositorio, comprueban el duplicado antes de guardar y traducen `CategoryNameConflictException` a conflicto. FluentValidation y FluentValidation.DependencyInjectionExtensions **12.2.0**. `AddApplication()` aún no se llama desde la API (T-05).
  - **Archivos:**
    - Creados: `src/domain/Categories/ICategoryRepository.cs`, `src/domain/Categories/CategoryNameConflictException.cs`, `src/application/Categories/Commands/{CreateCategoryCommand,UpdateCategoryCommand}.cs`, `src/application/Categories/UseCases/{CreateCategoryUseCase,UpdateCategoryUseCase,DeleteCategoryUseCase,GetCategoryByIdUseCase,ListCategoriesUseCase,CategoryErrors}.cs`, `src/application/Categories/Validators/{CreateCategoryCommandValidator,UpdateCategoryCommandValidator,CategoryRules}.cs`, `src/application/Categories/Dtos/CategoryResponse.cs`, `src/application/Common/{Result,ValidationResultExtensions}.cs`, `src/application/DependencyInjection.cs`, `tests/UnitTests/Application/{FakeCategoryRepository,CategoryValidatorsTests,CreateCategoryUseCaseTests,UpdateCategoryUseCaseTests,DeleteCategoryUseCaseTests,GetCategoryByIdUseCaseTests,ListCategoriesUseCaseTests}.cs`
    - Modificados: `src/application/application.csproj`, `tests/UnitTests/UnitTests.csproj` (referencia a `application`)
    - Eliminados: `src/application/Class1.cs`
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Duplicado sin distinguir mayúsculas (y acentos, D-09) | `CreateCategoryUseCaseTests.ExistingName_ReturnsConflict` (`LIBROS`, `  libros `, `Líbros`), `SaveHitsUniqueIndex_ReturnsConflict`; `UpdateCategoryUseCaseTests.NameOfAnotherCategory_ReturnsConflictAndKeepsData` | `PASS` (con repositorio falso; comportamiento real en MySQL depende de T-04) |
    | Id inexistente → no encontrada | `MissingCategory_ReturnsNotFound` en Get, Update y Delete | `PASS` |
    | Nombre propio en Update no es duplicado | `UpdateCategoryUseCaseTests.OwnName_IsNotDuplicate` (`Libros`, `LIBROS`) | `PASS` |
    | Listar con y sin `isActive` | `ListCategoriesUseCaseTests` (3 casos) | `PASS` |
    | Command inválido → validación por campo sin llamar al repositorio | `InvalidCommand_ReturnsValidationErrorsWithoutCallingRepository` (Create, Update; `Calls == 0`) + `CategoryValidatorsTests` (19 casos) | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | solo `Program.cs(39,28)` y `(42,11)` (preexistente, `_config.md`); 0 errores en otros archivos | `NOT_RUN` (falla preexistente conocida) |
    | `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` | UnitTests 56/56 (el filtro no incluye `ListCategories*`) | `PASS` |
    | `dotnet test Agora.slnx` (suite completa) | UnitTests 60/60, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos, 3 menores (1 corregido, 1 registrado, 1 preexistente) | `PASS` |
  - **Limitaciones / desvíos:**
    - Rediseño a mitad de tarea (filas 22-26): se descartó el `CategoryService` inicial.
    - Ajuste menor: `src/application/Common/ValidationResultExtensions.cs` no estaba en "Archivos previstos" (solo `Result.cs`); convierte `ValidationResult` en `Error` y lo usan Create y Update (fila 28).
    - Fallas encontradas y corregidas durante la tarea: `Name` null lanzaba `NullReferenceException` en la regla de longitud (lo detectó un test; regla tolerante a null); `Cascade(CascadeMode.Stop)` no compila sobre `IRuleBuilder<T, string>` (eliminado).
    - Revisor, menor (corregido): `GetByIdAsync` lo usan Update/Delete para modificar y guardar; si T-04 lo implementa con `AsNoTracking`, la actualización respondería 200 sin guardar. Documentado en el `<summary>` de `ICategoryRepository.GetByIdAsync` y anotado en §7 para T-04.
    - Revisor, preexistente: `dotnet format` falla por `src/api/Program.cs` (ya en `_config.md`); no se toca en T-03.
    - El filtro `FullyQualifiedName~Category` no incluye `ListCategoriesUseCaseTests` (dice "Categories"); se cubrió con la suite completa.
  - **Commit:** `0d2c8aa` (bitácora fila 33).

### T-04 — Repositorio EF Core
- **Estado:** `APPROVED` (2026-11-30, bitácora fila 39)
- **Objetivo:** implementar `domain.Categories.ICategoryRepository` sobre `AgoraDbContext`.
- **Alcance:** `CategoryRepository` (consultas de lectura con `AsNoTracking`, existencia de nombre, alta, guardado, borrado); traducir la violación del índice único (carrera entre dos altas) a `CategoryNameConflictException` (`domain`, D-10); registro en `AddInfrastructure`.
- **Archivos previstos:** `src/infrastructure/Persistence/Repositories/CategoryRepository.cs` (nuevo), `src/infrastructure/DependencyInjection.cs`.
- **Dependencias:** T-02, T-03
- **Decisiones requeridas:** ninguna
- **Criterios de aceptación:**
  - [x] El repositorio queda registrado como scoped.
  - [x] Ninguna clase fuera de `infrastructure` usa `AgoraDbContext`.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx` (regresión)
  - [x] Revisor genérico de `sdd-verificacion`
  - [ ] Sin test automático propio (D-07 = a): se cubre con la prueba manual de T-05.
- **Resultado:**
  - **Hecho:** `CategoryRepository` implementa `domain.Categories.ICategoryRepository`: `ListAsync` (`AsNoTracking`, filtro `isActive`, orden por `Name`), `GetByIdAsync` (con seguimiento, como exige el contrato), `NameExistsAsync` (`AsNoTracking`; compara en MySQL con la collation de la columna, D-09; `excludeId` opcional), `Add`, `Remove`, `SaveChangesAsync` (traduce `DbUpdateException` con `MySqlException` `DuplicateKeyEntry` (1062) a `CategoryNameConflictException`). Registrado scoped en `AddInfrastructure`.
  - **Archivos:**
    - Creados: `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`
    - Modificados: `src/infrastructure/DependencyInjection.cs` (registro + `using`)
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Registro scoped | `DependencyInjection.cs`: `AddScoped<ICategoryRepository, CategoryRepository>()`; confirmado por el revisor | `PASS` |
    | `AgoraDbContext` solo en `infrastructure` | `grep -rln "AgoraDbContext" src tests` → solo archivos de `src/infrastructure/` | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | solo `Program.cs(39,28)` y `(42,11)` (preexistente, `_config.md`) | `NOT_RUN` (falla preexistente conocida) |
    | `dotnet test Agora.slnx` | UnitTests 60/60, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos, 1 menor (hueco de contrato, fuera de alcance) | `PASS` |
    | Comportamiento contra MySQL (SQL de `NameExistsAsync`, error 1062 → conflicto) | sin test automático (D-07) | `NOT_RUN` (se cubre en la prueba manual de T-05) |
  - **Limitaciones / desvíos:**
    - Ajuste menor: `ListAsync` ordena por `Name` (el plan no fijaba orden; da un listado determinista) (fila 35).
    - Revisor, fuera de alcance: si la fila se borra o cambia entre `GetByIdAsync` y `SaveChangesAsync`, EF lanza `DbUpdateConcurrencyException`, que no se traduce y daría 500 en lugar de 404. El contrato no cubre el caso. Anotado en §7; decidir en T-05 o aparte.
  - **Commit:** `a8bb07e` (bitácora fila 53; commit compartido con T-05).

### T-05 — `CategoriesController` y registro en la API
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 52)
- **Objetivo:** exponer el CRUD por HTTP.
- **Alcance (ampliado por D-11, fila 48):** sin `isActive` en la creación: `CreateCategoryRequest(Name, Description)`, `CreateCategoryCommand(Name, Description)`, `Category.Create(name, description)` siempre activa; tests de T-01 y T-03 ajustados (los que creaban inactivas usan `Create` + `Deactivate`).
- **Alcance original:** requests HTTP `CreateCategoryRequest`/`UpdateCategoryRequest` en `src/api/Contracts/Categories/` que el controller convierte en commands (el `id` de la ruta va al `UpdateCategoryCommand`) (D-10); `CategoriesController` (`[ApiController]`, ruta según D-06) que inyecta los 5 casos de uso, con los 5 endpoints del contrato de §3; mapeo de errores de los casos de uso a 400 (`ValidationProblem` con los errores de FluentValidation por campo)/404/409 con ProblemDetails; `GET` acepta `?isActive=` opcional (D-04); `AddControllers()`, `AddProblemDetails()`, `AddApplication()` y `MapControllers()` en `Program.cs`; peticiones de ejemplo en `api.http`.
- **Archivos previstos:** `src/api/Controllers/CategoriesController.cs`, `src/api/Contracts/Categories/CreateCategoryRequest.cs`, `UpdateCategoryRequest.cs` (nuevos), `src/api/Program.cs`, `src/api/api.http`.
- **Dependencias:** T-04
- **Decisiones requeridas:** D-04, D-06, D-10
- **Criterios de aceptación:**
  - [x] Los 5 endpoints aparecen en `/openapi/v1.json` y en `/scalar`.
  - [x] Códigos de estado según la tabla de §3.
  - [x] `GET /health` sigue respondiendo.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx` (regresión)
  - [x] Prueba manual (agente o usuario): `docker compose up -d` → `dotnet run --project src/api` → ejecutar el flujo completo de `api.http` (crear, duplicado → 409, listar, obtener, actualizar, id inexistente → 404, eliminar → 204) y `GET /health`
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Corrección D-11 (segunda entrega, filas 45-51):** la creación ya no recibe `isActive`: `CreateCategoryRequest(Name, Description)`, `CreateCategoryCommand(Name, Description)`, `Category.Create(name, description)` siempre activa. Un `"isActive"` en el cuerpo del `POST` se ignora (System.Text.Json ignora propiedades desconocidas). Tests: eliminados `Create_Inactive_SetsIsActiveFalse`, `IsActiveFalse_CreatesInactive` y `Create_IsActiveIsOptional` (3 casos) → 55 tests; los que necesitaban una categoría inactiva usan `Create` + `Deactivate`; `Activate_WhenInactive_SetsActiveAndUpdatedAt` y `Deactivate_WhenAlreadyInactive_DoesNotChangeUpdatedAt` esperan a que avance el reloj para seguir siendo deterministas. Los Resultados de T-01 y T-03 (historial) mencionan el `isActive` anterior; rige D-11.
  - **Hecho (primera entrega):** requests `CreateCategoryRequest`/`UpdateCategoryRequest` en `src/api/Contracts/Categories/` (`Name` e `IsActive` nullable para que la ausencia la reporte FluentValidation y no la validación implícita de MVC; el controller pasa `Name ?? string.Empty`). `CategoriesController` (`[ApiController]`, `api/categories`, `{id:guid}`) con los 5 endpoints, que convierte los requests en commands (el `id` de la ruta va a `UpdateCategoryCommand`) y traduce `Error` → 400 `ValidationProblem` (vía `ModelState`, para que `ProblemDetailsFactory` añada `type` y `traceId`) / 404 / 409 con ProblemDetails; `ProducesResponseType` por endpoint. `Program.cs`: `AddControllers()`, `AddProblemDetails()`, `AddApplication()`, `MapControllers()`. `api.http`: flujo completo de categorías + `/health`.
  - **Archivos:**
    - Creados: `src/api/Controllers/CategoriesController.cs`, `src/api/Contracts/Categories/CreateCategoryRequest.cs`, `src/api/Contracts/Categories/UpdateCategoryRequest.cs`
    - Modificados: `src/api/Program.cs`, `src/api/api.http`
    - Modificados por D-11 (código de T-01/T-03): `src/domain/Categories/Category.cs`, `src/application/Categories/Commands/CreateCategoryCommand.cs`, `src/application/Categories/UseCases/CreateCategoryUseCase.cs`, `tests/UnitTests/Domain/CategoryTests.cs`, `tests/UnitTests/Application/{CreateCategoryUseCaseTests,CategoryValidatorsTests,UpdateCategoryUseCaseTests,ListCategoriesUseCaseTests}.cs`
  - **Verificaciones (segunda entrega, D-11):**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Creación sin `isActive`, nace activa | `POST {"name":"Libros"}` → 201 `isActive: true`; `POST {"name":"Música","isActive":false}` → 201 `isActive: true`; schema OpenAPI `CreateCategoryRequest` = `name`, `description`; `PUT` con `isActive: false` sigue desactivando (200) | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 0 | `PASS` |
    | `dotnet test Agora.slnx` | UnitTests 55/55 (60 − 5 casos de "crear inactiva"), IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos; 2 menores en tests (corregidos), 1 desfase del historial de T-01/T-03 (anotado), 1 preexistente (sin tests de API) | `PASS` |

  - **Verificaciones (primera entrega):**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | 5 endpoints en OpenAPI y Scalar | `GET /openapi/v1.json` → `/api/categories` (GET 200; POST 201/400/409) y `/api/categories/{id}` (GET 200/404; PUT 200/400/404/409; DELETE 204/404); `GET /scalar/` → 200 | `PASS` |
    | Códigos según §3 | Prueba manual con `curl` contra MySQL local: POST 201 + `Location`; duplicado (`LÍBROS`, `MUSICA`) 409; nombre en blanco, sin `name`, > 100 → 400 `application/problem+json` con `errors.Name`; PUT sin `isActive` → 400 `errors.IsActive`; GET lista / `?isActive=true|false` 200 filtrado; GET por id 200; PUT 200 (mismo nombre en mayúsculas no es duplicado; nombre de otra → 409); id inexistente en GET/PUT/DELETE → 404; DELETE 204 y GET posterior 404 | `PASS` |
    | `GET /health` | 200 `App corriendo` | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 0 (la falla preexistente de `Program.cs` quedó corregida, §7) | `PASS` |
    | `dotnet test Agora.slnx` | UnitTests 60/60, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos, 3 menores (ver desvíos; ninguno aplicado) | `PASS` |
    | (T-04) Comportamiento real contra MySQL | 20 POST concurrentes con el mismo nombre → 1×201, 19×409, 0 excepciones no controladas (19 choques con el índice único, error 1062, traducidos a conflicto); fechas leídas de la base con `Z` (D-08); `NameExistsAsync` ignora mayúsculas y acentos (D-09) | `PASS` |
  - **Limitaciones / desvíos:**
    - Ajuste menor previsto en §7: `Program.cs` líneas de `MapGet("/health", ...)` y `app.Run();` con el espaciado corregido; `dotnet format` ya pasa (fila 41).
    - Corregido durante la prueba manual: con `[Produces("application/json")]` en la clase, los errores salían como `application/json` y el 400 de FluentValidation sin `type`/`traceId`. Se quitó el atributo (los content types quedan en cada `ProducesResponseType`) y el 400 pasa por `ModelState`.
    - Id que no es Guid (`/api/categories/abc`) → 404 sin cuerpo (no coincide la restricción de ruta).
    - EF registra cada choque con el índice único como `fail:` en el log (`Microsoft.EntityFrameworkCore.Update[10000]`, `Database.Command[20102]`), aunque la API responde 409.
    - Revisor, menor (sin aplicar, decisión del usuario): sin `UseExceptionHandler()`/`UseStatusCodePages()`, un 500 (p. ej. la concurrencia de §7) o un 404 de ruta no devuelven ProblemDetails.
    - Revisor, menor (sin aplicar, decisión de contrato): las claves de `errors` salen en PascalCase (`Name`, `IsActive`) mientras el JSON usa camelCase; los errores de binding de MVC usan `$.campo`.
    - Revisor, menor (sin aplicar): al ser nullable en los requests, `name` (y `isActive` en PUT) aparecen como opcionales en `/openapi/v1.json`, aunque §3 los define obligatorios.
    - Datos de prueba borrados al terminar (`GET /api/categories` → `[]`).
    - D-11: que el `POST` ignore `"isActive"` solo lo respalda la prueba manual (no hay tests de API, D-07).
    - Incidente en la prueba manual de D-11: una instancia anterior de la API seguía en el puerto 5050 y respondió la primera ronda con el código viejo; se cerró y se repitió la prueba con la build nueva (resultados de arriba).
  - **Commit:** `a8bb07e` (bitácora fila 53; commit compartido con T-04).

### T-06 — Manejo global de excepciones con ProblemDetails
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 70)
- **Objetivo:** que toda excepción no controlada y los errores sin cuerpo (404 de ruta, 405) respondan `application/problem+json`, sin exponer detalles internos. Hallazgo del revisor de T-05; prioridad del usuario.
- **Ajustes:** traduce además `DomainException` a 400 con el mensaje del dominio (filas 61-62); comentario en `DomainException` sobre su mensaje visible al cliente (fila 66).
- **Alcance (según D-12 = b):** `GlobalExceptionHandler : IExceptionHandler` que registra la excepción en el log y escribe un 500 ProblemDetails genérico vía `IProblemDetailsService`; `AddExceptionHandler<GlobalExceptionHandler>()`, `UseExceptionHandler()` y `UseStatusCodePages()` en `Program.cs`. Con D-12 = a: sin clase propia.
- **Archivos previstos:** `src/api/ExceptionHandling/GlobalExceptionHandler.cs` (nuevo, solo con b), `src/api/Program.cs`.
- **Dependencias:** T-05
- **Decisiones requeridas:** D-12
- **Criterios de aceptación:**
  - [x] Una excepción no controlada responde 500 `application/problem+json` con `title`, `status` y `traceId`, sin mensaje interno ni stack trace.
  - [x] `GET /api/categories/abc` → 404 ProblemDetails; un método no soportado (p. ej. `PATCH /api/categories`) → 405 ProblemDetails.
  - [x] Los 400/404/409 actuales de los casos de uso no cambian; `GET /health` sigue respondiendo 200.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx` (regresión)
  - [x] Prueba manual: `dotnet run --project src/api`; provocar un 500 deteniendo MySQL (`docker compose stop`; en este equipo `podman stop agora-mysql`) y llamando a `GET /api/categories`; luego levantarlo de nuevo y probar 404 de ruta, 405 y el flujo de `api.http`
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Hecho:** `GlobalExceptionHandler : IExceptionHandler` en `src/api/ExceptionHandling/`: `DomainException` → 400 ProblemDetails con `detail` = mensaje de la invariante y log `Warning`; cualquier otra excepción → 500 ProblemDetails genérico (sin mensaje ni traza) y log `Error` con método y ruta (sin query string). Devuelve siempre `true` para que el middleware no duplique el log. `Program.cs`: `AddExceptionHandler<GlobalExceptionHandler>()`, `UseExceptionHandler()` y `UseStatusCodePages()` (404 de ruta y 405 con ProblemDetails). `DomainException` documenta que su mensaje llega al cliente.
  - **Archivos:**
    - Creados: `src/api/ExceptionHandling/GlobalExceptionHandler.cs`
    - Modificados: `src/api/Program.cs`, `src/domain/Common/DomainException.cs` (solo comentario)
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | 500 ProblemDetails sin detalles internos | `GET /api/categories` con tabla inexistente y con MySQL detenido → 500 `application/problem+json` con `type`, `title`, `status`, `traceId`; log una vez por petición (handler 1, middleware 0); `Accept: text/html` → 500 sin cuerpo, log una vez | `PASS` |
    | `DomainException` → 400 | Arnés temporal en el scratchpad (no queda en el repo; por HTTP es inalcanzable porque los validadores cubren las mismas reglas): 400 `problem+json` con `detail`; `InvalidOperationException("secreto interno")` → 500 sin el mensaje | `PASS` |
    | 404 de ruta / 405 | `GET /api/categories/abc`, `GET /api/nada` → 404 `problem+json`; `PATCH /api/categories` → 405 `problem+json` | `PASS` |
    | 400/404/409 sin cambios, `/health` | Flujo de `api.http` contra MySQL: POST 201, duplicado `LÍBROS` 409, sin `name` 400, lista/filtro 200, GET 200, PUT 200, PUT sin `isActive` 400, id inexistente 404, DELETE 204, DELETE repetido 404; `/health` 200 | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 0 | `PASS` |
    | `dotnet test Agora.slnx` | UnitTests 55/55, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico (2 pasadas) | 0 críticos; 1 menor corregido (log duplicado sin JSON); 2 menores: 400 de dominio sin `errors` (otra actividad, fila 66) y `DomainException` sin documentar (corregido, fila 66) | `PASS` |
  - **Limitaciones / desvíos:**
    - En .NET 10 `ExceptionHandlerMiddleware` no registra la excepción si un `IExceptionHandler` la maneja: el log va en el handler (verificado en ejecución).
    - `[LoggerMessage]` reemplazado por `logger.LogError`/`LogWarning`: el servidor de C# del IDE no ejecutaba el generador (fila 64).
    - El 400 de `DomainException` es `ProblemDetails` con `detail`, sin `errors` por campo (forma aprobada en la fila 61; uniformarlo queda para otra actividad).
    - Sin tests automáticos del handler (no hay tests de API, D-07).
    - La base local había perdido la migración `AddCategories`; la aplicó el usuario.
    - Sin aplicar: reescritura de legibilidad con `if (exception is DomainException)` propuesta al usuario, sin respuesta.
  - **Commit:** `8740d6e` (bitácora fila 71); el comentario de `DomainException.cs` (fila 66) entró en `9e999c9` (fila 94).

### T-07 — Claves de errores de validación en camelCase
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 87)
- **Objetivo:** que las claves de `errors` en los 400 sigan la convención camelCase del JSON (`name`, no `Name`). Cambia el contrato de errores de §3.
- **Alcance vigente (D-16 = a, fila 83):** en `ToModelState` del controller, cada clave de FluentValidation pasa por `JsonNamingPolicy.CamelCase.ConvertName`; los errores de binding de MVC no se tocan. Se descarta `ValidationProblemResponseFactory`.
- **Alcance original (D-13 = b, reemplazado):** convertir las claves en `ToModelState` del controller con la política de nombres JSON (camelCase); `ConfigureApiBehaviorOptions` con un `InvalidModelStateResponseFactory` que normaliza también las claves de los errores de binding de MVC (`$.isActive` → `isActive`). Con D-13 = a: solo el controller.
- **Archivos previstos:** `src/api/Controllers/CategoriesController.cs`, `src/api/Program.cs` (solo con b); helper de conversión en `src/api/` si lo comparten ambos.
- **Dependencias:** T-06
- **Decisiones requeridas:** D-13
- **Criterios de aceptación:**
  - [x] Los 400 de FluentValidation usan `errors.name`, `errors.description` y `errors.isActive`.
  - [x] (Con b) Un JSON mal formado o con tipo incorrecto responde 400 con claves camelCase sin el prefijo `$.`.
  - [x] Los 400 conservan `application/problem+json`, `type` y `traceId`.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx` (regresión)
  - [x] Prueba manual con `curl`: POST sin `name`, nombre > 100, PUT sin `isActive`, `isActive: "x"`, JSON mal formado
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Segunda entrega (D-16, filas 83-86):** revertidos `ValidationProblemResponseFactory.cs` (borrado), `ConfigureApiBehaviorOptions` de `Program.cs` y `ToValidationProblem` del controller; `ToModelState` vuelve a la versión de T-05 con `JsonNamingPolicy.CamelCase.ConvertName(field)`. Archivo de la tarea: solo `src/api/Controllers/CategoriesController.cs` (+3/−1). Verificación: build 0/0, format exit 0, tests 55/55 + 1/1; HTTP: `POST {}` → `name`, descripción > 500 → `description`, `PUT {}` → `name` + `isActive`, todos `problem+json` con `type` y `traceId`; binding `isActive: "x"` → `$.isActive` (sin normalizar, como se decidió); 201/404/409/204 sin cambios (`PASS`). Sin revisor: cambio de una línea sobre código ya revisado en T-05. Datos de prueba borrados.
  - **Primera entrega (reemplazada) — Hecho:** `ValidationProblemResponseFactory` (`src/api/Validation/`) arma todos los 400 de validación con `ProblemDetailsFactory` (conserva `type`, `title`, `status`, `traceId`) y normaliza las claves de `errors` con la política de nombres de `JsonOptions` de MVC (camelCase): `Name` → `name`, `$.isActive` → `isActive`, `$` (raíz) → `""`, `$[...]` → `[...]`; los segmentos con corchetes y comillas no se convierten; claves que coinciden tras normalizar se fusionan. Se registra como `InvalidModelStateResponseFactory` (errores de binding de MVC) y el controller la llama directamente para los errores de FluentValidation (`ToValidationProblem`, que reemplaza a `ToModelState`).
  - **Archivos:**
    - Creados: `src/api/Validation/ValidationProblemResponseFactory.cs`
    - Modificados: `src/api/Controllers/CategoriesController.cs`, `src/api/Program.cs`
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | FluentValidation en camelCase | `POST {}` → `name`; nombre > 100 → `name`; descripción > 500 → `description`; `PUT {}` → `name`, `isActive` | `PASS` |
    | Binding de MVC sin `$.` | `isActive: "x"` → `isActive`; JSON mal formado → `name`; `[]`, `"x"`, `123` → `""` (antes `$`); `{"A.B":` mal formado → `['A.B']`; `?isActive=abc` → `isActive` | `PASS` |
    | `problem+json`, `type`, `traceId` | Todos los 400 anteriores: `application/problem+json`, con `type` y `traceId` | `PASS` |
    | Sin regresión en 201/200/404/409 | POST 201, PUT 200, PUT nombre duplicado 409, id inexistente 404 | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 0 | `PASS` |
    | `dotnet test Agora.slnx` | UnitTests 55/55, IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos; 2 menores introducidos (raíz `$` sin normalizar; nombres con punto en notación de corchetes partidos), corregidos y reverificados por HTTP | `PASS` |
  - **Limitaciones / desvíos:**
    - `ControllerBase.ValidationProblem()` no pasa por `InvalidModelStateResponseFactory` (verificado: seguía saliendo `Name`); el controller llama a la fábrica directamente. Un controller futuro que use `ValidationProblem(...)` se saltaría la normalización (advertido en el comentario de la fábrica).
    - La respuesta declara solo `application/problem+json` (la de MVC añadía `application/problem+xml`); sin formateadores XML registrados, no cambia nada observable.
    - Sin tocar (revisión de mensajes pendiente, fila 66): mensajes de binding de MVC en inglés y con nombres de tipos internos; clave `request` ("The request field is required.") en todo error de binding del cuerpo; clave `""` en errores de la raíz.
    - Sin tests automáticos (no hay tests de API, D-07). Datos de prueba borrados.
  - **Commit:** `9e999c9` (bitácora fila 94; segunda entrega, D-16). La primera entrega no llegó a commit (revertida).

### T-08 — Campos obligatorios en el documento OpenAPI
- **Estado:** `DESCOPED` (2026-12-01, bitácora fila 83: el usuario la descarta por sobreingeniería; cambios revertidos)
- **Objetivo:** que `/openapi/v1.json` declare obligatorios `name` (POST y PUT) e `isActive` (PUT), como define §3, sin cambiar quién valida en runtime.
- **Alcance (según D-14 = a):** atributo marcador en `CreateCategoryRequest.Name`, `UpdateCategoryRequest.Name` y `UpdateCategoryRequest.IsActive`, y un transformador de esquema registrado en `AddOpenApi` que añade esas propiedades a `required` y quita `null` de su tipo.
- **Archivos previstos:** `src/api/Contracts/Categories/CreateCategoryRequest.cs`, `UpdateCategoryRequest.cs`, `src/api/Program.cs`, transformador y atributo en `src/api/OpenApi/` (nuevos).
- **Dependencias:** T-07
- **Decisiones requeridas:** D-14
- **Criterios de aceptación:**
  - [ ] En `/openapi/v1.json`, `CreateCategoryRequest.required = [name]` y `UpdateCategoryRequest.required = [name, isActive]`, sin `null` en sus tipos; `description` sigue opcional y nullable.
  - [ ] En runtime no cambia nada: sin `name` → 400 de FluentValidation.
- **Verificaciones requeridas:**
  - [ ] `dotnet build Agora.slnx`
  - [ ] `dotnet format Agora.slnx --verify-no-changes`
  - [ ] `dotnet test Agora.slnx` (regresión)
  - [ ] Prueba manual: revisar los esquemas en `/openapi/v1.json` y `/scalar`; POST sin `name` → 400
  - [ ] Revisor genérico de `sdd-verificacion`
- **Resultado:** —

### T-09 — Concurrencia en Update y Delete
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 93)
- **Objetivo:** que una categoría borrada por otra petición entre la lectura y el guardado responda 404 y no 500 (riesgo del revisor de T-04, §7).
- **Alcance (según D-15 = a):** excepción de dominio nueva en `domain/Categories/` (como `CategoryNameConflictException`); `CategoryRepository.SaveChangesAsync` traduce `DbUpdateConcurrencyException` a esa excepción; `UpdateCategoryUseCase` y `DeleteCategoryUseCase` la capturan y devuelven `CategoryErrors.NotFound(id)`; tests unitarios de ambos casos de uso. Con D-15 = b o c: replanificar (b exige migración, zona sensible).
- **Archivos previstos:** `src/domain/Categories/<excepción>.cs` (nuevo), `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, `src/application/Categories/UseCases/UpdateCategoryUseCase.cs`, `DeleteCategoryUseCase.cs`, `tests/UnitTests/Application/{UpdateCategoryUseCaseTests,DeleteCategoryUseCaseTests,FakeCategoryRepository}.cs`.
- **Dependencias:** T-07 (T-08 descartada)
- **Decisiones requeridas:** D-15
- **Criterios de aceptación:**
  - [x] Si el guardado lanza la excepción de concurrencia, Update y Delete devuelven NotFound (tests unitarios).
  - [x] Prueba manual contra MySQL: DELETE simultáneos del mismo id → un 204 y el resto 404, sin 500.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx`
  - [x] Prueba manual de concurrencia con `curl` en paralelo
  - [x] Revisor genérico de `sdd-verificacion`
- **Resultado:**
  - **Hecho:** `CategoryNotFoundException` en `domain/Categories/` (mismo patrón que `CategoryNameConflictException`), documentada en `ICategoryRepository.SaveChangesAsync`; `CategoryRepository.SaveChangesAsync` traduce `DbUpdateConcurrencyException` a esa excepción (catch antes del de `DbUpdateException`); `UpdateCategoryUseCase` y `DeleteCategoryUseCase` la capturan y devuelven `CategoryErrors.NotFound(id)`; `FakeCategoryRepository.ThrowNotFoundOnSave` y un test por caso de uso.
  - **Archivos:**
    - Creados: `src/domain/Categories/CategoryNotFoundException.cs`
    - Modificados: `src/domain/Categories/ICategoryRepository.cs`, `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, `src/application/Categories/UseCases/UpdateCategoryUseCase.cs`, `src/application/Categories/UseCases/DeleteCategoryUseCase.cs`, `tests/UnitTests/Application/FakeCategoryRepository.cs`, `tests/UnitTests/Application/UpdateCategoryUseCaseTests.cs`, `tests/UnitTests/Application/DeleteCategoryUseCaseTests.cs`
  - **Verificaciones:**

    | Criterio / verificación | Comprobación | Resultado |
    |---|---|---|
    | Update/Delete → NotFound si la categoría desaparece al guardar | Tests `CategoryDeletedBeforeSave_ReturnsNotFound` (Update y Delete) | `PASS` |
    | Traducción real en el repositorio | Arnés temporal en el scratchpad (no queda en el repo) contra MySQL con dos `DbContext`: ambos leen, uno borra, el otro guarda `Remove`/`Update` → `CategoryNotFoundException` (inner `DbUpdateConcurrencyException`) en los dos casos | `PASS` |
    | DELETE simultáneos sin 500 | HTTP contra MySQL: 5 rondas de 20 DELETE simultáneos → 1×204 + 19×404; 3 rondas de 10 PUT + 10 DELETE simultáneos → sin 500; 0 líneas de 500 en el log. La carrera no se abrió por HTTP (0 `DbUpdateConcurrencyException` en el log): ese camino lo cubre el arnés | `PASS` |
    | `dotnet build Agora.slnx` | exit 0; 0 advertencias, 0 errores | `PASS` |
    | `dotnet format Agora.slnx --verify-no-changes` | exit 0 | `PASS` |
    | `dotnet test Agora.slnx` | UnitTests 57/57 (55 + 2 nuevos), IntegrationTests 1/1 | `PASS` |
    | Revisor genérico | 0 críticos, 0 menores; 1 observación informativa (ver abajo) | `PASS` |
  - **Limitaciones / desvíos:**
    - Dos PUT simultáneos sobre la misma categoría: gana el último, sin aviso (fuera de D-15 = a).
    - (Revisor) La traducción asume que MySqlConnector cuenta filas encontradas (por defecto). Si se añadiera `UseAffectedRows=true` a la cadena de conexión, un PUT sin cambios podría dar un 404 falso.
    - Datos de prueba borrados (`Categories` vacía).
  - **Commit:** `9e999c9` (bitácora fila 94).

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
  - (Revisor T-03) `ICategoryRepository.GetByIdAsync` debe devolver la entidad con seguimiento: Update/Delete la modifican y llaman a `SaveChangesAsync`. En T-04 usar `AsNoTracking` solo en `ListAsync` y `NameExistsAsync`.
  - (Revisor T-04) Borrado o cambio concurrente entre `GetByIdAsync` y `SaveChangesAsync` → `DbUpdateConcurrencyException` sin traducir → 500 en vez de 404. No lo cubre el contrato de `ICategoryRepository`. Opciones en D-15 (T-09). Además, dos PUT simultáneos sobre la misma categoría: gana el último, sin aviso (solo lo resuelve D-15 = b).
  - (T-07) Cambiar las claves de `errors` rompe a un cliente que lea `errors.Name`; hoy no hay consumidores de la API (§7).
  - (T-06) Con `UseStatusCodePages()`, toda respuesta de error sin cuerpo pasa a llevar ProblemDetails; los 404/409 de los casos de uso ya lo llevan y no cambian.
- **Observaciones fuera de alcance (no tocar sin pedirlo):**
  - `src/api/api.http:3` todavía apunta a `/weatherforecast/`, que no existe. T-05 solo añade peticiones; borrar esa línea requiere tu confirmación.
  - `tests/*/UnitTest1.cs` son tests vacíos de plantilla.
  - (Revisor T-06) `WebApplication` inserta `UseRouting` implícito antes de `UseExceptionHandler()`: una excepción del propio enrutamiento (p. ej. `AmbiguousMatchException` por rutas mal configuradas) no pasaría por el handler. Se resolvería con `app.UseRouting()` explícito después de `UseStatusCodePages()`.
  - (Revisor T-06, otra actividad por pedido del usuario, fila 66) El 400 por `DomainException` es `ProblemDetails` con `detail` y sin `errors`, a diferencia de los demás 400 (`ValidationProblemDetails`).
  - (Usuario, fila 66) Revisar los mensajes de error del dominio y de la API más adelante. Detectado en T-07: los errores de binding de MVC salen en inglés y exponen nombres de tipos (`api.Contracts.Categories.UpdateCategoryRequest`); todo error de binding del cuerpo añade `request: ["The request field is required."]`; los errores en la raíz del JSON usan la clave `""`.
  - (T-06) La base local perdió la migración `AddCategories` (solo `InitialCreate` en `__EFMigrationsHistory`), aunque en T-02 se aplicó (fila 18).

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
| 11 | 2026-11-30 | T-01 | `TASK_APPROVED` | Usuario: "apruebo T-01, empieza T-02". T-01 → `APPROVED`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 12 | 2026-11-30 | T-01 | `COMMIT` | `76a9bb2` "feat: agregar entidad categoria": `Category.cs`, `DomainException.cs`, `CategoryTests.cs`, `UnitTests.csproj`, `Class1.cs` (eliminado), contexto. Solo archivos de T-01. | `git show --stat 76a9bb2` | — | Usuario | `76a9bb2` |
| 13 | 2026-11-30 | T-02 | `TASK_AUTHORIZED` | Usuario: "apruebo T-01, empieza T-02". Comprobaciones previas OK (T-01 `APPROVED`, D-03 `APPROVED`, ninguna otra tarea abierta). T-02 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 14 | 2026-11-30 | T-02 | `DECISION` | Usuario: D-08 = a (`ValueConverter` UTC en `CategoryConfiguration`, sale del riesgo del revisor de T-01); `dotnet ef database update` lo ejecuta el usuario. Ajuste menor del alcance de T-02: el converter no cambia el esquema. | `docs/contexts/CAT-001-context.md` §5, §6 | — | Usuario | — |
| 15 | 2026-11-30 | T-02 | `IMPLEMENTATION` | `CategoryConfiguration` + `DbSet` + migración `20261130234443_AddCategories` generada con `dotnet ef migrations add` (no aplicada). Tras el revisor: comentario de collation corregido. Corrección de §4: `dotnet-ef` global es 9.0.11, no 10.0.14. | `src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs`, `AgoraDbContext.cs`, `Migrations/20261130234443_AddCategories*.cs`, `AgoraDbContextModelSnapshot.cs` | `dotnet tool list -g` | Agente | — |
| 16 | 2026-11-30 | T-02 | `VERIFICATION` | `dotnet ef migrations script InitialCreate AddCategories` → exit 0, SQL en el Resultado (`PASS`) · `dotnet build Agora.slnx` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → solo `Program.cs` preexistente (`NOT_RUN`) · `dotnet test Agora.slnx` → 23/23 + 1/1 (`PASS`) · revisor → 0 críticos, 1 menor corregido (`PASS`) · `dotnet ef database update` → `NOT_RUN` (usuario) | — | ver Resultado de T-02 | Agente | — |
| 17 | 2026-11-30 | T-02 | `READY_FOR_REVIEW` | T-02 entregada; pendiente que el usuario aplique la migración y confirme. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 18 | 2026-11-30 | T-02 | `VERIFICATION` | Usuario: "apliqué la migración, salió bien". Agente (solo lectura): `dotnet ef migrations list` → `InitialCreate`, `AddCategories`; `__EFMigrationsHistory` con ambas; `information_schema.COLUMNS`: `Id` `ascii_general_ci`, `Name`/`Description` `utf8mb4_0900_ai_ci` (confirma que el índice único no distingue mayúsculas ni acentos). | — | `dotnet ef database update` (usuario) → `PASS` | Usuario + Agente | — |
| 19 | 2026-11-30 | T-02 | `TASK_APPROVED` | Usuario: "apruebo T-02 y vamos con T-03". T-02 → `APPROVED`. Commit de T-02 pendiente (cambios en staging, sin commit). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 20 | 2026-11-30 | T-03 | `TASK_AUTHORIZED` | Usuario: "vamos con T-03". Comprobaciones previas OK (T-01 `APPROVED`, D-04 y D-05 `APPROVED`, ninguna otra tarea abierta). T-03 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 21 | 2026-11-30 | T-03 | `DECISION` | Usuario: D-09 = a (aceptar que el duplicado ignore mayúsculas y acentos). Usuario confirma borrar `src/application/Class1.cs`. | `docs/contexts/CAT-001-context.md` §5 | — | Usuario | — |
| 22 | 2026-11-30 | T-03 | `SCOPE_CHANGE` | Significativo, pedido por el usuario a mitad de T-03: "la interfaz va en el dominio […] dentro de categoria en src/application/Categories separa por carpetas, no hay casos de uso, no separas commands para crearlos en la capa de api, y cada caso de uso debe tener un solo metodo executeAsync". Afecta T-03 (alcance y archivos), T-04 (implementa la interfaz desde `domain`), T-05 (requests de API → commands) y D-05 (quién invoca los validadores). Trabajo detenido; estado del código parcial: FluentValidation 12.2.0 instalado, `Class1.cs` de application borrado, `CategoryService` + DTOs + tests escritos; último `dotnet build` con 2 errores sin revisar (interrumpido por el usuario). T-03 → `BLOCKED`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 23 | 2026-11-30 | T-03 | `DECISION` | Respuestas del usuario al cambio de la fila 22: carpetas "Por tipo" (`Commands/`, `UseCases/`, `Validators/`, `Dtos/`); "Clases concretas" (sin interfaz por use case); "Parámetros simples" para Get/List/Delete (commands solo para Create y Update); "Sí, agregarla" a `_config.md` (pendiente de confirmar el diff). Plan ajustado presentado; pendiente de aprobación. | — | — | Usuario | — |
| 24 | 2026-11-30 | — | `DECISION` | D-10 `APPROVED` (arquitectura de `application`, respuestas de la fila 23); D-05 → `SUPERSEDED` por D-10 (FluentValidation se mantiene; cambia quién valida). | `docs/contexts/CAT-001-context.md` §5 | — | Usuario | — |
| 25 | 2026-11-30 | T-03, T-04, T-05 | `PLAN_APPROVED` | Usuario: "apruebo el plan ajustado, agrega a _config.md y refactoriza lo que hiciste". Cambios: §2 Incluye; T-03 alcance/archivos/decisiones (antes: `CategoryService` + `ICategoryRepository` en `application`; después: repositorio y excepción en `domain`, 5 casos de uso con `ExecuteAsync`, carpetas `Commands/UseCases/Validators/Dtos`); T-04 implementa la interfaz de `domain` y lanza `CategoryNameConflictException`; T-05 añade requests en `src/api/Contracts/Categories/` convertidos en commands. Contrato HTTP de §3 sin cambios. | `docs/contexts/CAT-001-context.md` §2, §5, §6 | — | Usuario | — |
| 26 | 2026-11-30 | T-03 | `TASK_AUTHORIZED` | Usuario: "refactoriza lo que hiciste" (fila 25). T-03 `BLOCKED` → `IN_PROGRESS`. Usuario confirma escribir en `_config.md` las reglas de arquitectura de D-10 (fuera de T-03). | `docs/contexts/CAT-001-context.md`, `docs/contexts/_config.md` | — | Usuario | — |
| 27 | 2026-11-30 | T-02 | `COMMIT` | `6303970` "feat: migracion de categorias": `CategoryConfiguration.cs`, `AgoraDbContext.cs`, migración `AddCategories` + Designer, snapshot, contexto. Solo archivos de T-02. | `git show --stat 6303970` | — | Usuario | `6303970` |
| 28 | 2026-11-30 | T-03 | `SCOPE_CHANGE` | Menor: `src/application/Common/ValidationResultExtensions.cs` (fuera de "Archivos previstos") para convertir `ValidationResult` en `Error`. | `src/application/Common/ValidationResultExtensions.cs` | — | Agente | — |
| 29 | 2026-11-30 | T-03 | `IMPLEMENTATION` | Refactor según D-10: repositorio y excepción en `domain`; commands, 5 casos de uso con `ExecuteAsync`, validadores y DTO en carpetas; `Result`; `AddApplication()`; tests por caso de uso. Descartados `CategoryService`, `ICategoryService`, `*Request` y `CategoryServiceTests`. `_config.md`: 3 reglas de arquitectura nuevas (fila 26). Tras el revisor: `<summary>` de `GetByIdAsync` (tracked) + riesgo para T-04 en §7. | ver Resultado de T-03; `docs/contexts/_config.md` | — | Agente | — |
| 30 | 2026-11-30 | T-03 | `VERIFICATION` | `dotnet build Agora.slnx` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → solo `Program.cs` preexistente (`NOT_RUN`) · `dotnet test --filter "FullyQualifiedName~Category"` → 56/56 (`PASS`) · `dotnet test Agora.slnx` → 60/60 + 1/1 (`PASS`) · revisor → 0 críticos, 3 menores (`PASS`) | — | ver Resultado de T-03 | Agente | — |
| 31 | 2026-11-30 | T-03 | `READY_FOR_REVIEW` | T-03 entregada para revisión del usuario. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 32 | 2026-11-30 | T-03 | `TASK_APPROVED` | Usuario: "apruebo T-03, vamos con T-04". T-03 → `APPROVED`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 33 | 2026-11-30 | T-03 | `COMMIT` | `0d2c8aa` "Implement category management use cases and validation" (ver `git show --stat 0d2c8aa`). | `git show --stat 0d2c8aa` | — | Usuario | `0d2c8aa` |
| 34 | 2026-11-30 | T-04 | `TASK_AUTHORIZED` | Usuario: "vamos con T-04". Comprobaciones previas OK (T-02 y T-03 `APPROVED`, sin decisiones pendientes, ninguna otra tarea abierta). T-04 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 35 | 2026-11-30 | T-04 | `SCOPE_CHANGE` | Menor: `ListAsync` ordena por `Name` (el plan no fijaba orden). No cambia el contrato. | `CategoryRepository.cs` | — | Agente | — |
| 36 | 2026-11-30 | T-04 | `IMPLEMENTATION` | `CategoryRepository` (tracking según contrato; 1062 → `CategoryNameConflictException`) + registro scoped. Hallazgo del revisor (concurrencia → 500) anotado en §7, sin cambios. | `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, `src/infrastructure/DependencyInjection.cs` | — | Agente | — |
| 37 | 2026-11-30 | T-04 | `VERIFICATION` | `dotnet build Agora.slnx` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → solo `Program.cs` preexistente (`NOT_RUN`) · `dotnet test Agora.slnx` → 60/60 + 1/1 (`PASS`) · `grep AgoraDbContext` fuera de infrastructure → nada (`PASS`) · revisor → 0 críticos, 1 menor fuera de alcance (`PASS`) · contra MySQL → `NOT_RUN` (D-07, prueba manual en T-05) | — | ver Resultado de T-04 | Agente | — |
| 38 | 2026-11-30 | T-04 | `READY_FOR_REVIEW` | T-04 entregada para revisión del usuario. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 39 | 2026-11-30 | T-04 | `TASK_APPROVED` | Usuario: "apruebo T-04, vamos con T-05". T-04 → `APPROVED`. Commit de T-04 pendiente (cambios sin commit en el working tree). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 40 | 2026-11-30 | T-05 | `TASK_AUTHORIZED` | Usuario: "vamos con T-05". Comprobaciones previas OK (T-04 `APPROVED`, D-04/D-06/D-10 `APPROVED`, ninguna otra tarea abierta). El usuario no respondió sobre la concurrencia de §7 (fila 36): T-05 sigue el alcance aprobado, sin tratarla. T-05 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 41 | 2026-11-30 | T-05 | `SCOPE_CHANGE` | Menor, previsto en §7: corrección del espaciado preexistente de `Program.cs` (`MapGet` de `/health` y `app.Run();`). `dotnet format` pasa. | `src/api/Program.cs` | — | Agente | — |
| 42 | 2026-11-30 | T-05 | `IMPLEMENTATION` | Requests en `Contracts/Categories`, `CategoriesController` (5 endpoints, `Error` → ProblemDetails), registro en `Program.cs`, flujo en `api.http`. Durante la prueba manual: quitado `[Produces("application/json")]` y 400 vía `ModelState` (content type `problem+json`, `type`, `traceId`). Hallazgos menores del revisor sin aplicar (ver Resultado). | `src/api/Controllers/CategoriesController.cs`, `src/api/Contracts/Categories/*.cs`, `src/api/Program.cs`, `src/api/api.http` | — | Agente | — |
| 43 | 2026-11-30 | T-05, T-04 | `VERIFICATION` | `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 60/60 + 1/1 (`PASS`) · prueba manual (`dotnet run --project src/api` + `curl`, MySQL local) → todos los códigos de §3, OpenAPI y Scalar OK (`PASS`) · T-04 contra MySQL: 20 POST concurrentes → 1×201 + 19×409, sin 500 (`PASS`; cubre el `NOT_RUN` de T-04) · revisor → 0 críticos, 3 menores (`PASS`). Datos de prueba borrados. | — | ver Resultado de T-05 | Agente | — |
| 44 | 2026-11-30 | T-05 | `READY_FOR_REVIEW` | T-05 entregada para revisión del usuario. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 45 | 2026-11-30 | T-05 | `CHANGES_REQUESTED` | Usuario: "para la creacion, nosotros no deberiamos enviar el IsActive en el body, se crea cada categoria activa por defecto". Las decisiones sobre los 3 hallazgos menores del revisor siguen sin respuesta. | — | — | Usuario | — |
| 46 | 2026-11-30 | T-05, T-03 | `SCOPE_CHANGE` | Significativo: cambia el contrato de §3 (`POST` cuerpo `{ name, description?, isActive? }` → `{ name, description? }`) y, según el alcance que elija el usuario, toca código de T-03 ya aprobada (`CreateCategoryCommand`, `CreateCategoryUseCase`, tests) y quizá de T-01 (`Category.Create(..., isActive)`). Trabajo detenido; T-05 → `BLOCKED` hasta autorizar. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 47 | 2026-11-30 | — | `DECISION` | Usuario elige "API + application + dominio" para quitar `isActive` de la creación. D-11 = c → `APPROVED`. Contrato §3: `POST` `{ name, description? }`. | `docs/contexts/CAT-001-context.md` §3, §5 | — | Usuario | — |
| 48 | 2026-11-30 | T-05 | `PLAN_APPROVED` | Plan modificado por D-11 (respuesta de la fila 47 al "¿hasta qué capa llevo el cambio?"). T-05 amplía su alcance a `src/domain/Categories/Category.cs`, `src/application/Categories/Commands/CreateCategoryCommand.cs`, `CreateCategoryUseCase.cs` y tests de T-01/T-03 (antes: solo `src/api`). T-01 y T-03 siguen `APPROVED`; el retoque queda en T-05. T-05 `BLOCKED` → `CHANGES_REQUESTED`, vuelve a `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` §6 | — | Usuario | — |
| 49 | 2026-11-30 | T-05 | `IMPLEMENTATION` | D-11: `isActive` fuera de `CreateCategoryRequest`, `CreateCategoryCommand` y `Category.Create`; tests ajustados (5 casos eliminados, inactivas vía `Deactivate`). Tras el revisor: 2 tests de dominio esperan a que avance el reloj para no quedar débiles. | ver Resultado de T-05 (segunda entrega) | — | Agente | — |
| 50 | 2026-11-30 | T-05 | `VERIFICATION` | `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`) · prueba manual: POST sin/con `isActive` → activa, schema sin `isActive`, PUT desactiva (`PASS`; primera ronda descartada por instancia vieja en el puerto) · revisor → 0 críticos, 2 menores corregidos (`PASS`). Datos de prueba borrados. | — | ver Resultado de T-05 | Agente | — |
| 51 | 2026-11-30 | T-05 | `READY_FOR_REVIEW` | T-05 entregada de nuevo con D-11. Siguen sin decidir los 3 hallazgos menores de la primera revisión (ProblemDetails en 500/404 de ruta, claves de error en PascalCase, campos opcionales en OpenAPI). | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 52 | 2026-12-01 | T-05 | `TASK_APPROVED` | Usuario: "apruebo T-05". T-05 → `APPROVED`. Contexto → `PLAN_APPROVED`; tarea activa y autorización vigente: ninguna. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 53 | 2026-12-01 | T-04, T-05 | `COMMIT` | Usuario: "el commit a8bb07e es de T-04 y T-05". `a8bb07e` (2026-11-30): contexto, `CategoriesController`, `Contracts/Categories/*`, `Program.cs`, `api.http`, `CreateCategoryCommand`, `CreateCategoryUseCase`, `Category.cs`, `DependencyInjection.cs`, `CategoryRepository.cs` y tests (16 archivos, +412/−74). Working tree limpio. | `git show --stat a8bb07e` | — | Usuario | `a8bb07e` |
| 54 | 2026-12-01 | T-06 a T-09 | `SCOPE_CHANGE` | Significativo, pedido por el usuario: "hay que trabajar los hallazgos, primero usa un exceptionHandler que es lo más importante, normalicemos las claves de errores y revisa lo de openapi; respecto a concurrencia, ¿qué se puede hacer?". Amplía el alcance y cambia el contrato de errores (§3). Propuesta: tareas nuevas T-06 (exception handler), T-07 (claves camelCase), T-08 (OpenAPI), T-09 (concurrencia), en ese orden; decisiones D-12 a D-15 `PENDING`. T-01 a T-05 no cambian. Contexto → `AWAITING_PLAN_APPROVAL`. | `docs/contexts/CAT-001-context.md` §1, §2, §5, §6, §7 | — | Usuario, Agente | — |
| 55 | 2026-12-01 | — | `DECISION` | Usuario: "apruebo el plan con las recomendaciones". D-12 = b, D-13 = b, D-14 = a, D-15 = a → `APPROVED`. No quedan decisiones `PENDING`. | `docs/contexts/CAT-001-context.md` §5 | — | Usuario | — |
| 56 | 2026-12-01 | T-06 a T-09 | `PLAN_APPROVED` | Plan ampliado de la fila 54 aprobado tal como se propuso (T-06 → T-07 → T-08 → T-09). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 57 | 2026-12-01 | T-06 | `TASK_AUTHORIZED` | Usuario: "vamos con T-06". Comprobaciones previas OK (plan aprobado, T-05 `APPROVED`, D-12 `APPROVED`, ninguna otra tarea abierta). T-06 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 58 | 2026-12-01 | T-06 | `IMPLEMENTATION` | `GlobalExceptionHandler` (`IExceptionHandler`): registra la excepción con `[LoggerMessage]` (método y ruta, sin query string) y escribe 500 ProblemDetails genérico; `AddExceptionHandler`, `UseExceptionHandler()` y `UseStatusCodePages()` en `Program.cs`. Ajustes durante la verificación: el log va en el handler porque en .NET 10 `ExceptionHandlerMiddleware` no registra la excepción si un `IExceptionHandler` la maneja (verificado: 0 líneas "An unhandled exception"); tras el revisor, el handler devuelve siempre `true` para no duplicar el log cuando el cliente no acepta JSON. | `src/api/ExceptionHandling/GlobalExceptionHandler.cs` (nuevo), `src/api/Program.cs` | — | Agente | — |
| 59 | 2026-12-01 | T-06 | `VERIFICATION` | Parcial. `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`) · manual: 500 `problem+json` sin detalles internos con tabla inexistente y con MySQL detenido (`podman stop agora-mysql`), log una vez por petición; `Accept: text/html` → 500 sin cuerpo, log una vez; `/api/categories/abc` y `/api/nada` → 404 `problem+json`; `PATCH /api/categories` → 405 `problem+json`; `POST {}` → 400 sin cambios; `/health` 200 (`PASS`) · flujo de `api.http` con 404/409 de los casos de uso → `NOT_RUN`: la base local `agora-mysql` solo tiene `InitialCreate` en `__EFMigrationsHistory` (sin tabla `Categories`); la migración la aplica el usuario (fila 14). Contenedor levantado con `podman start agora-mysql` (no hay `docker` en el equipo) · revisor → 0 críticos, 1 menor introducido (log duplicado con `Accept` no JSON, corregido y reverificado). | — | ver fila | Agente | — |
| 60 | 2026-12-01 | T-06 | `DECISION` | El usuario compartió el handler de otro proyecto (excepciones de dominio/validación/not found/conflicto/auth → 400/404/409/401/403). Propuesto por el agente: a) dejar T-06 como está · b) `DomainException` → 400 con el mensaje del dominio, el resto 500 (ajuste menor de T-06) · c) modelo completo de excepciones (reemplaza D-10, replanificar). Recomendación: b. Pendiente de respuesta. | — | — | Usuario, Agente | — |
| 61 | 2026-12-01 | T-06 | `DECISION` | Usuario: "para el patrón del handler hagamos B". Respuesta a la fila 60: `DomainException` → 400 con el mensaje del dominio; el resto → 500 genérico. D-10 sin cambios. | — | — | Usuario | — |
| 62 | 2026-12-01 | T-06 | `SCOPE_CHANGE` | Menor: el handler traduce además `DomainException` (segunda barrera) a 400 con `detail` = mensaje de la invariante y log `Warning`; no cambia el contrato de §3 (400 ya existe), ni D-10, ni otras tareas. | `src/api/ExceptionHandling/GlobalExceptionHandler.cs` | — | Usuario, Agente | — |
| 63 | 2026-12-01 | T-06 | `VERIFICATION` | Parcial, tras la fila 62. `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`) · arnés temporal en el scratchpad (no queda en el repo) que invoca `GlobalExceptionHandler` directamente: `DomainException` → 400 `problem+json` con `detail`, log `Warning`; `InvalidOperationException("secreto interno")` → 500 sin el mensaje, log `Error`; `DomainException` con `Accept: text/html` → 400 sin cuerpo, manejada (`PASS`) · HTTP: 500/404/405/400 `problem+json`, `/health` 200, log una vez (`PASS`) · flujo de `api.http` → sigue `NOT_RUN` (migración sin aplicar en la base local) · revisor sobre el handler final → pendiente, junto con el flujo de `api.http`. | — | ver fila | Agente | — |
| 64 | 2026-12-01 | T-06 | `SCOPE_CHANGE` | Menor. El usuario reporta errores en el IDE (CS8795/CS9113): su servidor de C# no ejecuta el generador de `[LoggerMessage]` (`dotnet build --no-incremental` → 0/0). Se reemplaza por `logger.LogError`/`LogWarning` directos; la clase deja de ser `partial`. Mismo comportamiento; el IDE queda sin diagnósticos. | `src/api/ExceptionHandling/GlobalExceptionHandler.cs` | — | Usuario, Agente | — |
| 65 | 2026-12-01 | T-06 | `VERIFICATION` | Final. Usuario: "ya apliqué la migración" (`__EFMigrationsHistory`: `InitialCreate`, `AddCategories`). `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`) · flujo de `api.http` contra MySQL: POST 201, duplicado `LÍBROS` 409, sin `name` 400, lista/filtro 200, GET 200, PUT 200, PUT sin `isActive` 400, id inexistente GET/PUT 404, DELETE 204, DELETE repetido 404, lista final `[]` (`PASS`) · 500 `problem+json` con MySQL detenido, log una vez (`PASS`) · 404 de ruta y 405 `problem+json`, `/health` 200 (`PASS`) · arnés temporal: `DomainException` → 400 con `detail`, otra → 500 sin mensaje, `text/html` → sin cuerpo y manejada (`PASS`) · revisor (segunda pasada) → 0 críticos; 2 menores: el 400 de `DomainException` no trae `errors` (forma aprobada en la fila 61; hoy inalcanzable por HTTP) y `DomainException` no documenta que su mensaje llega al cliente (preexistente, fuera de alcance) (`PASS`). Datos de prueba borrados. | — | ver fila | Agente | — |
| 66 | 2026-12-01 | T-06 | `SCOPE_CHANGE` | Menor, pedido por el usuario: "lo de la nota 1 en otra actividad; lo de la nota dos agreguemos el comentario y luego miramos los mensajes". `<remarks>` en `DomainException`: el mensaje se muestra al cliente, sin datos internos. Nota 1 (400 de dominio sin `errors`) → fuera de alcance, otra actividad. Revisión de los mensajes del dominio → pendiente, a pedido del usuario. | `src/domain/Common/DomainException.cs` | — | Usuario, Agente | — |
| 67 | 2026-12-01 | T-06 | `VERIFICATION` | Tras la fila 66: `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`). Solo comentario: sin prueba manual ni revisor adicionales. | — | ver fila | Agente | — |
| 68 | 2026-12-01 | T-06 | `IMPLEMENTATION` | Resumen de la tarea en el Resultado de T-06 (filas 58, 62, 64, 66). | ver Resultado de T-06 | — | Agente | — |
| 69 | 2026-12-01 | T-06 | `READY_FOR_REVIEW` | T-06 entregada para revisión. `git log` muestra `8740d6e` ("feat(api): implementar manejo global de excepciones con ProblemDetails": contexto, `GlobalExceptionHandler.cs`, `Program.cs`), hecho por el usuario antes de la entrega; se registrará como `COMMIT` cuando el usuario lo confirme. `DomainException.cs` sin commit. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 70 | 2026-12-01 | T-06 | `TASK_APPROVED` | Usuario: "apruebo T-06". T-06 → `APPROVED`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 71 | 2026-12-01 | T-06 | `COMMIT` | Usuario: "el commit 8740d6e es de T-06". `8740d6e` (2026-12-01): "feat(api): implementar manejo global de excepciones con ProblemDetails" — contexto, `GlobalExceptionHandler.cs`, `Program.cs` (3 archivos, +186/−8). Sin commit todavía: `src/domain/Common/DomainException.cs` (comentario, fila 66) y las filas 66 en adelante del contexto. | `git show --stat 8740d6e` | — | Usuario | `8740d6e` |
| 72 | 2026-12-01 | T-07 | `TASK_AUTHORIZED` | Usuario: "vamos con T-07". Comprobaciones previas OK (T-06 `APPROVED`, D-13 `APPROVED`, ninguna otra tarea abierta). T-07 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 73 | 2026-12-01 | T-07 | `IMPLEMENTATION` | `ValidationProblemResponseFactory` + `InvalidModelStateResponseFactory` en `Program.cs`; el controller envía los errores de FluentValidation por la misma fábrica. Primer intento con `ControllerBase.ValidationProblem()` descartado: no pasa por `InvalidModelStateResponseFactory` (verificado por HTTP). | `src/api/Validation/ValidationProblemResponseFactory.cs` (nuevo), `src/api/Controllers/CategoriesController.cs`, `src/api/Program.cs` | — | Agente | — |
| 74 | 2026-12-01 | T-07 | `VERIFICATION` | `dotnet build` → 0/0 (`PASS`) · `dotnet format --verify-no-changes` → exit 0 (`PASS`) · `dotnet test` → 55/55 + 1/1 (`PASS`) · HTTP contra MySQL: claves `name`/`description`/`isActive` en FluentValidation y binding, sin `$.`; `problem+json` con `type` y `traceId`; 201/200/404/409 sin cambios (`PASS`) · revisor → 0 críticos, 2 menores introducidos. | — | ver Resultado de T-07 | Agente | — |
| 75 | 2026-12-01 | T-07 | `IMPLEMENTATION` | Corrección de los 2 menores del revisor (reproducidos por HTTP: `[]` → clave `$`; `{"A.B":` → `$['A.b']`): raíz `$` → `""`, `$[...]` → `[...]`, segmentos con `['` sin convertir. | `src/api/Validation/ValidationProblemResponseFactory.cs` | — | Agente | — |
| 76 | 2026-12-01 | T-07 | `VERIFICATION` | Tras la fila 75: build 0/0, format exit 0, tests 55/55 + 1/1 (`PASS`) · HTTP: `[]`/`"x"`/cuerpo vacío → `""`; `{"A.B":` → `['A.B']`; resto de casos de la fila 74 sin cambios (`PASS`). Datos de prueba borrados. | — | ver Resultado de T-07 | Agente | — |
| 77 | 2026-12-01 | T-07 | `READY_FOR_REVIEW` | T-07 entregada para revisión. Sin commit todavía: `DomainException.cs` (T-06, fila 66) y los archivos de T-07. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 78 | 2026-12-01 | T-07 | `TASK_APPROVED` | Usuario: "apruebo T-07". T-07 → `APPROVED`. Commit de T-07 pendiente (archivos sin commit en el working tree, junto con `DomainException.cs` de T-06). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 79 | 2026-12-01 | T-08 | `TASK_AUTHORIZED` | Usuario: "vamos con T-08". Comprobaciones previas OK (T-07 `APPROVED`, D-14 `APPROVED`, ninguna otra tarea abierta). Aviso al usuario: T-08 también toca `src/api/Program.cs`, que tiene cambios de T-07 sin commit. T-08 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 80 | 2026-12-01 | T-08 | `IMPLEMENTATION` | `OpenApiRequiredAttribute` + `RequiredPropertiesSchemaTransformer` (`src/api/OpenApi/`), registro en `Program.cs`; `Description = null` (y `IsActive = null` en Update) en los requests. Hallazgo: antes del cambio .NET 10 marcaba `required` todos los parámetros del record (también `description`) y `name`/`isActive` como `["null", …]`. | `src/api/OpenApi/*` (nuevos), `src/api/Contracts/Categories/*.cs`, `src/api/Program.cs` | — | Agente | — |
| 81 | 2026-12-01 | T-08 | `VERIFICATION` | build 0/0, format exit 0, tests 55/55 + 1/1 (`PASS`) · `/openapi/v1.json`: `required` = `[name]` / `[name, isActive]`, sin `null` en ellos, resto del documento idéntico (`PASS`) · ejecución sin cambios (`PASS`) · revisor → 0 críticos, menores de documentación aplicados. | — | ver fila | Agente | — |
| 82 | 2026-12-01 | T-06 a T-09 | `SCOPE_CHANGE` | Significativo. Usuario: "le estás agregando mucha sobreingeniería para un sistema POS, esto no es necesario para el alcance de este proyecto al menos actualmente; no hay que hacer patrones de validaciones, transformación de schemas de OpenAPI o validadores, eso te lo inventas". T-08 detenida → `BLOCKED`; sin revertir nada hasta que el usuario confirme qué se descarta (T-08 y quizá T-07, `ValidationProblemResponseFactory`). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 83 | 2026-12-01 | T-07, T-08, T-09 | `SCOPE_CHANGE` | Respuesta a la fila 82. Usuario: "descarta T-08, T-07 opción b, T-09 simple". T-08 → `DESCOPED`; D-14 → `REJECTED`. T-07 (`APPROVED`) se reabre para reducirla: D-13 → `SUPERSEDED` por D-16 = a (solo claves de FluentValidation en camelCase en el controller). T-09 sigue `PENDING` con el alcance simple de D-15 = a. | `docs/contexts/CAT-001-context.md` §2, §5, §6 | — | Usuario | — |
| 84 | 2026-12-01 | T-07 | `CHANGES_REQUESTED` | T-07 `APPROVED` → `CHANGES_REQUESTED` por D-16 (fila 83); autorización para corregirla incluida en la orden del usuario. | — | — | Usuario | — |
| 85 | 2026-12-01 | T-07, T-08 | `IMPLEMENTATION` | Revertidos con confirmación del usuario (lista exacta presentada antes): `git checkout -- src/api/Program.cs src/api/Controllers/CategoriesController.cs src/api/Contracts/Categories/CreateCategoryRequest.cs src/api/Contracts/Categories/UpdateCategoryRequest.cs`; `rm -r src/api/OpenApi src/api/Validation` (archivos sin commit de T-07/T-08). `Program.cs` queda igual que en `8740d6e`. T-07 mínima: `JsonNamingPolicy.CamelCase.ConvertName(field)` en `ToModelState`. | `src/api/Controllers/CategoriesController.cs` | — | Agente | — |
| 86 | 2026-12-01 | T-07 | `READY_FOR_REVIEW` | Segunda entrega de T-07 (verificación en el Resultado). Sin commit: `CategoriesController.cs` (T-07) y `DomainException.cs` (T-06, fila 66). | `docs/contexts/CAT-001-context.md` | build 0/0 · format 0 · tests 55/55 + 1/1 · HTTP `PASS` | Agente | — |
| 87 | 2026-12-01 | T-07 | `TASK_APPROVED` | Usuario: "apruebo T-07" (segunda entrega, D-16). T-07 → `APPROVED`. Commit pendiente (`CategoriesController.cs` sin commit). | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 88 | 2026-12-01 | T-09 | `TASK_AUTHORIZED` | Usuario: "vamos con T-09". Comprobaciones previas OK (T-07 `APPROVED`, T-08 `DESCOPED`, D-15 `APPROVED`, ninguna otra tarea abierta). T-09 → `IN_PROGRESS`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 89 | 2026-12-01 | T-09 | `IMPLEMENTATION` | `CategoryNotFoundException` (domain), traducción de `DbUpdateConcurrencyException` en `CategoryRepository`, catch en Update/Delete → NotFound, 2 tests. | ver Resultado de T-09 | — | Agente | — |
| 90 | 2026-12-01 | T-09 | `VERIFICATION` | build 0/0 · format exit 0 · tests 57/57 + 1/1 · HTTP: DELETE simultáneos 1×204 + 19×404 (×5), PUT+DELETE simultáneos sin 500 · arnés con dos `DbContext` contra MySQL → `CategoryNotFoundException` en Remove y Update (`PASS`). | — | ver Resultado de T-09 | Agente | — |
| 91 | 2026-12-01 | T-09 | `VERIFICATION` | Revisor genérico → 0 críticos, 0 menores; observación sobre `UseAffectedRows` anotada en Limitaciones (`PASS`). | — | — | Agente | — |
| 92 | 2026-12-01 | T-09 | `READY_FOR_REVIEW` | T-09 entregada para revisión. Sin commit: archivos de T-09, `CategoriesController.cs` (T-07), `DomainException.cs` (T-06) y el contexto. | `docs/contexts/CAT-001-context.md` | — | Agente | — |
| 93 | 2026-12-01 | T-09 | `TASK_APPROVED` | Usuario: "apruebo T-09". T-09 → `APPROVED`. | `docs/contexts/CAT-001-context.md` | — | Usuario | — |
| 94 | 2026-12-01 | T-06, T-07, T-09 | `COMMIT` | Usuario: "ya hice el commit". `9e999c9` (2026-12-01): T-09 (`CategoryNotFoundException`, `ICategoryRepository`, `CategoryRepository`, Update/Delete, tests), T-07 (`CategoriesController.cs`, D-16), comentario de `DomainException.cs` (T-06, fila 66) y el contexto (11 archivos, +210/−41). Working tree limpio. | `git show --stat 9e999c9` | — | Usuario | `9e999c9` |
| 95 | 2026-12-01 | — | `VERIFICATION` | Verificación global de cierre: `dotnet build Agora.slnx` → exit 0, 0 advertencias, 0 errores (`PASS`) · `dotnet test Agora.slnx` → UnitTests 57/57, IntegrationTests 1/1 (`PASS`). | `dotnet build Agora.slnx && dotnet test Agora.slnx` | `PASS` | Agente | — |
| 96 | 2026-12-01 | — | `CLOSURE` | Condiciones de cierre cumplidas: T-01 a T-07 y T-09 `APPROVED`, T-08 `DESCOPED` por decisión del usuario (fila 83); sin `CHANGES_REQUESTED` ni decisiones `PENDING`; verificación global `PASS` (fila 95); sin excepciones aceptadas; commits registrados. Contexto → `COMPLETED`. Esta fila y las 93-96 quedan sin commit. | `docs/contexts/CAT-001-context.md` | — | Agente | — |

## 9. Cierre

El contexto pasa a `COMPLETED` solo si se cumplen todas las condiciones:

- [x] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario.
- [x] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`.
- [x] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx`.
- [x] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora.
- [x] La bitácora está al día.

**Excepciones aceptadas:** ninguna

**Commits:**

| Commit | Tareas |
|---|---|
| `76a9bb2` | T-01 |
| `6303970` | T-02 |
| `0d2c8aa` | T-03 |
| `a8bb07e` | T-04, T-05 |
| `8740d6e` | T-06 |
| `9e999c9` | T-06 (comentario de `DomainException`), T-07, T-09 |

**Resumen final:** CRUD de categorías en `/api/categories` (dominio con invariantes, migración `AddCategories`, casos de uso con FluentValidation y `Result`, repositorio EF Core, controller con ProblemDetails). Ampliación: manejo global de excepciones (`DomainException` → 400, resto → 500 genérico; 404/405 de ruta con ProblemDetails), claves de errores de FluentValidation en camelCase y 404 en vez de 500 cuando una categoría desaparece durante Update/Delete. T-08 (campos obligatorios en OpenAPI) descartada por sobreingeniería.

**Pendiente fuera de este contexto (anotado en §7):** revisar los mensajes de error (binding de MVC en inglés y con nombres de tipos, claves `request` y `""`); 400 de `DomainException` sin `errors` (otra actividad); en el OpenAPI `description` figura como obligatoria y `name`/`isActive` como nullable; dos PUT simultáneos: gana el último.
