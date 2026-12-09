# PRD-001 — Context: Administración de productos (CRUD)

## 1. Estado general

- **ID:** PRD-001 (propuesto por el agente: sin spec ni issue; sigue el estilo de CAT-001 y USR-001)
- **Modo:** normal (migración y cambio de modelo en `AgoraDbContext`, más autorización: áreas siempre en modo normal)
- **Estado del contexto:** `COMPLETED` (2026-12-09, bitácora fila 45)
- **Spec / brief:** sin spec — descripción del usuario ("el crud de productos") + respuestas del usuario del 2026-12-09
- **Área:** `src/domain`, `src/application`, `src/infrastructure` (incl. `Persistence/Migrations`), `src/api`, `tests/UnitTests`
- **Rama de trabajo:** `development`
- **Creado:** 2026-12-09
- **Última actualización:** 2026-12-09
- **Plan aprobado por el usuario:** sí (2026-12-09, bitácora fila 6); decisiones D-01 a D-07 aprobadas
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

### Estados

**Contexto:** `PLANNING` · `AWAITING_PLAN_APPROVAL` · `PLAN_APPROVED` · `IN_PROGRESS` · `BLOCKED` · `COMPLETED` (significados en la plantilla `sdd-planificacion/templates/context-template.md`).

**Tarea:** `PENDING` · `AUTHORIZED` · `IN_PROGRESS` · `READY_FOR_REVIEW` · `CHANGES_REQUESTED` · `APPROVED` (no autoriza la siguiente) · `BLOCKED` · `DESCOPED`.

## 2. Objetivo y alcance

### Objetivo
Exponer en la API la administración de productos (crear, listar, obtener por id, actualizar y eliminar), persistidos en MySQL con EF Core, siguiendo el mismo patrón por capas que Categories.

### Incluye
- Entidad `Product` con sus invariantes y su repositorio (interfaz en `domain`, implementación en `infrastructure`).
- Tabla `Products` con migración nueva: FK obligatoria a `Categories` e índice único en `Sku`.
- Casos de uso, commands, validadores y DTOs de productos; `ProductsController` y sus requests.
- Rechazar con 409 el borrado de una categoría que tiene productos (D-02).
- Tests unitarios (dominio, validadores, casos de uso) y sección de productos en `src/api/api.http`.

### No incluye
- Stock, impuestos, imágenes, variantes ni búsqueda o paginación (no pedidos).
- Filtrar la lista por categoría (no pedido; la lista solo filtra por `isActive`, igual que Categories).
- Proteger los endpoints de Categories ni emitir el rol en el token: eso es la tarea T2 pendiente de `docs/odd/tasks/admin-y-categorias-protegidas.md` (ver D-07).

### Restricciones
- Arquitectura por capas y reglas de `docs/contexts/_config.md` (un caso de uso = una clase con `ExecuteAsync`; commands solo en escrituras con cuerpo; migración generada con `dotnet ef`, nunca a mano).
- Solución mínima: sin abstracciones ni patrones que Categories no use (memoria `evitar-sobreingenieria`).

## 3. Fuentes consultadas

- **Brief:** ninguno.
- **Documentos indicados con @:** ninguno.
- **Archivos del proyecto leídos:** `CLAUDE.md`, `docs/contexts/_config.md`, `docs/contexts/CAT-001-context.md` (cabecera), `docs/odd/config.md`, `docs/odd/tasks/admin-y-categorias-protegidas.md`, `src/domain/Categories/*`, `src/application/Categories/**`, `src/application/Common/*`, `src/application/DependencyInjection.cs`, `src/api/Controllers/{ApiControllerBase,CategoriesController}.cs`, `src/api/Contracts/Categories/*`, `src/api/Program.cs`, `src/api/api.http`, `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Identity/{AppRoles,JwtTokenGenerator}.cs`, `src/infrastructure/Persistence/{AgoraDbContext,Configurations/CategoryConfiguration,Repositories/CategoryRepository}.cs`, `tests/UnitTests/Application/FakeCategoryRepository.cs` (cabecera).
- **Contratos e interfaces:** campos de `Product`, relación con categoría, acceso y unicidad → indicado por el usuario (2026-12-09, D-01 a D-04). Rutas, límites de longitud, precisión del precio, forma de la respuesta y códigos de error → **no verificado**: no hay spec; se proponen en D-05 y D-06 para que el usuario los apruebe. `/openapi/v1.json` no se consultó (la API no se ejecutó).
- **Material de referencia:** no aplica.

## 4. Estado actual verificado

> Fuente: lectura de código. No se ejecutó nada.

- Patrón a replicar: `Category` es una entidad con constructor privado, `Create`/`Update`/`Activate`/`Deactivate`, `Touch()` para `UpdatedAt` y constantes de longitud (`src/domain/Categories/Category.cs:5-72`). El repositorio expone `ListAsync(bool? isActive)`, `GetByIdAsync` con seguimiento, `Add`, `Remove` y `SaveChangesAsync` con dos excepciones de dominio (`src/domain/Categories/ICategoryRepository.cs:6-35`).
- `CategoryRepository.SaveChangesAsync` traduce `DbUpdateConcurrencyException` a "no encontrada" y la clave duplicada de MySQL (`MySqlErrorCode.DuplicateKeyEntry`) a conflicto (`src/infrastructure/Persistence/Repositories/CategoryRepository.cs:41-58`). El conflicto de Sku usaría el mismo mecanismo.
- Los controllers traducen `Result`/`Error` con `ToProblem` (`src/api/Controllers/ApiControllerBase.cs:12-20`); `Error.Validation` agrupa mensajes por campo (`src/application/Common/Result.cs`). Los casos de uso se registran a mano en `src/application/DependencyInjection.cs:12-18`; los validadores, por ensamblado (`:20`).
- `AgoraDbContext` aplica todas las `IEntityTypeConfiguration` del ensamblado (`src/infrastructure/Persistence/AgoraDbContext.cs:18`); solo falta el `DbSet<Product>`. Las fechas usan un `ValueConverter` a UTC (`CategoryConfiguration.cs:11-14`) que habría que repetir.
- **Hoy `CategoriesController` no tiene `[Authorize]`** (grep de `Authorize` solo encuentra `AuthController.cs:52`). El token **no incluye roles**: `JwtTokenGenerator.cs:28-33` solo emite `sub`, `email` y `jti`. Además `Program.cs:44` fija `MapInboundClaims = false` sin `RoleClaimType`. La tarea T2 de `docs/odd/tasks/admin-y-categorias-protegidas.md` (rol en el token + `[Authorize]` en categorías) figura `pending`. Existen `AppRoles.Admin` y el `AdminSeeder` (commit `c5d606d`).
- `DeleteCategoryUseCase` no contempla productos: con una FK de `Products` a `Categories`, borrar una categoría con productos lanzaría `DbUpdateException` y respondería 500 (`src/application/Categories/UseCases/DeleteCategoryUseCase.cs:6-29`).
- Tests existentes de categorías: `tests/UnitTests/Application/*Category*Tests.cs`, `FakeCategoryRepository.cs`, `tests/UnitTests/Domain/CategoryTests.cs`.

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | Campos del producto | — | — | `Id`, `Name`, `Sku`, `Price`, `Description`, `Barcode`, `CategoryId`, `IsActive`, `CreatedAt`, `UpdatedAt` | — | `APPROVED` | 2026-12-09 | Usuario |
| D-02 | Relación con categoría | Obligatoria · opcional · ninguna | Obligatoria | Obligatoria: todo producto lleva `CategoryId`; el alta falla si la categoría no existe; borrar una categoría con productos se rechaza con 409 | — | `APPROVED` | 2026-12-09 | Usuario |
| D-03 | Acceso | GET público + escritura Admin · todo público · todo con token | GET público + escritura Admin | GET público; POST, PUT y DELETE solo `Admin` (la forma de lograrlo está en D-07) | — | `APPROVED` | 2026-12-09 | Usuario |
| D-04 | Unicidad | Solo Sku · solo Name · nada | Solo Sku | Solo `Sku`, sin distinguir mayúsculas ni acentos (collation, como `Category.Name`); `Name` puede repetirse | — | `APPROVED` | 2026-12-09 | Usuario |
| D-05 | Límites, obligatoriedad y forma de la API | a) lo propuesto abajo · b) otros valores | a) | a) lo propuesto abajo, sin cambios | — | `APPROVED` | 2026-12-09 | Usuario |
| D-06 | Validación de la categoría al crear/actualizar | a) 400 con error en `categoryId` si no existe, y se permite una categoría inactiva · b) 404 · c) 400 y además exigir categoría activa | a) | c) 400 con error en `categoryId` si la categoría no existe **o está inactiva**. Matiz aprobado el 2026-12-09 (fila 26): se valida al crear y, al actualizar, solo si cambia `categoryId`; si no cambia, no se vuelve a exigir (se pueden editar los demás campos aunque la categoría se haya desactivado) | — | `APPROVED` | 2026-12-09 | Usuario |
| D-07 | Cómo cumplir "escritura solo Admin" si el token aún no lleva el rol | a) hacer primero la T2 de ODD y luego poner `[Authorize(Roles = AppRoles.Admin)]` en T-04 · b) publicar los endpoints de productos abiertos y protegerlos junto con Categories en la T2 de ODD · c) incluir el rol en el token dentro de este trabajo | a) | a) la T2 de ODD se hace antes de T-04; T-04 pone `[Authorize(Roles = AppRoles.Admin)]` en POST/PUT/DELETE | T-04 (hasta que la T2 de ODD esté hecha) | `APPROVED` | 2026-12-09 | Usuario |
| D-08 | Reglas de texto de los validadores de application (patrón repetido en `CategoryRules`, `UserRules` y el `ProductRules` nuevo) | a) solo `ProductRules` siguiendo el patrón, sin tocar código existente · b) helper compartido en `application/Common` (`RequiredText`/`OptionalText` sobre `IRuleBuilder`) usado por `ProductRules` y por `CategoryRules` (con la regresión de `CategoryValidatorsTests`); `UserRules` queda fuera | b), igual que se hizo en domain con `TextRules` | b) helper compartido en `application/Common` usado por `ProductRules` y por `CategoryRules` (con la regresión de `CategoryValidatorsTests`); `UserRules` queda fuera | T-03 | `APPROVED` | 2026-12-09 | Usuario |

