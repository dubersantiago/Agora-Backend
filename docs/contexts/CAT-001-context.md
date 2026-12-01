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
- **Plan aprobado por el usuario:** sí (2026-11-30, bitácora fila 5; plan ajustado: fila 25)
- **Tarea activa:** T-03
- **Autorización de ejecución vigente:** T-03 (2026-11-30, bitácora fila 26)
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
| D-05 | Validación | a) invariantes en el dominio + DataAnnotations en los DTOs de request, sin librerías nuevas · b) FluentValidation | a) sin dependencias nuevas | b) FluentValidation: validadores en `application`, invocados por `CategoryService`; las invariantes del dominio (T-01) se mantienen como segunda barrera | T-03, T-05 | `SUPERSEDED` (por D-10, fila 25) | 2026-11-30 | Usuario |
| D-06 | Ruta y formato de errores | a) `/api/categories`, errores como ProblemDetails (RFC 9457), 409 por nombre duplicado · b) otra | a) estándar de ASP.NET Core | a) | T-05 | `APPROVED` | 2026-11-30 | Usuario |
| D-07 | Tests de integración | a) fuera de alcance: tests unitarios + prueba manual · b) `WebApplicationFactory` + Testcontainers MySQL · c) `WebApplicationFactory` + EF InMemory | a) b) añade Docker a los tests y paquetes; c) no valida el índice único | a) fuera de alcance | — | `APPROVED` | 2026-11-30 | Usuario |
| D-08 | Fechas UTC al leer de MySQL (Pomelo devuelve `Kind = Unspecified`) | a) `ValueConverter` en `CategoryConfiguration` con `DateTime.SpecifyKind(v, DateTimeKind.Utc)` al leer · b) no resolverlo ahora | a) no cambia tipo de columna ni SQL; queda en T-02 | a) | T-02 | `APPROVED` | 2026-11-30 | Usuario |
| D-09 | Regla de nombre duplicado frente a acentos (`Name` quedó en `utf8mb4_0900_ai_ci`, verificado en fila 18) | a) aceptar: duplicado = mismo nombre sin distinguir mayúsculas ni acentos · b) distinguir acentos (collation `_as_ci` + migración nueva, replanificar) | a) coincide con lo que ya aplica la base, sin cambios de esquema | a) | T-03, T-04 | `APPROVED` | 2026-11-30 | Usuario |
| D-10 | Arquitectura de `application` (reemplaza a D-05 en quién valida) | a) servicio `CategoryService` con varios métodos · b) interfaz de repositorio en `domain`; un caso de uso por operación (clase concreta, un solo `ExecuteAsync`); carpetas por tipo `Commands/`, `UseCases/`, `Validators/`, `Dtos/`; commands solo para Create/Update, Get/List/Delete con parámetros simples; requests HTTP en `src/api` convertidos en commands; FluentValidation sobre los commands, invocado por cada caso de uso; invariantes del dominio como segunda barrera | b) pedida por el usuario | b) | T-03, T-04, T-05 | `APPROVED` | 2026-11-30 | Usuario |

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
- **Estado:** `READY_FOR_REVIEW`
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
  - **Commit:** pendiente.

### T-04 — Repositorio EF Core
- **Estado:** `PENDING`
- **Objetivo:** implementar `domain.Categories.ICategoryRepository` sobre `AgoraDbContext`.
- **Alcance:** `CategoryRepository` (consultas de lectura con `AsNoTracking`, existencia de nombre, alta, guardado, borrado); traducir la violación del índice único (carrera entre dos altas) a `CategoryNameConflictException` (`domain`, D-10); registro en `AddInfrastructure`.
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
- **Alcance:** requests HTTP `CreateCategoryRequest`/`UpdateCategoryRequest` en `src/api/Contracts/Categories/` que el controller convierte en commands (el `id` de la ruta va al `UpdateCategoryCommand`) (D-10); `CategoriesController` (`[ApiController]`, ruta según D-06) que inyecta los 5 casos de uso, con los 5 endpoints del contrato de §3; mapeo de errores de los casos de uso a 400 (`ValidationProblem` con los errores de FluentValidation por campo)/404/409 con ProblemDetails; `GET` acepta `?isActive=` opcional (D-04); `AddControllers()`, `AddProblemDetails()`, `AddApplication()` y `MapControllers()` en `Program.cs`; peticiones de ejemplo en `api.http`.
- **Archivos previstos:** `src/api/Controllers/CategoriesController.cs`, `src/api/Contracts/Categories/CreateCategoryRequest.cs`, `UpdateCategoryRequest.cs` (nuevos), `src/api/Program.cs`, `src/api/api.http`.
- **Dependencias:** T-04
- **Decisiones requeridas:** D-04, D-06, D-10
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
  - (Revisor T-03) `ICategoryRepository.GetByIdAsync` debe devolver la entidad con seguimiento: Update/Delete la modifican y llaman a `SaveChangesAsync`. En T-04 usar `AsNoTracking` solo en `ListAsync` y `NameExistsAsync`.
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
| `76a9bb2` | T-01 |
| `6303970` | T-02 |