**D-05 aprobada** (nada de esto lo dio la spec; lo propuso el agente y lo aprobó el usuario):

- `Name`: obligatorio, máx. 100 (igual que Category). `Description`: opcional, máx. 500.
- `Sku`: obligatorio, máx. 50, recortado de espacios. `Barcode`: opcional, máx. 50 (no único, por D-04).
- `Price`: obligatorio, ≥ 0, hasta 2 decimales y máximo 9,999,999.99 (`decimal(10,2)`).
- Rutas: `GET/POST /api/products`, `GET/PUT/DELETE /api/products/{id}`. JSON en camelCase.
- Respuesta: `id, name, sku, price, description, barcode, categoryId, isActive, createdAt, updatedAt`. No incluye el nombre de la categoría.
- Alta: el producto nace activo (como Category). `PUT` reemplaza todos los campos e `isActive` es obligatorio.
- Lista: filtro opcional `?isActive=`, ordenada por `name`.
- Errores: 400 validación, 404 no existe, 409 `Sku` duplicado. Borrado físico (204), como Categories.

## 6. Plan de tareas

### T-01 — Dominio de productos
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 16)
- **Objetivo:** entidad `Product` con sus invariantes y el contrato de persistencia.
- **Alcance:** `Product` (`Create`, `Update`, `Activate`, `Deactivate`), constantes de longitud, `IProductRepository` (`ListAsync`, `GetByIdAsync`, `SkuExistsAsync`, `Add`, `Remove`, `SaveChangesAsync`), `ProductSkuConflictException` y `ProductNotFoundException`. Tests unitarios primero (TDD).
- **Archivos previstos:** `src/domain/Products/{Product,IProductRepository,ProductSkuConflictException,ProductNotFoundException}.cs`, `tests/UnitTests/Domain/ProductTests.cs`. Ampliado el 2026-12-09 (bitácora filas 11-12): `src/domain/Common/TextRules.cs` (helper compartido) y `src/domain/Categories/Category.cs` (pasa a usarlo, mismos mensajes).
- **Dependencias:** ninguna
- **Decisiones requeridas:** D-05
- **Criterios de aceptación:**
  - [x] `Create` devuelve un producto activo, con `Id` nuevo, `CreatedAt` en UTC, textos recortados y `Description`/`Barcode` vacíos como nulos.
  - [x] `Create` y `Update` lanzan `DomainException` si falta el nombre o el Sku, si algún texto supera su límite o si el precio es negativo, tiene más de 2 decimales o supera el máximo.
  - [x] `Update` no deja la entidad a medio cambiar si una validación falla y fija `UpdatedAt`; `Activate`/`Deactivate` son idempotentes.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx` (0 errores, 0 advertencias)
  - [x] `dotnet format Agora.slnx --verify-no-changes` (fallas preexistentes conocidas en `Program.cs` según `_config.md`)
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~ProductTests"`
  - [x] Regresión de Category (agregada el 2026-12-09): `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` antes y después de tocar `Category.cs`
  - [x] Revisor genérico de `sdd-verificacion` (hecho en la sesión principal, no como subagente independiente; ver Resultado)
- **Resultado:**
  - **Hecho:** entidad `Product` (`Create`, `Update`, `Activate`, `Deactivate`) con las invariantes de D-05: nombre y Sku obligatorios (máx. 100 y 50), descripción y código de barras opcionales (máx. 500 y 50; vacíos → nulos), precio ≥ 0, hasta 2 decimales y máximo 9,999,999.99; textos recortados; `Update` valida todo antes de asignar. Contrato `IProductRepository` (`ListAsync`, `GetByIdAsync`, `SkuExistsAsync`, `Add`, `Remove`, `SaveChangesAsync`) y excepciones `ProductSkuConflictException` y `ProductNotFoundException`. Tests escritos primero.
  - **Archivos:** creados `src/domain/Products/{Product,IProductRepository,ProductSkuConflictException,ProductNotFoundException}.cs`, `tests/UnitTests/Domain/ProductTests.cs` · modificados ninguno del proyecto (solo este contexto) · eliminados ninguno.
  - **Verificaciones:**
    - RED: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~ProductTests"` antes de implementar → no compila (`domain.Products` / `Product` inexistentes, CS0234 y CS0246) → observado.
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores).
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (sin salida).
    - `dotnet test Agora.slnx --filter "FullyQualifiedName~ProductTests"` → `PASS` (40/40).
    - Regresión: `dotnet test Agora.slnx` → `PASS` (UnitTests 130/130, IntegrationTests 1/1; los 90 anteriores siguen en verde). La tarea no modificó código existente.
    - Revisor genérico (`references/revisor-generico.md`) → `PASS` con 2 menores, **hecho por el agente en la sesión principal, sin subagente**: no es una revisión independiente. Menores introducidos: (a) `Product.PriceDecimals` es `public` pero solo se usa dentro de la clase; (b) `ProductTests` repite `System.Globalization.CultureInfo.InvariantCulture` en vez de un `using`. No se corrigieron.
  - **Limitaciones / desvíos:** ninguno respecto al plan. Un ajuste dentro de la tarea: los mensajes de `DomainException` del precio máximo usan cultura invariante para que no cambien con la configuración regional. No se valida `CategoryId == Guid.Empty` en el dominio (no estaba en los criterios); T-03 comprobará que la categoría exista.
  - **Cambios del 2026-12-09 (filas 11-15):** se creó `src/domain/Common/TextRules.cs` (`internal`, `Required` y `Optional`) y `Category.cs` y `Product.cs` lo usan; `Category.cs` pasó de 107 a unas 80 líneas y `Product.cs` perdió sus dos helpers privados. Los mensajes de `DomainException` de Category son los mismos (`{label} es obligatorio.` / `{label} no puede superar N caracteres.` con las etiquetas "El nombre de la categoría" y "La descripción de la categoría"). Verificaciones de esta pasada: regresión `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` → 54/54 `PASS` antes y después; `ProductTests` 40/40 `PASS`; build 0/0 `PASS`; `dotnet format --verify-no-changes` `PASS`; suite completa 130/130 + 1/1 `PASS`. Los mensajes se compararon leyendo el diff, no con un test (ningún test los comprueba). Archivos de esta pasada: creado `src/domain/Common/TextRules.cs`; modificados `src/domain/Categories/Category.cs`, `src/domain/Products/Product.cs`. El menor (a) del revisor queda resuelto: `PriceDecimals` y `PriceMax` los usará la validación de T-03.
  - **Commit:** `f7eea76` (observado con `git log` el 2026-12-09, fila 18; el commit también incluye este contexto y `admin-y-categorias-protegidas.md`)

### T-02 — Persistencia y migración
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 22)
- **Objetivo:** tabla `Products` en MySQL y repositorio EF Core.
- **Alcance:** `DbSet<Product>`, `ProductConfiguration` (precisión del precio, FK obligatoria a `Categories` con borrado restringido, índice único en `Sku`, conversor UTC), migración `AddProducts` generada con `dotnet ef`, `ProductRepository` (misma traducción de errores de MySQL que `CategoryRepository`) y su registro en `DependencyInjection`.
- **Archivos previstos:** `src/infrastructure/Persistence/{AgoraDbContext.cs,Configurations/ProductConfiguration.cs,Repositories/ProductRepository.cs}`, `src/infrastructure/Persistence/Migrations/*_AddProducts*.cs` y `AgoraDbContextModelSnapshot.cs`, `src/infrastructure/DependencyInjection.cs`.
- **Dependencias:** T-01
- **Decisiones requeridas:** D-05
- **Nota para esta tarea:** `CategoryConfiguration` define un `UtcConverter` privado (`src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs:11-14`) que `ProductConfiguration` necesita igual. Decidir al autorizar T-02 si se comparte (tocaría `CategoryConfiguration`, sin cambio de esquema) o se repite.
- **Criterios de aceptación:**
  - [x] La migración solo crea `Products` (columnas, FK a `Categories` sin cascada, índice único `IX_Products_Sku`); no toca otras tablas.
  - [x] `dotnet ef migrations list` muestra la migración y el modelo no tiene cambios pendientes.
  - [x] El script SQL de la migración (`dotnet ef migrations script`) coincide con lo previsto.
- **Verificaciones requeridas:**
  - [x] Build y formato como en T-01
  - [x] `dotnet ef migrations list` y revisión del script SQL
  - [x] Aplicar la migración en la base **local** (`docker compose up -d`) — solo con autorización explícita del usuario
  - [x] Revisor genérico (hecho en la sesión principal, no como subagente; ver Resultado)
- **Resultado:**
  - **Hecho:** `DbSet<Product>` en `AgoraDbContext`; `ProductConfiguration` (tabla `Products`, `Sku` único, `Price` `decimal(10,2)`, límites de texto de D-05, FK obligatoria a `Categories` con `OnDelete(Restrict)`, conversor UTC); `ProductRepository` con la misma traducción de errores de MySQL que `CategoryRepository` (clave duplicada → `ProductSkuConflictException`; `DbUpdateConcurrencyException` → `ProductNotFoundException`); registro de `IProductRepository` en `DependencyInjection`; migración `20261209134540_AddProducts` generada con `dotnet ef migrations add AddProducts --project src/infrastructure --startup-project src/api --output-dir Persistence/Migrations`.
  - **Archivos:** creados `src/infrastructure/Persistence/Configurations/ProductConfiguration.cs`, `src/infrastructure/Persistence/Repositories/ProductRepository.cs`, `src/infrastructure/Persistence/Migrations/20261209134540_AddProducts.cs`, `src/infrastructure/Persistence/Migrations/20261209134540_AddProducts.Designer.cs` · modificados `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Persistence/Migrations/AgoraDbContextModelSnapshot.cs` (+58 líneas, 0 borradas) · eliminados ninguno.
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores).
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (sin salida).
    - `dotnet ef migrations list --project src/infrastructure --startup-project src/api --no-build` → `PASS`: muestra `20261209134540_AddProducts` tras las tres anteriores (sin acceso a la base, así que no marca cuáles están aplicadas).
    - `dotnet ef migrations has-pending-model-changes ...` → `PASS` ("No changes have been made to the model since the last migration").
    - `dotnet ef migrations script 20261201162617_AddIdentity 20261209134540_AddProducts ...` → `PASS`: un solo `CREATE TABLE Products` (columnas de D-05, `PK_Products`, `FK_Products_Categories_CategoryId ... ON DELETE RESTRICT`), `IX_Products_CategoryId` e `IX_Products_Sku` único, y la fila de `__EFMigrationsHistory`; sin cambios a otras tablas. La migración solo tiene un `DropTable("Products")`, en `Down`.
    - Regresión: `dotnet test Agora.slnx` → `PASS` (UnitTests 130/130, IntegrationTests 1/1).
    - Aplicar la migración en la base local → `PASS` (autorizado por el usuario el 2026-12-09, fila 23): `dotnet ef migrations list` mostraba solo `AddProducts` pendiente; `dotnet ef database update --project src/infrastructure --startup-project src/api --no-build` → "Done."; después las cuatro migraciones figuran aplicadas. `SHOW CREATE TABLE Products` coincide con el script: columnas de D-05, `Sku` `utf8mb4_0900_ai_ci`, `UNIQUE KEY IX_Products_Sku`, `FK_Products_Categories_CategoryId ... ON DELETE RESTRICT`.
    - Prueba del `ProductRepository` real contra la base local → `PASS` (17 comprobaciones, programa desechable fuera del repo: `/tmp/claude-1000/s/181545281961/scratchpad/repocheck/`): `GetById` devuelve todos los campos; `CreatedAt` vuelve como UTC; `SkuExistsAsync` es verdadero con distinta capitalización y sin acentos, falso al excluir el propio id; un Sku repetido (otra capitalización y sin acento) lanza `ProductSkuConflictException`; dos productos con el mismo nombre se permiten; `Update` persiste nombre, precio, categoría, estado y `UpdatedAt`; `ListAsync` filtra por `isActive` y ordena por nombre; un `Update` a un Sku ajeno lanza `ProductSkuConflictException`; insertar con categoría inexistente falla por la FK; borrar la categoría con productos falla (`RowIsReferenced2`); borrar un producto ya borrado lanza `ProductNotFoundException`; los datos de prueba se borraron.
    - Revisor genérico → `PASS` con 3 menores, **hecho por el agente en la sesión principal, sin subagente**: no es independiente. Menores: (a) si otra petición borra la categoría entre la comprobación de T-03 y el guardado, MySQL lanza una violación de FK (`NoReferencedRow2`) que `ProductRepository` no traduce y sería un 500; es una carrera improbable y `CategoryRepository` tiene la misma clase de hueco; (b) el `UtcConverter` está repetido en `ProductConfiguration` y `CategoryConfiguration`; (c) la unicidad del Sku sin distinguir mayúsculas y acentos depende de la collation de la base: comprobada después contra la base local (`utf8mb4_0900_ai_ci`), ver las verificaciones de arriba.
  - **Limitaciones / desvíos:** el `UtcConverter` se repitió en `ProductConfiguration` en lugar de compartirse, porque compartirlo toca `CategoryConfiguration` (fuera del alcance); queda como seguimiento si el usuario lo pide (fila 17). La migración quedó aplicada en la base local `agora-mysql` (efecto buscado); no en ningún otro entorno.
  - **Commit:** `9c90338` (observado con `git log` el 2026-12-09, fila 28; incluye este contexto)

### T-03 — Casos de uso y validación
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 32)
- **Objetivo:** la lógica de aplicación de los cinco endpoints.
- **Alcance:** `CreateProductCommand`, `UpdateProductCommand`, `ProductResponse`, `ProductErrors`, reglas y validadores, y los casos de uso `Create`, `Update`, `Delete`, `GetById` y `List`. Crear y actualizar comprueban la categoría con `ICategoryRepository.GetByIdAsync` (según D-06) y el Sku con `SkuExistsAsync` y con `ProductSkuConflictException`. Registro en `DependencyInjection`. Tests con un `FakeProductRepository` (TDD).
- **Archivos previstos:** `src/application/Products/{Commands,Dtos,UseCases,Validators}/*.cs`, `src/application/DependencyInjection.cs`, `src/application/Common/` (helper de reglas de texto, D-08) y `src/application/Categories/Validators/CategoryRules.cs` (pasa a usarlo, mismos mensajes), `tests/UnitTests/Application/{FakeProductRepository,ProductValidatorsTests,CreateProductUseCaseTests,UpdateProductUseCaseTests,DeleteProductUseCaseTests,GetProductByIdUseCaseTests,ListProductsUseCaseTests}.cs`.
- **Dependencias:** T-01
- **Decisiones requeridas:** D-05, D-06, D-08 (las tres `APPROVED`)
- **Notas para esta tarea** (pedidas por el usuario el 2026-12-09, filas 11-12):
  - `TextRules` de domain es `internal`: application no puede usarlo. Los validadores deben medir con las constantes públicas `Product.NameMaxLength`, `SkuMaxLength`, `DescriptionMaxLength`, `BarcodeMaxLength`, `PriceMax` y `PriceDecimals`, y repetir los mensajes del dominio ("El nombre del producto es obligatorio.", etc.) para que validador y entidad digan lo mismo.
  - Las longitudes se miden después de `Trim()`, igual que en `CategoryRules`; el campo puede llegar `null` (falta en el JSON), así que `Must` debe tolerarlo.
  - El precio se valida con tres reglas (≥ 0, ≤ `PriceMax`, a lo sumo `PriceDecimals` decimales); el command lo recibe como `decimal?` para detectar que falta.
  - Patrón repetido hoy en `CategoryRules` (`src/application/Categories/Validators/CategoryRules.cs`) y `UserRules` (`src/application/Users/Validators/UserRules.cs:25,30`): D-08 = b), helper compartido usado por `ProductRules` y `CategoryRules`; `UserRules` no se toca.
  - Antes de `SkuExistsAsync` se recorta el Sku (`command.Sku.Trim()`), como con el nombre de Category.
  - D-06 (matiz resuelto, fila 26): al crear se exige que la categoría exista y esté activa; al actualizar solo si cambia `categoryId`.
- **Criterios de aceptación:**
  - [x] Datos inválidos → error de validación por campo, sin llamar al repositorio.
  - [x] Categoría inexistente o inactiva → error de validación en `categoryId` (D-06); Sku repetido (comprobación o conflicto al guardar) → conflicto; producto inexistente → no encontrado (incluido el borrado concurrente).
  - [x] `Update` conserva `Id` y `CreatedAt`; `List` filtra por `isActive` y ordena por nombre.
- **Verificaciones requeridas:**
  - [x] Build y formato como en T-01
  - [x] Regresión: `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` antes de tocar `CategoryRules` y `DependencyInjection`, y otra vez después
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~Product"`
  - [x] Revisor genérico (hecho en la sesión principal, no como subagente; ver Resultado)
- **Resultado:**
  - **Hecho:** capa de aplicación de productos. Commands `CreateProductCommand` y `UpdateProductCommand` (`Price`, `CategoryId` e `IsActive` nullable para que el validador detecte que faltan), `ProductResponse`, `ProductErrors`, validadores con las reglas de D-05 y los mismos mensajes del dominio, y los cinco casos de uso (`Create`, `Update`, `Delete`, `GetById`, `List`) registrados en `DependencyInjection`. Categoría (D-06): al crear debe existir y estar activa; al actualizar solo si cambia `categoryId`; si falla, error de validación en el campo `CategoryId`. SKU: se recorta, se comprueba con `SkuExistsAsync` y también se traduce `ProductSkuConflictException` al guardar. D-08 b): helper `TextValidationRules` (`RequiredText`/`OptionalText`) en `application/Common`, usado por `ProductRules` y por `CategoryRules` (mismos mensajes); `UserRules` no se tocó. Tests escritos primero.
  - **Archivos:** creados `src/application/Common/TextValidationRules.cs`, `src/application/Products/Commands/{CreateProductCommand,UpdateProductCommand}.cs`, `src/application/Products/Dtos/ProductResponse.cs`, `src/application/Products/UseCases/{ProductErrors,ProductCategoryCheck,CreateProductUseCase,UpdateProductUseCase,DeleteProductUseCase,GetProductByIdUseCase,ListProductsUseCase}.cs`, `src/application/Products/Validators/{ProductRules,CreateProductCommandValidator,UpdateProductCommandValidator}.cs`, `tests/UnitTests/Application/{FakeProductRepository,ProductValidatorsTests,CreateProductUseCaseTests,UpdateProductUseCaseTests,DeleteProductUseCaseTests,GetProductByIdUseCaseTests,ListProductsUseCaseTests}.cs` · modificados `src/application/Categories/Validators/CategoryRules.cs`, `src/application/DependencyInjection.cs` · eliminados ninguno.
  - **Verificaciones:**
    - Regresión antes de tocar `CategoryRules` y `DependencyInjection`: `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` → 54/54 `PASS`.
    - RED: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~Product"` antes de implementar → no compila (`application.Products` inexistente, CS0234 y CS0246) → observado.
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores).
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (sin salida).
    - `dotnet test Agora.slnx --filter "FullyQualifiedName~Product"` → `PASS` (91/91: 40 de dominio de T-01 y 51 nuevos de aplicación).
    - Regresión después: `--filter "FullyQualifiedName~Category"` → `PASS` 60/60 (los 54 originales más 6 nuevos cuyo nombre contiene "Category"); los validadores de Category siguen con los mismos mensajes (comparados leyendo el diff, ningún test los comprueba).
    - Suite completa: `dotnet test Agora.slnx` → `PASS` (UnitTests 181/181, IntegrationTests 1/1; los 130 anteriores siguen en verde).
    - Revisor genérico → `PASS` con 3 menores, **hecho por el agente en la sesión principal, sin subagente**: no es independiente. Menores introducidos: (a) `ProductErrors.CategoryError` usa `nameof(CreateProductCommand.CategoryId)` también para la actualización (el nombre del campo es el mismo en ambos commands); (b) los tests repiten `System.Globalization.CultureInfo` completo en vez de un `using`; (c) `ProductCategoryCheck` lee la categoría con `GetByIdAsync` de `ICategoryRepository`, que usa seguimiento de cambios: es inocuo porque no se modifica, y evita agregar un método al repositorio. No se corrigieron.
  - **Limitaciones / desvíos:** el único límite de la tarea sigue siendo la carrera categoría borrada entre la comprobación y el guardado (FK, 500 si ocurre; menor (a) de T-02). Nada de esta tarea se probó con la API ni con la base: eso es T-04.
  - **Commit:** `aaa2fc0` (observado con `git log` el 2026-12-09, fila 39; un solo commit con T-03 y T-04, 28 archivos, incluye este contexto)

### T-04 — Endpoints HTTP
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 37)
- **Objetivo:** exponer el CRUD en `/api/products` con el acceso de D-03.
- **Alcance:** `ProductsController`, `CreateProductRequest`, `UpdateProductRequest` (campos nullable donde el patrón lo hace) y la sección de productos en `api.http`. La protección `[Authorize(Roles = AppRoles.Admin)]` en POST/PUT/DELETE se hace según D-07.
- **Archivos previstos:** `src/api/Controllers/ProductsController.cs`, `src/api/Contracts/Products/*.cs`, `src/api/api.http`.
- **Dependencias:** T-02, T-03 y, fuera de este contexto, la T2 de `docs/odd/tasks/admin-y-categorias-protegidas.md` (rol `Admin` en el token), por D-07
- **Decisiones requeridas:** D-05, D-07
- **Criterios de aceptación:**
  - [x] Los cinco endpoints responden con los códigos de D-05 y errores como `ProblemDetails` (camelCase en las claves de validación).
  - [x] `/openapi/v1.json` documenta los endpoints y las respuestas.
  - [x] El acceso queda según D-07 (sin token, con token sin rol `Admin` y con token de admin, si D-07 = a).
- **Verificaciones requeridas:**
  - [x] Build y formato como en T-01
  - [x] Prueba manual (usuario o agente con la base local): `docker compose up -d` → `dotnet run --project src/api` → flujo de `api.http` y `/scalar`
  - [x] `dotnet test Agora.slnx` completo
  - [x] Revisor genérico (hecho en la sesión principal, no como subagente; ver Resultado)
- **Resultado:**
  - **Hecho:** `ProductsController` en `api/products` con los cinco endpoints. `GET` (lista con `?isActive=` y por id) públicos; `POST`, `PUT` y `DELETE` con `[Authorize(Roles = AppRoles.Admin)]` (D-03 y D-07), con sus respuestas 400, 401, 403, 404 y 409 documentadas. `CreateProductRequest` y `UpdateProductRequest` (campos nullable para que los reporte FluentValidation; el controller los convierte en commands). Sección "Productos" en `api.http` (crea su propia categoría y usa el `@adminToken` de la sección de categorías).
  - **Archivos:** creados `src/api/Controllers/ProductsController.cs`, `src/api/Contracts/Products/{CreateProductRequest,UpdateProductRequest}.cs` · modificados `src/api/api.http` · eliminados ninguno.
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores).
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (sin salida).
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 181/181, IntegrationTests 1/1).
    - Prueba manual real, hecha por el agente con la API (`dotnet run --no-build --project src/api`, puerto 5050 por `launchSettings.json`) y la base local `agora-mysql`, con un admin de prueba (`ADMIN_*` por variable de entorno) y un usuario sin rol → `PASS` (40 comprobaciones). Acceso: POST/PUT/DELETE sin token → 401 y con usuario sin rol → 403 (ambos `application/problem+json`); GET lista y por id sin token → 200. Crear: 201 con `Location`; el mismo Sku con otra capitalización y sin acento → 409 "Ya existe un producto con ese SKU."; el mismo nombre con otro Sku → 201; categoría inexistente → 400 `errors.categoryId` "La categoría no existe."; categoría inactiva → 400 "La categoría está inactiva."; cuerpo `{}` → 400 con errores camelCase (`name`, `sku`, `price`, `categoryId`); precio negativo → 400; precio 10000000 → 400 "no puede superar 9999999.99.". Listar: lista y `?isActive=false` funcionan. Actualizar: 200 (desactiva y vacía descripción y código de barras, con `updatedAt`); id inexistente → 404; Sku de otro producto → 409; cambiar a categoría inactiva → 400; cambiar a categoría válida → 200; sin `isActive` → 400 `errors.isActive`; **misma categoría ya inactiva → 200 (matiz de D-06)**. Borrar: 204; segundo borrado → 404; GET posterior → 404. OpenAPI: `security: Bearer` y 401/403 solo en POST, PUT y DELETE de `/api/products`; los GET sin `security`.
    - Revisor genérico → `PASS` con 3 menores, **hecho por el agente en la sesión principal, sin subagente**: no es independiente. Menores: (a) las respuestas de POST y PUT devuelven el precio como se envió (`3`) y el GET lo devuelve con la escala guardada (`3.00`): son el mismo número, solo cambia el formato JSON; (b) la sección de productos de `api.http` depende de `@adminToken`, así que hay que ejecutar antes el login de la sección de categorías y tener `@adminEmail`/`@adminPassword` ajustados; (c) la prueba manual la hizo el agente, no el usuario (el plan lo permitía). No se corrigieron.
  - **Limitaciones / desvíos:** `DELETE /api/categories/{id}` de una categoría con productos responde hoy **500** (observado en la prueba): lo corrige T-05. La carrera categoría borrada entre la comprobación y el guardado sigue igual (menor (a) de T-02). Datos de prueba que quedan en la base local: el admin `p4-1796824933@agora.test` y el usuario `p4u-1796824933@agora.test`; los productos y categorías de prueba se borraron. Scratch: `/tmp/claude-1000/s/181545281961/scratchpad/t04/` (`check.sh`, `api.log`). API y contenedor `agora-mysql` detenidos.
  - **Commit:** `aaa2fc0` (observado con `git log` el 2026-12-09, fila 39; un solo commit con T-03 y T-04, 28 archivos, incluye este contexto)

### T-05 — Borrar categoría con productos → 409
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 43)
- **Objetivo:** que borrar una categoría con productos devuelva 409 y no 500 (D-02).
- **Alcance:** `CategoryInUseException`, captura del error de FK de MySQL en `CategoryRepository.SaveChangesAsync`, manejo en `DeleteCategoryUseCase` con `CategoryErrors.InUse()`, y un test en `DeleteCategoryUseCaseTests` con el flag correspondiente en `FakeCategoryRepository`. Se agrega a `CategoriesController.Delete` el `ProducesResponseType` 409 y un caso en `api.http`.
- **Archivos previstos:** `src/domain/Categories/CategoryInUseException.cs`, `src/domain/Categories/ICategoryRepository.cs` (doc), `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, `src/application/Categories/UseCases/{CategoryErrors,DeleteCategoryUseCase}.cs`, `src/api/Controllers/CategoriesController.cs`, `src/api/api.http`, `tests/UnitTests/Application/{FakeCategoryRepository,DeleteCategoryUseCaseTests}.cs`.
- **Dependencias:** T-02
- **Decisiones requeridas:** ninguna
- **Nota para esta tarea** (observada en la verificación de T-02): MySQL rechaza el borrado de una categoría con productos con `MySqlErrorCode.RowIsReferenced2` envuelto en una `DbUpdateException`; es el error que `CategoryRepository.SaveChangesAsync` debe traducir.
- **Criterios de aceptación:**
  - [x] Borrar una categoría con productos → 409 con mensaje claro y la categoría sigue existiendo.
  - [x] Borrar una categoría sin productos sigue devolviendo 204; borrar una inexistente, 404.
- **Verificaciones requeridas:**
  - [x] Regresión: `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` **antes** de modificar
  - [x] Build y formato como en T-01
  - [x] Prueba manual contra la base local: crear categoría + producto → `DELETE` de la categoría → 409
  - [x] Revisor genérico (hecho en la sesión principal, no como subagente; ver Resultado)
- **Resultado:**
  - **Hecho:** borrar una categoría que tiene productos responde 409 "No se puede eliminar la categoría porque tiene productos asociados." en lugar de 500. `CategoryRepository.SaveChangesAsync` traduce la `DbUpdateException` con `MySqlErrorCode.RowIsReferenced2` a la nueva `CategoryInUseException`; `DeleteCategoryUseCase` la convierte en `CategoryErrors.InUse()` (conflicto); `CategoriesController.Delete` documenta el 409; `api.http` tiene el caso. La categoría y sus productos no se tocan.
  - **Archivos:** creados `src/domain/Categories/CategoryInUseException.cs` · modificados `src/domain/Categories/ICategoryRepository.cs` (doc), `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, `src/application/Categories/UseCases/{CategoryErrors,DeleteCategoryUseCase}.cs`, `src/api/Controllers/CategoriesController.cs`, `src/api/api.http`, `tests/UnitTests/Application/{FakeCategoryRepository,DeleteCategoryUseCaseTests}.cs` · eliminados ninguno.
  - **Verificaciones:**
    - Regresión antes de modificar: `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` → 60/60 `PASS`.
    - RED: test `CategoryWithProducts_ReturnsConflict` y flag `ThrowInUseOnSave` antes de implementar → no compila (`CategoryInUseException` inexistente, CS0246) → observado.
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores).
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (sin salida).
    - Regresión después: `--filter "FullyQualifiedName~Category"` → `PASS` 61/61 (los 60 anteriores y el nuevo).
    - Suite completa: `dotnet test Agora.slnx` → `PASS` (UnitTests 182/182, IntegrationTests 1/1).
    - Prueba manual real, hecha por el agente con la API y la base local → `PASS` (15 comprobaciones): categoría + producto → `DELETE` de la categoría como admin → 409 `application/problem+json` con el mensaje; la categoría y el producto siguen existiendo (GET 200); sin token 401 y usuario sin rol 403; una categoría sin productos se borra (204); una inexistente da 404; tras borrar el producto, la categoría se borra (204) y el GET posterior da 404; `/openapi/v1.json` muestra para `DELETE /api/categories/{id}` `security: Bearer` y las respuestas 204, 401, 403, 404 y 409.
    - Revisor genérico → `PASS` con 2 menores, **hecho por el agente en la sesión principal, sin subagente**: no es independiente. Menores: (a) la traducción solo cubre `RowIsReferenced2` (1451, el código observado en T-02 y en esta prueba); no se tradujo `RowIsReferenced` (1217) porque MySQL no lo emite aquí; (b) la carrera de un producto creado entre la lectura de la categoría y el borrado queda cubierta por la misma FK (da 409), mientras la inversa (categoría borrada durante el alta de un producto) sigue sin traducirse (menor (a) de T-02). No se corrigieron.
  - **Limitaciones / desvíos:** ninguno respecto al plan. Datos de prueba que quedan en la base local: el admin `p5-1796825202@agora.test` y el usuario `p5u-1796825202@agora.test`; categorías y productos de prueba borrados. Scratch: `/tmp/claude-1000/s/181545281961/scratchpad/t05/`. API y contenedor `agora-mysql` detenidos.
  - **Commit:** `fda97df` (informado por el usuario el 2026-12-09, fila 46; contiene este contexto en el estado previo al cierre)

## 7. Impacto y riesgos

- **Tipo de cambio:** mixto (aditivo, más un ajuste menor al borrado de categorías en T-05).
- **Archivos que NO cambian:** `Category.cs`, `ICategoryRepository` (salvo la documentación en T-05), `CategoryConfiguration`, migraciones existentes, Identity/JWT y `Program.cs`.
- **Tests que pueden fallar:** `DeleteCategoryUseCaseTests` y las clases que usan `FakeCategoryRepository` (T-05 agrega un miembro al fake; no debería romper nada, se corre la regresión antes).
- **Dependencias externas afectadas:** `GET/POST/PUT/DELETE /api/categories` solo en el 409 nuevo del borrado.
- **Riesgos:**
  - **Admin-only sin rol en el token:** hoy `[Authorize(Roles = "Admin")]` rechazaría con 403 incluso al admin sembrado → D-07.
  - **Migración:** es una tabla nueva, así que no pone en riesgo datos existentes; se aplica solo en la base local y con autorización.
  - **Collation del Sku:** la unicidad sin distinguir mayúsculas depende de la collation de la columna (igual que `Categories.Name`); se verifica contra la base real en T-04, no con el fake.
  - **FK con borrado restringido:** si más adelante se quiere borrar categorías "en cascada", hará falta otra migración.
- **Observaciones fuera de alcance (no tocar sin pedirlo):**
  - (Resuelta el 2026-12-09, commit `d583e4c`) Los endpoints de Categories ya exigen rol `Admin` para escribir.
  - `src/api/api.http` conserva un `GET /weatherforecast/` que ya no existe en la API.
  - `docs/odd/tasks/admin-y-categorias-protegidas.md` está en la rama con T2 pendiente; no se modifica desde este contexto.

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-12-09 | — | `PLANNING` | Contexto creado a partir de la petición "el crud de productos". Las decisiones D-01 a D-04 las respondió el usuario con 4 preguntas | `docs/contexts/PRD-001-context.md` | Se leyó el código de Categories, Identity/JWT, la configuración SDD y ODD (ver §3). No se ejecutó nada | Agente | — |
| 2 | 2026-12-09 | — | `DECISION` | D-05 aprobada: opción a), los límites y la forma de la API propuestos, sin cambios | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 3 | 2026-12-09 | — | `DECISION` | D-06 aprobada: opción c) (400 en `categoryId` si la categoría no existe o está inactiva). Distinta de la recomendación del agente (a) | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 4 | 2026-12-09 | T-04 | `DECISION` | D-07 aprobada: opción a). T-04 queda condicionada a que la T2 de ODD (rol en el token) esté hecha; se agregó como dependencia externa de T-04. No es un cambio de alcance | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 5 | 2026-12-09 | — | `SCOPE_CHANGE` | Menor: PRD-001 queda en pausa mientras se cierra la T2 de ODD (orden del usuario: "sí, retoma ODD y haz la T2"). No hay tarea autorizada ni plan aprobado; D-01 a D-07 siguen aprobadas | `docs/odd/tasks/admin-y-categorias-protegidas.md` | — | Usuario | — |
| 6 | 2026-12-09 | — | `PLAN_APPROVED` | El usuario aprueba el plan. Orden literal: "ok ahora vamos con sdd, apruebo el plan, autoriza T-01". Contexto → `PLAN_APPROVED`. El matiz de D-06 (exigir categoría activa solo al crear o al cambiar `categoryId`) sigue sin respuesta del usuario; solo afecta a T-03 y se vuelve a preguntar antes de autorizarla | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 7 | 2026-12-09 | T-01 | `TASK_AUTHORIZED` | El usuario autoriza T-01 (misma orden de la fila 6). Comprobaciones previas: plan aprobado (fila 6), sin dependencias, D-05 `APPROVED`, sin `SCOPE_CHANGE` significativo pendiente, ninguna otra tarea abierta. Contexto → `IN_PROGRESS`; T-01 → `IN_PROGRESS` | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 8 | 2026-12-09 | T-01 | `IMPLEMENTATION` | Se implementa el dominio de productos con TDD (RED observado antes de crear `Product`) | creados `src/domain/Products/{Product,IProductRepository,ProductSkuConflictException,ProductNotFoundException}.cs`, `tests/UnitTests/Domain/ProductTests.cs` | — | Agente | — |
| 9 | 2026-12-09 | T-01 | `VERIFICATION` | RED: no compila sin `Product`. Build `PASS` (0 advertencias, 0 errores). Formato `PASS`. `ProductTests` `PASS` 40/40. Suite completa `PASS` (UnitTests 130/130, IntegrationTests 1/1). Revisor genérico en la sesión principal (sin subagente): 2 menores, ninguno bloqueante | `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet test Agora.slnx [--filter "FullyQualifiedName~ProductTests"]` | `PASS` | Agente | — |
| 10 | 2026-12-09 | T-01 | `READY_FOR_REVIEW` | T-01 entregada para revisión. Aprobarla no autoriza T-02 | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 11 | 2026-12-09 | T-01 | `CHANGES_REQUESTED` | El usuario pide pasar a `domain/Common` la normalización de texto que se repite entre `Category` y `Product`. Orden literal: "opción b, hazlo, ademas deja anotado para la capa de apliacion lo que toca hacer". T-01 vuelve a ser la tarea activa | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 12 | 2026-12-09 | T-01 | `SCOPE_CHANGE` | Significativo y autorizado por el usuario (fila 11): T-01 también crea `src/domain/Common/TextRules.cs` y modifica `Category.cs` (código existente) para usarlo; los mensajes de `DomainException` de Category no cambian. Se agrega la regresión de Category a las verificaciones. Antes → después: T-01 solo creaba `Product` → T-01 crea `Product` y el helper, y refactoriza `Category`. Se anotan para T-02 y T-03 los pendientes de las capas de infraestructura y aplicación (ver notas de T-02 y T-03). No cambia ninguna decisión ni ningún contrato | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 13 | 2026-12-09 | T-01 | `IMPLEMENTATION` | `TextRules` en `domain/Common`; `Category` y `Product` lo usan. Se agrega la decisión D-08 (reglas de texto de los validadores) y las notas de T-02 y T-03 pedidas por el usuario | creado `src/domain/Common/TextRules.cs`; modificados `src/domain/Categories/Category.cs`, `src/domain/Products/Product.cs`, `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 14 | 2026-12-09 | T-01 | `VERIFICATION` | Regresión de Category antes del cambio: 54/54 `PASS`. Después: Category 54/54, `ProductTests` 40/40, build 0 advertencias y 0 errores, formato sin cambios, suite completa 130/130 y 1/1: todo `PASS` | `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` · `... ~ProductTests` · `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet test Agora.slnx` | `PASS` | Agente | — |
| 15 | 2026-12-09 | T-01 | `READY_FOR_REVIEW` | T-01 entregada de nuevo tras `CHANGES_REQUESTED`. D-08 queda `PENDING` y bloquea T-03, no T-01 ni T-02 | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 16 | 2026-12-09 | T-01 | `TASK_APPROVED` | El usuario aprueba T-01. Orden literal: "apruebo T-01, autoriza T-02". T-01 → `APPROVED`. Commit aún pendiente | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 17 | 2026-12-09 | T-02 | `TASK_AUTHORIZED` | El usuario autoriza T-02 (misma orden de la fila 16). Comprobaciones previas: plan aprobado (fila 6); T-01 `APPROVED`; D-05 `APPROVED`; D-08 `PENDING` no la bloquea (solo T-03); sin `SCOPE_CHANGE` significativo pendiente; ninguna otra tarea abierta. La autorización **no** incluye aplicar la migración en la base local: eso necesita una orden aparte. El usuario no resolvió la nota del `UtcConverter` (compartirlo tocaría `CategoryConfiguration`, fuera del alcance de T-02): se repite en `ProductConfiguration` y se deja como seguimiento. Contexto sigue `IN_PROGRESS`; T-02 → `IN_PROGRESS` | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 18 | 2026-12-09 | T-01 | `COMMIT` | Commit `f7eea76` "feat: se implementan reglas de normalización y repositorio para productos" (usuario), observado con `git log` al empezar T-02: 9 archivos (`TextRules`, `Category.cs`, `Product` y su repositorio y excepciones, `ProductTests`, este contexto y `admin-y-categorias-protegidas.md`). El mensaje habla de "repositorio" pero lo que contiene es el contrato `IProductRepository`; la implementación es T-02 | `git log --oneline -4` · `git show --stat f7eea76` | — | Usuario | `f7eea76` |
| 19 | 2026-12-09 | T-02 | `IMPLEMENTATION` | Persistencia de productos: `DbSet`, `ProductConfiguration`, `ProductRepository`, registro en DI y migración `AddProducts` generada con `dotnet ef` | creados `ProductConfiguration.cs`, `ProductRepository.cs`, `20261209134540_AddProducts.cs` y `.Designer.cs`; modificados `AgoraDbContext.cs`, `DependencyInjection.cs`, `AgoraDbContextModelSnapshot.cs` | — | Agente | — |
| 20 | 2026-12-09 | T-02 | `VERIFICATION` | Build 0/0 `PASS`; formato `PASS`; `ef migrations list` `PASS`; `has-pending-model-changes` sin cambios `PASS`; script SQL revisado `PASS` (solo crea `Products`, FK restrict, Sku único); suite 130/130 + 1/1 `PASS`; revisor genérico en la sesión principal `PASS` con 3 menores; aplicar la migración en la base local `NOT_RUN` (sin autorización) | `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet ef migrations list/has-pending-model-changes/script ...` · `dotnet test Agora.slnx` | `PASS` / `NOT_RUN` | Agente | — |
| 21 | 2026-12-09 | T-02 | `READY_FOR_REVIEW` | T-02 entregada para revisión. Aprobarla no autoriza T-03; T-03 además necesita resolver D-08 y el matiz de D-06 | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 22 | 2026-12-09 | T-02 | `TASK_APPROVED` | El usuario aprueba T-02. Orden literal: "apruebo T-02, autorizo aplicar la migración local". T-02 → `APPROVED`; tarea activa: ninguna. Commit aún pendiente | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 23 | 2026-12-09 | T-02 | `TASK_AUTHORIZED` | El usuario autoriza aplicar la migración `AddProducts` en la base **local** (`agora-mysql`) para completar la verificación `NOT_RUN` de T-02. No autoriza T-03 ni aplicarla en otro entorno | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 24 | 2026-12-09 | T-02 | `VERIFICATION` | Migración `AddProducts` aplicada en la base local: `database update` "Done.", las 4 migraciones aplicadas, tabla igual al script. Prueba del `ProductRepository` real con un programa desechable: 17/17 `PASS` (Sku único sin distinguir mayúsculas ni acentos, conflicto y no encontrado traducidos, FK, filtro y orden). Antes `NOT_RUN`; ahora `PASS`. Contenedor `agora-mysql` detenido al terminar; datos de prueba borrados | `dotnet ef database update --project src/infrastructure --startup-project src/api --no-build` · `SHOW CREATE TABLE Products` · `dotnet run` en `/tmp/claude-1000/s/181545281961/scratchpad/repocheck/` | `PASS` | Agente | — |
| 25 | 2026-12-09 | T-03 | `DECISION` | D-08 aprobada: opción b) (helper compartido en `application/Common`, usado por `ProductRules` y `CategoryRules`; `UserRules` fuera). Coincide con la recomendación del agente. Se agrega `CategoryRules.cs` y `application/Common/` a los archivos previstos de T-03 y la regresión de Category a sus verificaciones: es consecuencia de la decisión, no un cambio de alcance adicional | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 26 | 2026-12-09 | T-03 | `DECISION` | Matiz de D-06 resuelto. Orden literal: "si para D-06 como lo propones solo al crear y actualizar". El agente lo registra como su propuesta: categoría existente y activa al crear; al actualizar, solo si cambia `categoryId`. Si el usuario quería exigirla siempre al actualizar, debe corregirlo | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 27 | 2026-12-09 | T-03 | `TASK_AUTHORIZED` | El usuario autoriza T-03 (misma orden de las filas 25-26: "opción b para D-08, autoriza T-03"). Comprobaciones previas: plan aprobado (fila 6); dependencia T-01 `APPROVED`; D-05, D-06 y D-08 `APPROVED`; sin `SCOPE_CHANGE` significativo pendiente; ninguna otra tarea abierta (T-02 `APPROVED`). Tarea activa: T-03 → `IN_PROGRESS` | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 28 | 2026-12-09 | T-02 | `COMMIT` | Commit `9c90338` "feat: se implementa el repositorio y configuración para productos en la base de datos" (usuario), observado con `git log`: 8 archivos (`ProductConfiguration`, `ProductRepository`, migración `AddProducts` y su Designer, snapshot, `AgoraDbContext`, `DependencyInjection` y este contexto) | `git log --oneline -3` · `git show --stat 9c90338` | — | Usuario | `9c90338` |
| 29 | 2026-12-09 | T-03 | `IMPLEMENTATION` | Capa de aplicación de productos con TDD (RED observado antes de crear `application.Products`) y helper `TextValidationRules` (D-08 b) usado también por `CategoryRules` | creados `src/application/Common/TextValidationRules.cs`, `src/application/Products/**` y 7 archivos de tests; modificados `CategoryRules.cs` y `src/application/DependencyInjection.cs` | — | Agente | — |
| 30 | 2026-12-09 | T-03 | `VERIFICATION` | Regresión de Category antes: 54/54 `PASS`; después: 60/60 `PASS`. Tests de producto 91/91 `PASS`. Build 0 advertencias y 0 errores `PASS`. Formato `PASS`. Suite completa 181/181 y 1/1 `PASS`. Revisor genérico en la sesión principal (sin subagente): 3 menores, ninguno bloqueante | `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` · `... ~Product"` · `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet test Agora.slnx` | `PASS` | Agente | — |
| 31 | 2026-12-09 | T-03 | `READY_FOR_REVIEW` | T-03 entregada para revisión. Aprobarla no autoriza T-04 (que además depende de T-02 y T-03 y de la T2 de ODD, ya hecha) ni T-05 | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 32 | 2026-12-09 | T-03 | `TASK_APPROVED` | El usuario aprueba T-03. Orden literal: "apruebo T-03, autoriza T-04". T-03 → `APPROVED`; tarea activa: ninguna. Commit aún pendiente | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 33 | 2026-12-09 | T-04 | `TASK_AUTHORIZED` | El usuario autoriza T-04 (misma orden de la fila 32). Comprobaciones previas: plan aprobado (fila 6); dependencias T-02 y T-03 `APPROVED`; dependencia externa de D-07 cumplida (T2 de ODD hecha, commit `d583e4c`, verificador independiente S2 y S3 `PASS`); D-05 y D-07 `APPROVED`; sin `SCOPE_CHANGE` significativo pendiente; ninguna otra tarea abierta. Tarea activa: T-04 → `IN_PROGRESS` | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 34 | 2026-12-09 | T-04 | `IMPLEMENTATION` | `ProductsController`, requests de productos y sección de productos en `api.http` | creados `src/api/Controllers/ProductsController.cs`, `src/api/Contracts/Products/{CreateProductRequest,UpdateProductRequest}.cs`; modificado `src/api/api.http` | — | Agente | — |
| 35 | 2026-12-09 | T-04 | `VERIFICATION` | Build 0 advertencias y 0 errores `PASS`; formato `PASS`; suite 181/181 y 1/1 `PASS`; prueba manual real contra la API y la base local, 40 comprobaciones `PASS` (acceso 401/403, crear, Sku duplicado, categoría inexistente/inactiva, validación camelCase, listar, actualizar incluyendo el matiz de D-06, borrar, OpenAPI); revisor genérico en la sesión principal con 3 menores. Observado: borrar una categoría con productos da 500 (T-05) | `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet test Agora.slnx` · `bash /tmp/claude-1000/s/181545281961/scratchpad/t04/check.sh` | `PASS` | Agente | — |
| 36 | 2026-12-09 | T-04 | `READY_FOR_REVIEW` | T-04 entregada para revisión. Aprobarla no autoriza T-05 | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 37 | 2026-12-09 | T-04 | `TASK_APPROVED` | El usuario aprueba T-04. Orden literal: "apruebo T-04, autoriza T-05". T-04 → `APPROVED`; tarea activa: ninguna. Commit aún pendiente | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 38 | 2026-12-09 | T-05 | `TASK_AUTHORIZED` | El usuario autoriza T-05 (misma orden de la fila 37). Comprobaciones previas: plan aprobado (fila 6); dependencia T-02 `APPROVED`; sin decisiones requeridas; sin `SCOPE_CHANGE` significativo pendiente; ninguna otra tarea abierta. Tarea activa: T-05 → `IN_PROGRESS` | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 39 | 2026-12-09 | T-03, T-04 | `COMMIT` | Commit `aaa2fc0` "feat: agrega casos de uso y validaciones para la gestión de productos" (usuario), observado con `git log`: 28 archivos con **T-03 y T-04 juntos** (capa de aplicación de productos, `TextValidationRules`, `CategoryRules`, `ProductsController`, requests, `api.http`, tests y este contexto). El mensaje solo menciona T-03 | `git log --oneline -5` · `git show --stat aaa2fc0` | — | Usuario | `aaa2fc0` |
| 40 | 2026-12-09 | T-05 | `IMPLEMENTATION` | `CategoryInUseException` y su traducción en `CategoryRepository`, `DeleteCategoryUseCase` y `CategoryErrors.InUse()`; 409 documentado en `CategoriesController.Delete`; caso en `api.http`; test y flag en el fake. TDD con RED observado | creado `src/domain/Categories/CategoryInUseException.cs`; modificados `ICategoryRepository.cs`, `CategoryRepository.cs`, `CategoryErrors.cs`, `DeleteCategoryUseCase.cs`, `CategoriesController.cs`, `api.http`, `FakeCategoryRepository.cs`, `DeleteCategoryUseCaseTests.cs` | — | Agente | — |
| 41 | 2026-12-09 | T-05 | `VERIFICATION` | Regresión de Category antes 60/60 y después 61/61 `PASS`; build 0 advertencias y 0 errores `PASS`; formato `PASS`; suite 182/182 y 1/1 `PASS`; prueba manual real contra la API y la base local, 15 comprobaciones `PASS` (409 con categoría con productos, sigue existiendo, 401/403, 204 sin productos, 404, OpenAPI con 409); revisor genérico en la sesión principal con 2 menores | `dotnet test Agora.slnx --filter "FullyQualifiedName~Category"` · `dotnet build Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` · `dotnet test Agora.slnx` · `bash /tmp/claude-1000/s/181545281961/scratchpad/t05/check.sh` | `PASS` | Agente | — |
| 42 | 2026-12-09 | T-05 | `READY_FOR_REVIEW` | T-05 entregada para revisión. Es la última tarea del plan: aprobarla no cierra el contexto; el cierre se pide aparte | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 43 | 2026-12-09 | T-05 | `TASK_APPROVED` | El usuario aprueba T-05. Orden literal: "apruebo T-05, cierra PRD-001". T-05 → `APPROVED`; tarea activa: ninguna. Commit aún pendiente (los archivos de T-05 tienen `git add` pero no commit) | `docs/contexts/PRD-001-context.md` | — | Usuario | — |
| 44 | 2026-12-09 | — | `VERIFICATION` | Verificación global de cierre: `dotnet build Agora.slnx` 0 advertencias y 0 errores; `dotnet test Agora.slnx` UnitTests 182/182 e IntegrationTests 1/1; ambos encadenados con `&&` terminan con exit 0; `dotnet format Agora.slnx --verify-no-changes` exit 0. Las 8 decisiones (D-01 a D-08) `APPROVED`, ninguna tarea en `CHANGES_REQUESTED` | `dotnet build Agora.slnx && dotnet test Agora.slnx` · `dotnet format Agora.slnx --verify-no-changes` | `PASS` | Agente | — |
| 45 | 2026-12-09 | — | `CLOSURE` | El usuario pide cerrar (orden de la fila 43). Se cumplen las condiciones de la sección 9. Contexto → `COMPLETED`. Resumen: CRUD de productos completo (dominio, tabla `Products` con migración aplicada en la base local, casos de uso, endpoints `/api/products` con GET públicos y escritura solo `Admin`) y borrado de categorías con productos devuelto como 409; 182 tests de unidad más 1 de integración en verde. **Pendiente fuera del cierre:** el commit de T-05 aún no existe, así que queda "pendiente" en la tabla de commits; cuando el usuario lo informe se registra con un evento `COMMIT` y se completa la tabla | `docs/contexts/PRD-001-context.md` | — | Agente | — |
| 46 | 2026-12-09 | T-05 | `COMMIT` | El usuario informa el commit de T-05: `fda97df` "feat: implementa manejo de error al eliminar categorías con productos asociados" (verificado con `git log` y `git show --stat`): 10 archivos, 84 inserciones y 13 borrados (`CategoryInUseException`, `CategoryRepository`, `DeleteCategoryUseCase`, `CategoryErrors`, `ICategoryRepository`, `CategoriesController`, `api.http`, los dos archivos de tests y este contexto). El contexto quedó en ese commit en el estado previo al cierre (`IN_PROGRESS`, hasta la fila 42): el cierre (filas 43-45, `COMPLETED`) y esta fila siguen sin commit. Con este hash se completa la tabla de commits de la sección 9 | `git log --oneline -3` · `git show --stat fda97df` | — | Usuario | `fda97df` |

## 9. Cierre

El contexto pasa a `COMPLETED` solo si se cumplen todas las condiciones:

- [x] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario. (T-01 a T-05 `APPROVED`: filas 16, 22, 32, 37 y 43.)
- [x] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`. (D-01 a D-08 `APPROVED`; el único `CHANGES_REQUESTED`, de T-01, se resolvió en las filas 13-16.)
- [x] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx` → `PASS` (fila 44).
- [x] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora. (No hubo ninguna.)
- [x] La bitácora está al día.

**Excepciones aceptadas:** ninguna

**Commits:**

| Commit | Tareas |
|---|---|
| `f7eea76` | T-01 |
| `9c90338` | T-02 |
| `aaa2fc0` | T-03 y T-04 (un solo commit) |
| `fda97df` | T-05 |
