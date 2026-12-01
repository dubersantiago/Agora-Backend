# USR-001 — Context: Usuarios con Identity (registro, login JWT y Bearer en Scalar)

## 1. Estado general

- **ID:** USR-001
- **Modo:** normal (Identity/JWT, cambio de modelo en `AgoraDbContext` y migración: áreas siempre en modo normal)
- **Estado del contexto:** `COMPLETED`
- **Spec / brief:** sin spec — descripción del usuario (2026-12-01): "Usuarios con Identity para hacer el login, el register de un usuario y configurar Scalar para usar el token en las peticiones"
- **Área:** `src/domain`, `src/application`, `src/infrastructure` (incl. `Persistence/Migrations`), `src/api`, `tests/UnitTests`
- **Rama de trabajo:** `development`
- **Creado:** 2026-12-01
- **Última actualización:** 2026-12-01
- **Plan aprobado por el usuario:** sí (2026-12-01, bitácora fila 3)
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

### Estados

**Contexto:** `PLANNING` · `AWAITING_PLAN_APPROVAL` · `PLAN_APPROVED` · `IN_PROGRESS` · `BLOCKED` · `COMPLETED` (significados en la plantilla `sdd-planificacion/templates/context-template.md`).

**Tarea:** `PENDING` · `AUTHORIZED` · `IN_PROGRESS` · `READY_FOR_REVIEW` · `CHANGES_REQUESTED` · `APPROVED` (no autoriza la siguiente) · `BLOCKED` · `DESCOPED`.

## 2. Objetivo y alcance

### Objetivo
Permitir que un usuario se registre e inicie sesión contra la API usando ASP.NET Core Identity (usuarios persistidos en MySQL), recibir un JWT al iniciar sesión, validar ese JWT en las peticiones y poder enviarlo desde Scalar.

### Incluye
- Usuario de Identity con clave `Guid`, persistido con EF Core en `AgoraDbContext` + migración que crea las tablas de Identity.
- Casos de uso `RegisterUserUseCase` y `LoginUseCase` (un `ExecuteAsync` cada uno), con commands, validadores y DTOs.
- Generación de JWT (HS256) y autenticación `JwtBearer` en el pipeline; configuración por variables de entorno documentadas en `.env.example`.
- `AuthController` con `POST /api/auth/register`, `POST /api/auth/login` y un endpoint protegido para probar el token (según D-05).
- Esquema de seguridad Bearer en el documento OpenAPI y en Scalar.
- Tests unitarios de los casos de uso y validadores; peticiones de ejemplo en `src/api/api.http`.

### No incluye
- Refresh tokens, logout/revocación, confirmación de email, recuperación de contraseña, 2FA, login externo.
- Roles y políticas de autorización (salvo lo que decida D-02/D-05).
- Proteger los endpoints de categorías (salvo que D-05 lo incluya).
- Tests de integración (mismo criterio que CAT-001 D-07: unitarios + prueba manual).

### Restricciones
- Reglas de arquitectura de `docs/contexts/_config.md`: `domain` sin dependencias; Identity y EF solo en `infrastructure`; casos de uso con un solo `ExecuteAsync`; requests HTTP en `src/api`.
- EF Core del proyecto es 9.x (Pomelo 9.0.0 es la última estable): el paquete de Identity para EF debe ser 9.0.x, no 10.x.
- Migración generada con `dotnet ef migrations add`; aplicarla solo en la base local con autorización.
- Errores como ProblemDetails, igual que categorías (CAT-001 D-06, D-12, D-16).

## 3. Fuentes consultadas

- **Brief:** mensaje del usuario (2026-12-01).
- **Documentos indicados con @:** ninguno.
- **Archivos del proyecto leídos:** `CLAUDE.md`, `docs/contexts/_config.md`, `docs/contexts/CAT-001-context.md` (convenciones y decisiones previas), `src/api/{api.csproj,Program.cs,appsettings*.json,api.http}`, `src/api/Controllers/CategoriesController.cs`, `src/api/ExceptionHandling/GlobalExceptionHandler.cs`, `src/application/{application.csproj,DependencyInjection.cs}`, `src/application/Common/{Result.cs,ValidationResultExtensions.cs}`, `src/application/Categories/**` (caso de uso, command, validador, DTO, errores), `src/domain/{domain.csproj,Categories/*}`, `src/infrastructure/{infrastructure.csproj,DependencyInjection.cs}`, `src/infrastructure/Persistence/{AgoraDbContext.cs,Configurations/CategoryConfiguration.cs}`, `tests/*/*.csproj`, `.env.example`, `compose.yaml`.
- **Contratos e interfaces:**
  - Rutas `POST /api/auth/register`, `POST /api/auth/login`, endpoint de prueba → **no verificado**: no hay spec; propuestos en este plan, pendientes de aprobación (D-02, D-03, D-05).
  - Cuerpos de request/response de register y login → **no verificado**: propuestos en D-02/D-03/D-04.
  - Variables de entorno JWT → propuestas en D-04.
  - API de Scalar 3.4.0 para autenticación Bearer y de `Microsoft.AspNetCore.OpenApi` 10 (Microsoft.OpenApi 2.x) para el esquema de seguridad → **no verificado**: se confirma contra los paquetes instalados al implementar T-05.
- **Material de referencia:** no aplica.

### Evidencia capturada

| Fecha | Origen | Resultado | Observaciones |
|---|---|---|---|
| 2026-12-01 | `dotnet --version` | `10.0.113` | Agente |
| 2026-12-01 | `dotnet package search` (NuGet) | Pomelo.EntityFrameworkCore.MySql última estable `9.0.0`; Microsoft.AspNetCore.Authentication.JwtBearer `10.0.15` disponible; Microsoft.AspNetCore.Identity.EntityFrameworkCore con versiones 10.x (requieren EF Core 10) | Agente |

## 4. Estado actual verificado

> Fuente: lectura de código. No se ejecutó nada.

- No existe autenticación ni autorización: `src/api/Program.cs:23-53` no registra `AddAuthentication`/`AddAuthorization` ni llama a `UseAuthentication`/`UseAuthorization`.
- OpenAPI con un transformador de documento que solo fija título y versión (`src/api/Program.cs:14-22`); Scalar en `/scalar` solo en Development (`src/api/Program.cs:42-45`).
- `AgoraDbContext` hereda de `DbContext` y solo expone `Categories` (`src/infrastructure/Persistence/AgoraDbContext.cs:6-8`); aplica configuraciones del ensamblado (`:15`).
- EF Core 9: `Pomelo.EntityFrameworkCore.MySql 9.0.0` y `Microsoft.Extensions.Configuration.Abstractions 9.0.23` (`src/infrastructure/infrastructure.csproj:9-11`); `Microsoft.EntityFrameworkCore.Design 9.0.23` en api (`src/api/api.csproj:12`).
- `ErrorType` solo tiene `Validation`, `NotFound`, `Conflict` (`src/application/Common/Result.cs:3-8`); un login fallido necesita un tipo nuevo para responder 401.
- La traducción `Error` → ProblemDetails y `ToModelState` (camelCase, D-16) son privados de `CategoriesController` (`src/api/Controllers/CategoriesController.cs:83-105`): `AuthController` necesita lo mismo.
- Configuración desde `.env` vía `DotNetEnv` (`src/api/Program.cs:8`) y lectura de claves planas `MYSQL_*` (`src/infrastructure/DependencyInjection.cs:40-56`) con error claro si faltan (`:52-56`): patrón a reutilizar para `JWT_*`.
- `tests/UnitTests` referencia `application` y `domain` (`tests/UnitTests/UnitTests.csproj:17-20`); usa fakes propios (`FakeCategoryRepository`), sin librería de mocks.

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | Dónde vive el usuario y cómo usan Identity los casos de uso | a) `ApplicationUser : IdentityUser<Guid>` en `infrastructure`; `application` define puertos chicos (`IUserAccounts` con crear/verificar credenciales, `ITokenGenerator`) que implementa `infrastructure` con `UserManager` · b) entidad en `domain` heredando de `IdentityUser` · c) sin casos de uso: el controller usa `UserManager` directo | a) respeta las capas (`domain` sin paquetes) y la convención de casos de uso, con dos interfaces mínimas | a) `ApplicationUser : IdentityUser<Guid>` en `infrastructure`; puertos `IUserAccounts` e `ITokenGenerator` en `application` | T-01, T-02, T-03 | `APPROVED` | 2026-12-01 | Usuario |
| D-02 | Datos del registro y si el registro es público | a) público (`[AllowAnonymous]`), `email` + `password` (+ `fullName` opcional), sin roles · b) solo usuarios autenticados pueden registrar (requiere sembrar un primer usuario) · c) a + roles (`Admin`/`Cajero`) | a) lo más simple; roles y registro restringido se agregan después sin romper el contrato | a) registro público; `email` + `password` + `fullName` opcional; sin roles | T-02, T-04 | `APPROVED` | 2026-12-01 | Usuario |
| D-03 | Identificador de login y política de contraseña | a) login por email; política por defecto de Identity (≥6, mayúscula, minúscula, dígito, símbolo), email único, sin bloqueo por intentos · b) login por nombre de usuario · c) a con política propia (indicar cuál) | a) sin configuración extra | a) login por email; política por defecto de Identity; email único; sin bloqueo por intentos | T-01, T-03 | `APPROVED` | 2026-12-01 | Usuario |
| D-04 | Token | a) solo access token JWT HS256, expira en 60 min, respuesta `{ accessToken, expiresAt }`; config por `JWT_SECRET` (≥32 caracteres), `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION_MINUTES` en `.env` · b) a + refresh token (tabla y endpoint extra) | a) suficiente para empezar; refresh token es otro trabajo | a) solo access token JWT HS256, 60 min, `{ accessToken, expiresAt }`, variables `JWT_*` | T-03, T-04 | `APPROVED` | 2026-12-01 | Usuario |
| D-05 | Qué endpoints exigen token | a) solo un `GET /api/auth/me` nuevo (devuelve id y email del token) para probar desde Scalar; categorías siguen abiertas · b) a + `[Authorize]` en `CategoriesController` · c) política global: todo exige token salvo `[AllowAnonymous]` | a) no cambia el contrato de categorías; proteger el resto se decide aparte | a) solo `GET /api/auth/me` protegido; categorías abiertas | T-04, T-05 | `APPROVED` | 2026-12-01 | Usuario |

| D-06 | Emails con caracteres que Identity no admite en `UserName` (surgida en T-02, fila 13) | a) aceptar la limitación: `AllowedUserNameCharacters` por defecto (`a-zA-Z0-9-._@+`), esos emails reciben "El email no es válido." · b) `options.User.AllowedUserNameCharacters = string.Empty` (sin restricción; el formato ya lo valida FluentValidation) | b) una línea; evita rechazar emails válidos (`o'brien@…`, `josé@…`) | b) `AllowedUserNameCharacters = string.Empty`, aplicado en T-02 (fila 20) | T-02 | `APPROVED` | 2026-12-01 | Usuario |

Estados de decisión: `PENDING` · `APPROVED` · `REJECTED` · `SUPERSEDED`.

## 6. Plan de tareas

### T-01 — Identity en infraestructura y migración
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 10)
- **Objetivo:** persistir usuarios de Identity en MySQL.
- **Alcance:** paquete `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 9.0.x en `infrastructure`; `ApplicationUser : IdentityUser<Guid>` (D-01); `AgoraDbContext` pasa a `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`; `AddIdentityCore<ApplicationUser>()` + `AddEntityFrameworkStores` con las opciones de D-03; migración `AddIdentity` generada con `dotnet ef`.
- **Archivos previstos:** `src/infrastructure/infrastructure.csproj`, `src/infrastructure/Identity/ApplicationUser.cs`, `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Persistence/Migrations/<fecha>_AddIdentity*.cs`, `AgoraDbContextModelSnapshot.cs`
- **Dependencias:** ninguna
- **Decisiones requeridas:** D-01, D-03
- **Criterios de aceptación:**
  - [x] La migración solo crea tablas de Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`); no altera `Categories`.
  - [x] `domain` y `application` siguen sin referencias a Identity ni EF.
  - [x] La migración se aplica en la base local sin errores (aplicada por el usuario; confirmada en la fila 9).
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx` (regresión de categorías)
  - [x] Revisión del `Up()`/`Down()` de la migración
  - [x] Manual: `dotnet ef database update` en la base local (usuario) y `dotnet ef migrations list` (agente)
- **Resultado:**
  - **Hecho:** paquete `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 9.0.23 (línea EF 9, compatible con Pomelo 9.0.0); `ApplicationUser : IdentityUser<Guid>` con `FullName` opcional (máx. 150); `AgoraDbContext` hereda de `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`; `AddIdentityCore` + `AddEntityFrameworkStores` con email único y sin bloqueo (D-03, política de contraseña por defecto); migración `20261201162617_AddIdentity` generada con `dotnet ef migrations add AddIdentity --project src/infrastructure --startup-project src/api --output-dir Persistence/Migrations`.
  - **Archivos:** creados `src/infrastructure/Identity/ApplicationUser.cs`, `src/infrastructure/Persistence/Configurations/ApplicationUserConfiguration.cs`, `src/infrastructure/Persistence/Migrations/20261201162617_AddIdentity.cs`, `src/infrastructure/Persistence/Migrations/20261201162617_AddIdentity.Designer.cs` · modificados `src/infrastructure/infrastructure.csproj`, `src/infrastructure/Persistence/AgoraDbContext.cs`, `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Persistence/Migrations/AgoraDbContextModelSnapshot.cs` · eliminados ninguno
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores; sin avisos de conflicto de versiones)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0; la falla preexistente de `Program.cs` listada en `_config.md` ya no aparece)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 57/57, IntegrationTests 1/1)
    - Capas: `grep -rni "identity\|EntityFramework" src/domain src/application` (.cs/.csproj) → `PASS` (sin coincidencias)
    - Revisión de la migración → `PASS`: `Up()` solo crea las 7 tablas `AspNet*` con índices y FKs; `Down()` las elimina; el snapshot solo agrega líneas
    - Revisor genérico (subagente, solo lectura) → `PASS` sin críticos; 3 menores (ver Limitaciones)
    - Manual: `dotnet ef database update` + `SHOW TABLES` → `NOT_RUN` (requiere autorización del usuario para tocar la base local)
    - Actualización (fila 9): el usuario aplicó la migración; `dotnet ef migrations list` → `PASS` (`20261201162617_AddIdentity` sin marca `(Pending)`). `SHOW TABLES` no se ejecutó.
  - **Limitaciones / desvíos:**
    - Ajuste menor (bitácora fila 5): `FullName` (D-02) y `ApplicationUserConfiguration.cs` entran en T-01 para no necesitar una segunda migración en T-02. Longitud 150 elegida por el agente (no estaba decidida).
    - En la API (Sdk.Web, net10) `Identity.Core/Stores` vienen del framework compartido 10.x, mientras `Identity.EntityFrameworkCore` es 9.0.23: compila sin avisos, pero la combinación solo se confirma en ejecución (prueba manual de T-02/T-03).
    - `EmailIndex` (por defecto de Identity) no es único; la unicidad del email la garantiza la base solo si `UserName` = email (índice único `UserNameIndex`). Requisito para T-02 (ver §7).
  - **Commit:** `6cc74c0` (bitácora fila 12)

### T-02 — Caso de uso de registro
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 22)
- **Objetivo:** registrar un usuario desde `application`.
- **Alcance:** puerto de cuentas de usuario (D-01) en `application/Users/`; `RegisterUserCommand`, validador FluentValidation, `RegisterUserUseCase`, DTO de respuesta (`id`, `email`…); errores: validación → 400 por campo, email duplicado → `Conflict`; implementación del puerto en `infrastructure` con `UserManager` (errores de contraseña de Identity → errores de validación del campo `password`); tests unitarios con un fake del puerto.
- **Archivos previstos:** `src/application/Users/{Commands,UseCases,Validators,Dtos}/*`, `src/application/DependencyInjection.cs`, `src/infrastructure/Identity/*` (implementación), `src/infrastructure/DependencyInjection.cs`, `tests/UnitTests/Application/*Register*`
- **Dependencias:** T-01
- **Decisiones requeridas:** D-01, D-02, D-06
- **Criterios de aceptación:**
  - [ ] Datos válidos → usuario creado y DTO devuelto. — Caso de uso `PASS` (tests); creación real con Identity/MySQL `NOT_RUN` → prueba manual en T-04.
  - [ ] Email inválido/vacío o contraseña que no cumple la política → `Error` de validación con mensajes por campo. — Validador `PASS` (tests); política de contraseña y email rechazado por Identity (`UserAccounts.ToError`) `NOT_RUN` → prueba manual en T-04.
  - [ ] Email ya registrado → `Error` de tipo `Conflict`. — Mapeo en `UserAccounts` revisado por lectura; `NOT_RUN` en ejecución → prueba manual en T-04.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~RegisterUser"`
- **Resultado:**
  - **Hecho:** puerto `IUserAccounts` (crear usuario, `Result<UserResponse>`); `RegisterUserCommand`, `RegisterUserCommandValidator` con reglas en `UserRules` (email obligatorio/formato/≤256, contraseña obligatoria, `FullName` ≤150), `RegisterUserUseCase` (recorta email y nombre; nombre vacío → null; contraseña tal cual), `UserResponse(Id, Email, FullName)`. En infraestructura, `UserAccounts` con `UserManager` (`UserName = Email`; duplicados de Identity o de índice único → 409 "Ya existe un usuario con ese email."; errores `Password*` → campo `Password`; resto → `Email`) y `SpanishIdentityErrorDescriber` (mensajes de la política de contraseña y de email inválido en español).
  - **Archivos:** creados `src/application/Users/IUserAccounts.cs`, `src/application/Users/Dtos/UserResponse.cs`, `src/application/Users/Commands/RegisterUserCommand.cs`, `src/application/Users/Validators/UserRules.cs`, `src/application/Users/Validators/RegisterUserCommandValidator.cs`, `src/application/Users/UseCases/RegisterUserUseCase.cs`, `src/infrastructure/Identity/UserAccounts.cs`, `src/infrastructure/Identity/SpanishIdentityErrorDescriber.cs`, `tests/UnitTests/Application/FakeUserAccounts.cs`, `tests/UnitTests/Application/RegisterUserUseCaseTests.cs`, `tests/UnitTests/Application/RegisterUserCommandValidatorTests.cs` · modificados `src/application/DependencyInjection.cs`, `src/infrastructure/DependencyInjection.cs` (incl. D-06), `src/infrastructure/Identity/ApplicationUser.cs` · eliminados ninguno
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx --filter "FullyQualifiedName~RegisterUser"` → `PASS` (20/20)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 77/77, IntegrationTests 1/1)
    - Capas: `grep -rni "identity\|EntityFramework" src/domain src/application` → `PASS` (solo comentarios)
    - Arranque de la API en Development (`ValidateOnBuild` resuelve `RegisterUserUseCase` → `IUserAccounts` → `UserManager<ApplicationUser>`) → `PASS` ("Application started", sin errores de DI)
    - Revisor genérico (subagente) → sin críticos; 5 menores: 3 corregidos (doble mensaje con email vacío, `cancellationToken` sin usar, nombres de tests), 2 anotados (abajo)
    - Comportamiento real de `UserAccounts` contra MySQL (creación, 409, mensajes de política) → `NOT_RUN`: no hay endpoint hasta T-04 y crear usuarios toca la base local
  - **Limitaciones / desvíos:**
    - Ajustes menores (fila 13): `IUserAccounts` en la raíz de `application/Users/` (puerto de D-01; no es command/caso de uso/validador/DTO); `SpanishIdentityErrorDescriber` para que los mensajes de Identity salgan en español como el resto de la API; `ApplicationUser.FullNameMaxLength` toma el valor de `UserRules.FullNameMaxLength` (una sola fuente; sin cambio de esquema).
    - Los tests de `RegisterUserUseCase` cubren la validación, el recorte y que el error del puerto se propaga; el mapeo real de `UserAccounts` (409, campos `password`/`email`) solo se prueba manualmente en T-04 (UnitTests no referencia `infrastructure`).
    - Con `UserName = Email`, los caracteres por defecto de Identity rechazaban emails válidos con `'`, `ñ`, tildes, etc. → D-06 b): `AllowedUserNameCharacters = string.Empty` (fila 20); verificado solo con build/tests, el registro de un email así se prueba en T-04.
    - `UserManager` no admite `CancellationToken`: solo se comprueba la cancelación antes de crear.
  - **Commit:** `ea21444` (bitácora fila 23)

### T-03 — Caso de uso de login y generación de JWT
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 31)
- **Objetivo:** validar credenciales y emitir un JWT.
- **Alcance:** `LoginCommand`, validador, `LoginUseCase`, DTO `{ accessToken, expiresAt }` (D-04); `ErrorType.Unauthorized` + `Error.Unauthorized(...)` en `Result.cs` con mensaje genérico (no revela si el email existe); puerto `ITokenGenerator` en `application` e implementación en `infrastructure` (claims `sub`, `email`, `jti`; HS256) leyendo `JWT_*` con error claro si faltan; `.env.example` con las variables nuevas; tests unitarios con fakes.
- **Archivos previstos:** `src/application/Common/Result.cs`, `src/application/Users/**`, `src/application/DependencyInjection.cs`, `src/infrastructure/Identity/*` (token), `src/infrastructure/infrastructure.csproj` (paquete de JWT si hace falta), `src/infrastructure/DependencyInjection.cs`, `.env.example`, `tests/UnitTests/Application/*Login*`
- **Dependencias:** T-02
- **Decisiones requeridas:** D-01, D-03, D-04
- **Criterios de aceptación:**
  - [ ] Credenciales correctas → token y fecha de expiración. — Caso de uso `PASS` (tests) y token real `PASS` (programa de prueba); verificación de credenciales contra Identity/MySQL `NOT_RUN` → prueba manual en T-04.
  - [x] Email inexistente o contraseña incorrecta → mismo `Error` `Unauthorized`.
  - [x] Campos vacíos → `Error` de validación.
  - [x] Falta `JWT_SECRET` (o tiene <32 caracteres) → la app falla al iniciar con un mensaje que apunta a `.env.example`.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx --filter "FullyQualifiedName~Login"`
- **Resultado:**
  - **Hecho:** `ErrorType.Unauthorized` + `Error.Unauthorized`; `IUserAccounts.FindByCredentialsAsync` (usuario o `null`, sin distinguir la causa); puerto `ITokenGenerator`; `LoginCommand`, `LoginCommandValidator` (solo campos obligatorios), `LoginUseCase` (recorta el email, no la contraseña; credenciales inválidas → 401 "Email o contraseña incorrectos."), `LoginResponse(AccessToken, ExpiresAt)`. En infraestructura: `JwtSettings.FromConfiguration` (lee `JWT_SECRET` ≥32, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION_MINUTES` opcional = 60; falla al iniciar con mensaje claro), `JwtTokenGenerator` (HS256, claims `sub`/`email`/`jti`, `iss`/`aud`, `iat`/`nbf`/`exp` truncados a segundos), `UserAccounts.FindByCredentialsAsync` con `FindByEmailAsync` + `CheckPasswordAsync` y hash ficticio cuando el email no existe (iguala tiempos). Paquete `Microsoft.IdentityModel.JsonWebTokens` 8.23.0. Variables en `.env.example` (`JWT_SECRET` vacío a propósito).
  - **Archivos:** creados `src/application/Users/ITokenGenerator.cs`, `src/application/Users/Dtos/LoginResponse.cs`, `src/application/Users/Commands/LoginCommand.cs`, `src/application/Users/Validators/LoginCommandValidator.cs`, `src/application/Users/UseCases/LoginUseCase.cs`, `src/infrastructure/Identity/JwtSettings.cs`, `src/infrastructure/Identity/JwtTokenGenerator.cs`, `tests/UnitTests/Application/FakeTokenGenerator.cs`, `tests/UnitTests/Application/LoginUseCaseTests.cs`, `tests/UnitTests/Application/LoginCommandValidatorTests.cs` · modificados `src/application/Common/Result.cs`, `src/application/Users/IUserAccounts.cs`, `src/application/DependencyInjection.cs`, `src/infrastructure/infrastructure.csproj`, `src/infrastructure/Identity/UserAccounts.cs`, `src/infrastructure/DependencyInjection.cs`, `.env.example`, `tests/UnitTests/Application/FakeUserAccounts.cs` · eliminados ninguno
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx --filter "FullyQualifiedName~Login"` → `PASS` (11/11)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 88/88, IntegrationTests 1/1)
    - Arranque sin `JWT_*` (el `.env` actual) → `PASS`: `InvalidOperationException: Falta la variable de configuración 'JWT_SECRET'. Revisa tu archivo .env (ver .env.example).`
    - Arranque con `JWT_SECRET=corto` → `PASS`: `JWT_SECRET debe tener al menos 32 caracteres. Revisa tu archivo .env (ver .env.example).`
    - Arranque con `JWT_*` completas (por variables de entorno) → `PASS`: "Application started" (DI de `LoginUseCase`, `ITokenGenerator` resuelta)
    - Token real (programa desechable en el scratchpad que usa `JwtTokenGenerator` y valida con `JsonWebTokenHandler`) → `PASS`: válido, `alg=HS256`, `sub` = id, `email`, `jti`, `ExpiresAt` UTC a 60 min e igual al `exp`; con otra clave no valida
    - Revisor genérico (subagente) → sin críticos; 5 menores: 4 corregidos (enumeración por tiempos, `expiresAt` vs `exp`, secreto de ejemplo utilizable, test de contraseña sin recortar) y 1 cubierto con las pruebas de arranque y token de arriba
    - `FindByCredentialsAsync` contra Identity/MySQL → `NOT_RUN` (sin endpoint hasta T-04)
  - **Limitaciones / desvíos:**
    - Ajustes menores (fila 25): `ITokenGenerator` en la raíz de `application/Users/` como `IUserAccounts`; `TimeProvider.System` registrado para el generador; hash ficticio en el login fallido; `JWT_SECRET` vacío en `.env.example`.
    - **Tu `.env` no tiene las variables `JWT_*`: la API (y `dotnet ef`) no arrancan hasta agregarlas.**
    - El login sigue revelando si un email existe a través del 409 del registro público (D-02); el hash ficticio solo evita hacerlo por tiempos.
  - **Commit:** `ae3a02f` (bitácora fila 32)

### T-04 — Autenticación JWT en la API y `AuthController`
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 40)
- **Objetivo:** exponer registro y login por HTTP y validar el token.
- **Alcance:** paquete `Microsoft.AspNetCore.Authentication.JwtBearer` en `api`; `AddAuthentication().AddJwtBearer(...)` con los mismos `JWT_*`, `AddAuthorization`, `UseAuthentication`/`UseAuthorization` en `Program.cs`; requests `RegisterRequest`/`LoginRequest` en `src/api/Contracts/Auth/`; `AuthController` (`/api/auth/register` → 201, `/api/auth/login` → 200, protegidos según D-05); 401 como ProblemDetails; extraer la traducción `Error` → ProblemDetails de `CategoriesController` a un helper compartido en `src/api` para no duplicarla (sin cambio de comportamiento en categorías); peticiones de ejemplo en `api.http`.
- **Archivos previstos:** `src/api/api.csproj`, `src/api/Program.cs`, `src/api/Contracts/Auth/*`, `src/api/Controllers/AuthController.cs`, `src/api/Controllers/CategoriesController.cs`, `src/api/<helper de errores>.cs`, `src/api/api.http`
- **Dependencias:** T-03
- **Decisiones requeridas:** D-02, D-04, D-05
- **Criterios de aceptación:**
  - [x] Registro válido → 201; duplicado → 409; inválido → 400 con `errors` en camelCase.
  - [x] Login correcto → 200 con token; incorrecto → 401 ProblemDetails.
  - [x] Endpoint protegido sin token o con token inválido/expirado → 401; con token válido → 200.
  - [x] Las respuestas de categorías no cambian (salvo lo que decida D-05).
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx`
  - [x] Manual: flujo de `api.http` (registro, login, endpoint protegido con y sin token, categorías) — ejecutado por el agente con `curl` contra la API y la base local; el usuario puede repetirlo desde `api.http`
- **Resultado:**
  - **Hecho:** JwtBearer 10.0.13 en `api`; `AddAuthentication().AddJwtBearer()` configurado desde el `JwtSettings` registrado (emisor, audiencia, clave HS256 compartida con el generador vía `JwtSettings.CreateSigningKey()`, solo HS256, `ClockSkew = 0`, `MapInboundClaims = false`); `AddAuthorization`, `UseAuthentication`/`UseAuthorization`. `ApiControllerBase` con la traducción `Error` → ProblemDetails movida desde `CategoriesController`, más `Unauthorized` → 401. `AuthController`: `POST /api/auth/register` (201 con `UserResponse`, sin `Location`; 400; 409), `POST /api/auth/login` (200 `{ accessToken, expiresAt }`; 400; 401), `GET /api/auth/me` con `[Authorize]` (200 `{ id, email }` del token; 401). Contratos `RegisterRequest`, `LoginRequest`, `CurrentUserResponse`. Sección Auth en `api.http`. El 401 del challenge de JwtBearer sale como ProblemDetails gracias a `UseStatusCodePages` (existente).
  - **Archivos:** creados `src/api/Controllers/ApiControllerBase.cs`, `src/api/Controllers/AuthController.cs`, `src/api/Contracts/Auth/RegisterRequest.cs`, `src/api/Contracts/Auth/LoginRequest.cs`, `src/api/Contracts/Auth/CurrentUserResponse.cs` · modificados `src/api/api.csproj`, `src/api/Program.cs`, `src/api/Controllers/CategoriesController.cs`, `src/api/api.http`, `src/infrastructure/Identity/JwtSettings.cs`, `src/infrastructure/Identity/JwtTokenGenerator.cs` · eliminados ninguno
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 88/88, IntegrationTests 1/1)
    - HTTP contra la API (`dotnet run`, perfil http) y MySQL local → `PASS`:
      - registro: 201 (email y nombre recortados), 409 con el email en mayúsculas, 400 `errors.email` con email inválido, 400 `errors.password` con los 3 mensajes de la política en español, 400 `email` + `password` con cuerpo vacío, 201 con email `o'josé-…@agora.test` (D-06)
      - login: 200 `{ accessToken, expiresAt }` (también con el email especial), 401 "Email o contraseña incorrectos." con contraseña mala y con email inexistente, 400 con campos vacíos
      - `/api/auth/me`: 200 `{ id, email }` con token válido; 401 ProblemDetails + `WWW-Authenticate: Bearer` sin token, con firma alterada, con otra clave, vencido (emitido hace 61 min), con otro emisor y con esquema `Basic`
      - categorías: 201, 409, 400 `errors.name`, 200, 404, 204, 404 tras borrar, 404 de ruta y lista sin token 200 — igual que antes
    - Esto cubre también lo que T-02 y T-03 dejaron `NOT_RUN` (creación real con Identity/MySQL, 409, mensajes de política, emails con caracteres especiales, `FindByCredentialsAsync` real) y confirma que Identity EF 9.0.23 funciona con el framework compartido 10.x.
    - Log de la API → `PASS` (sin `fail:` ni excepciones)
    - Revisor genérico (subagente) → sin críticos; 3 menores introducidos, corregidos (abajo); 2 preexistentes anotados en §7
  - **Limitaciones / desvíos:**
    - Ajustes menores (fila 34): `JwtSettings.CreateSigningKey()` (toca 2 archivos de infraestructura de T-03) para que firma y validación usen la misma clave; contrato `CurrentUserResponse` (D-05 pide id y email); `ApiControllerBase` como forma del helper compartido; `ClockSkew = 0`; registro 201 sin `Location` (no hay endpoint de usuario por id); `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.23.0 en `api` para alinear toda la familia `Microsoft.IdentityModel.*` en 8.23.0 (JwtBearer traía 8.19.2).
    - Datos de prueba creados en tu base local: usuarios `t04-1796150325@agora.test` y `o'josé-1796150325@agora.test` (contraseña `Clave#123`). La categoría de prueba se borró.
    - Con email inválido y contraseña débil a la vez, el 400 solo lista el email: la política de contraseña la aplica Identity, después de la validación de `application` (diseño de T-02).
    - `WWW-Authenticate` incluye el motivo del rechazo (`error_description`), comportamiento por defecto de JwtBearer.
  - **Commit:** `d3efd56` (bitácora fila 46)

### T-05 — Bearer en OpenAPI y Scalar
- **Estado:** `APPROVED` (2026-12-01, bitácora fila 45)
- **Objetivo:** poder pegar el token en Scalar y que viaje en las peticiones protegidas.
- **Alcance:** transformador en `AddOpenApi` que declara el esquema `Bearer` (http, `bearer`, formato JWT) y lo exige en las operaciones con `[Authorize]`; `MapScalarApiReference` con Bearer como esquema preferido. API exacta de Microsoft.OpenApi 2.x y Scalar 3.4.0 a confirmar contra los paquetes instalados.
- **Archivos previstos:** `src/api/Program.cs` (o `src/api/OpenApi/BearerSecuritySchemeTransformer.cs` si el transformador crece)
- **Dependencias:** T-04
- **Decisiones requeridas:** D-05
- **Criterios de aceptación:**
  - [x] `/openapi/v1.json` incluye `components.securitySchemes.Bearer` y `security` solo en las operaciones protegidas.
  - [x] En `/scalar` se puede ingresar el token y la llamada al endpoint protegido responde 200; sin token, 401.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx`
  - [x] `curl /openapi/v1.json` y revisar el esquema
  - [ ] Manual (usuario): login en `/scalar`, pegar token, llamar al endpoint protegido — `NOT_RUN` por el usuario; el agente lo hizo con un navegador automatizado (Playwright), ver Resultado
- **Resultado:**
  - **Hecho:** `BearerSecuritySchemeTransformer` (documento + operación): agrega `components.securitySchemes.Bearer` (`http`, `bearer`, `JWT`, con descripción) y `security: [{ Bearer: [] }]` solo en operaciones con `IAuthorizeData` y sin `IAllowAnonymous`. Registrado en `AddOpenApi`; Scalar con `AddPreferredSecuritySchemes(["Bearer"])`. API confirmada contra los XML de Microsoft.OpenApi 2.12.2 y Scalar.AspNetCore 3.4.0.
  - **Archivos:** creados `src/api/OpenApi/BearerSecuritySchemeTransformer.cs` · modificados `src/api/Program.cs` · eliminados ninguno
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 advertencias, 0 errores)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 88/88, IntegrationTests 1/1)
    - `curl /openapi/v1.json` → `PASS`: OpenAPI 3.1.1; `securitySchemes.Bearer` = `{type: http, scheme: bearer, bearerFormat: JWT}`; sin `security` global; `security` solo en `GET /api/auth/me` (no en register, login, categorías ni `/health`)
    - `/scalar` → `PASS`: config con `preferredSecurityScheme: ["Bearer"]`; panel "Selected Auth Type: Bearer" con la descripción
    - Navegador (Playwright, Chromium) en `/scalar` → `PASS`: token del login pegado en "Bearer Token" → "Test Request" de `/api/auth/me` sale con `Authorization: Bearer …` → 200; con el campo vacío → 401
    - Log de la API → `PASS` (sin `fail:` ni excepciones)
    - Revisor genérico (subagente) → sin críticos ni menores
    - Prueba manual del usuario en `/scalar` → `NOT_RUN` (opcional; la cubre la prueba con navegador)
  - **Limitaciones / desvíos:**
    - El transformador va en `src/api/OpenApi/` (opción prevista en el plan).
    - Detecta la protección por atributos (`[Authorize]`/`[AllowAnonymous]`). Si más adelante se protege con `RequireAuthorization()` o una `FallbackPolicy` (D-05 c, hoy descartada), habrá que ajustarlo (nota del revisor).
    - Scalar no recuerda el token al recargar la página (no se activó `EnablePersistentAuthentication`, fuera del alcance).
  - **Commit:** `aad4a5a` (bitácora fila 47)

## 7. Impacto y riesgos

- **Tipo de cambio:** mixto — aditivo en la API (endpoints nuevos), disruptivo en el esquema (migración) y en el pipeline (`Program.cs`).
- **Archivos que NO cambian:** `src/domain/**`, `src/application/Categories/**`, `src/infrastructure/Persistence/Configurations/CategoryConfiguration.cs`, `src/infrastructure/Persistence/Repositories/CategoryRepository.cs`, migraciones existentes, `compose.yaml`.
- **Tests que pueden fallar:** ninguno previsto; T-04 refactoriza `CategoriesController` (traducción de errores) → se verifica manualmente porque los tests unitarios no cubren el controller.
- **Dependencias externas afectadas:** ninguna (no hay clientes conocidos de la API).
- **Riesgos:**
  - Mezcla de versiones: Identity EF 10.x arrastra EF Core 10 y choca con Pomelo 9 → usar Identity EF 9.0.x (misma línea que EF 9.0.23) y confirmar en el build que no hay advertencias de downgrade/conflicto.
  - `IdentityDbContext` cambia la base de `AgoraDbContext` → revisar que la migración no toque `Categories`.
  - Secreto JWT en `.env` (ya ignorado por git) → solo un valor de ejemplo en `.env.example`; nunca en `appsettings*.json`.
  - API de Scalar/OpenAPI 2.x no verificada → T-05 confirma contra el paquete instalado antes de escribir código.
- **Nota para T-02 (revisor de T-01):** al registrar, asignar siempre `UserName = Email` para que el índice único `UserNameIndex` impida emails duplicados en registros simultáneos (`EmailIndex` no es único).
- **Observaciones fuera de alcance (no tocar sin pedirlo):**
  - `docs/contexts/_config.md` lista como falla preexistente de formato `src/api/Program.cs`; al 2026-12-01 `dotnet format --verify-no-changes` pasa (exit 0), así que esa entrada está desactualizada.
  - `src/api/api.http:3` todavía tiene la petición a `/weatherforecast/` de la plantilla, que ya no existe.
  - `Required(...)` está duplicado en `src/infrastructure/Identity/JwtSettings.cs` y `src/infrastructure/DependencyInjection.cs` (revisor de T-04; chico, no se unifica).

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-12-01 | — | `PLANNING` | Contexto creado a partir de la descripción del usuario; modo normal (Identity/JWT + migración) | `docs/contexts/USR-001-context.md` | Lectura de los archivos de §3; `dotnet --version`; `dotnet package search` de Pomelo, Identity EF y JwtBearer | Agente | — |
| 2 | 2026-12-01 | — | `DECISION` | D-01 a D-05 → opción a) ("D-01 a, D-02 a, D-03 a, D-04 a, D-05 a"); ID USR-001 aceptado | §5 | — | Usuario | — |
| 3 | 2026-12-01 | — | `PLAN_APPROVED` | "si apruebo el plan, empieza con T-01" | — | — | Usuario | — |
| 4 | 2026-12-01 | T-01 | `TASK_AUTHORIZED` | "empieza con T-01"; comprobaciones previas OK (plan aprobado, sin dependencias, D-01 y D-03 aprobadas, ninguna otra tarea abierta) | — | — | Usuario | — |
| 5 | 2026-12-01 | T-01 | `SCOPE_CHANGE` | Menor: se agrega `FullName` (D-02, máx. 150) a `ApplicationUser` y `ApplicationUserConfiguration.cs` en T-01 para que la tabla de usuarios salga completa en una sola migración; no cambia objetivo, contratos ni decisiones | `src/infrastructure/Identity/ApplicationUser.cs`, `src/infrastructure/Persistence/Configurations/ApplicationUserConfiguration.cs` | — | Agente | — |
| 6 | 2026-12-01 | T-01 | `IMPLEMENTATION` | Identity EF 9.0.23, `ApplicationUser`, `AgoraDbContext` → `IdentityDbContext`, `AddIdentityCore`, migración `AddIdentity` | Archivos del Resultado de T-01; `dotnet add package ... --version 9.0.23`; `dotnet ef migrations add AddIdentity` | — | Agente | — |
| 7 | 2026-12-01 | T-01 | `VERIFICATION` | build `PASS` (0/0); format `PASS` (exit 0); tests `PASS` (57/57 + 1/1); capas `PASS`; revisión migración `PASS`; revisor genérico sin críticos, 3 menores; `database update` `NOT_RUN` (sin autorización) | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx` | ver Resultado T-01 | Agente | — |
| 8 | 2026-12-01 | T-01 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 9 | 2026-12-01 | T-01 | `VERIFICATION` | El usuario informa que aplicó la migración ("ya hice la migración"); el agente lo confirma: `AddIdentity` aplicada, sin pendientes | `dotnet ef migrations list --project src/infrastructure --startup-project src/api` | `PASS` | Usuario + Agente | — |
| 10 | 2026-12-01 | T-01 | `TASK_APPROVED` | "apruebo T-01" | — | — | Usuario | — |
| 11 | 2026-12-01 | T-02 | `TASK_AUTHORIZED` | "sigue con T-02"; comprobaciones previas OK (plan aprobado, T-01 `APPROVED`, D-01 y D-02 aprobadas, ninguna otra tarea abierta) | — | — | Usuario | — |
| 12 | 2026-12-01 | T-01 | `COMMIT` | El usuario hizo commit de T-01 (detectado en `git status`/`git log`); incluye también `docs/contexts/CAT-001-context.md` (cierre de CAT-001) y este contexto | `6cc74c0` — 10 archivos, +1129/−13 | — | Usuario | `6cc74c0` |
| 13 | 2026-12-01 | T-02 | `SCOPE_CHANGE` | Menor: puerto `IUserAccounts` en la raíz de `application/Users/`; `SpanishIdentityErrorDescriber`; `ApplicationUser.FullNameMaxLength` = `UserRules.FullNameMaxLength`. Nueva decisión D-06 (caracteres permitidos en `UserName`), no bloquea T-02 | ver Resultado T-02 | — | Agente | — |
| 14 | 2026-12-01 | T-02 | `IMPLEMENTATION` | Caso de uso de registro, puerto, implementación con `UserManager`, describer en español, tests | Archivos del Resultado de T-02 | — | Agente | — |
| 15 | 2026-12-01 | T-02 | `VERIFICATION` | build `PASS`; format `PASS`; tests RegisterUser 18/18, suite 75/75 + 1/1; capas `PASS`; arranque de la API sin errores de DI | `dotnet build`; `dotnet format --verify-no-changes`; `dotnet test`; `dotnet run --project src/api` | `PASS` | Agente | — |
| 16 | 2026-12-01 | T-02 | `IMPLEMENTATION` | Correcciones del revisor: `Cascade(CascadeMode.Stop)` en `UserEmail` (un solo mensaje con email vacío) + test; `ThrowIfCancellationRequested` en `UserAccounts`; tests de propagación renombrados | `UserRules.cs`, `UserAccounts.cs`, `RegisterUserUseCaseTests.cs`, `RegisterUserCommandValidatorTests.cs` | — | Agente | — |
| 17 | 2026-12-01 | T-02 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; RegisterUser 20/20; suite 77/77 + 1/1; comportamiento real contra MySQL `NOT_RUN` (→ T-04) | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx` | ver Resultado T-02 | Agente | — |
| 18 | 2026-12-01 | T-02 | `READY_FOR_REVIEW` | Entregada al usuario; D-06 presentada | — | — | Agente | — |
| 19 | 2026-12-01 | — | `DECISION` | D-06 → b) ("D-06 b") | §5 | — | Usuario | — |
| 20 | 2026-12-01 | T-02 | `IMPLEMENTATION` | D-06 aplicada dentro de T-02, como se propuso al presentarla: `options.User.AllowedUserNameCharacters = string.Empty`; comentario de `InvalidUserName` actualizado | `src/infrastructure/DependencyInjection.cs`, `src/infrastructure/Identity/SpanishIdentityErrorDescriber.cs` | — | Agente | — |
| 21 | 2026-12-01 | T-02 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; suite 77/77 + 1/1 | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx` | `PASS` | Agente | — |
| 22 | 2026-12-01 | T-02 | `TASK_APPROVED` | "D-06 b, apruebo T-02" (aprobación dada con D-06 b) incluida en T-02 según la propuesta de la fila 18) | — | — | Usuario | — |
| 23 | 2026-12-01 | T-02 | `COMMIT` | Commit de T-02 detectado en `git log` | `ea21444` — 15 archivos, +477/−19 | — | Usuario | `ea21444` |
| 24 | 2026-12-01 | T-03 | `TASK_AUTHORIZED` | "sigue con T-03"; comprobaciones previas OK (T-02 `APPROVED`, D-01/D-03/D-04 aprobadas, ninguna otra tarea abierta) | — | — | Usuario | — |
| 25 | 2026-12-01 | T-03 | `SCOPE_CHANGE` | Menor: `ITokenGenerator` en la raíz de `application/Users/`; `TimeProvider.System` en DI; hash ficticio en login fallido; `JWT_SECRET` vacío en `.env.example` | ver Resultado T-03 | — | Agente | — |
| 26 | 2026-12-01 | T-03 | `IMPLEMENTATION` | Login, `ErrorType.Unauthorized`, puertos, `JwtSettings`, `JwtTokenGenerator`, `FindByCredentialsAsync`, `.env.example`, tests | Archivos del Resultado de T-03; `dotnet add package Microsoft.IdentityModel.JsonWebTokens --version 8.23.0` | — | Agente | — |
| 27 | 2026-12-01 | T-03 | `VERIFICATION` | build `PASS`; format `PASS`; Login 10/10; suite 87/87 + 1/1; arranque sin JWT / secreto corto / completo `PASS`; token real `PASS` | `dotnet build`; `dotnet format --verify-no-changes`; `dotnet test`; `dotnet run --project src/api`; programa en scratchpad | `PASS` | Agente | — |
| 28 | 2026-12-01 | T-03 | `IMPLEMENTATION` | Correcciones del revisor: hash ficticio, `now` truncado a segundos, `JWT_SECRET=` vacío, test `PasswordIsNotTrimmed` | `UserAccounts.cs`, `JwtTokenGenerator.cs`, `.env.example`, `LoginUseCaseTests.cs` | — | Agente | — |
| 29 | 2026-12-01 | T-03 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; Login 11/11; suite 88/88 + 1/1; token: `ExpiresAt` == `exp` exacto; `FindByCredentialsAsync` real `NOT_RUN` (→ T-04) | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx`; programa en scratchpad | ver Resultado T-03 | Agente | — |
| 30 | 2026-12-01 | T-03 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 31 | 2026-12-01 | T-03 | `TASK_APPROVED` | "apruebo T-03" | — | — | Usuario | — |
| 32 | 2026-12-01 | T-03 | `COMMIT` | Commit de T-03 detectado en `git log` (working tree limpio) | `ae3a02f` — 19 archivos, +400/−13 | — | Usuario | `ae3a02f` |
| 33 | 2026-12-01 | T-04 | `TASK_AUTHORIZED` | "sigue con T-04"; comprobaciones previas OK (T-03 `APPROVED`, D-02/D-04/D-05 aprobadas, ninguna otra tarea abierta); el `.env` ya tiene las variables `JWT_*` | — | — | Usuario | — |
| 34 | 2026-12-01 | T-04 | `SCOPE_CHANGE` | Menor: `JwtSettings.CreateSigningKey()` (clave compartida firma/validación); `CurrentUserResponse`; `ApiControllerBase` como helper compartido; `ClockSkew = 0`; 201 sin `Location`; `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.23.0 para alinear versiones | ver Resultado T-04 | — | Agente | — |
| 35 | 2026-12-01 | T-04 | `IMPLEMENTATION` | JwtBearer, `AuthController`, contratos, `ApiControllerBase`, `api.http` | Archivos del Resultado de T-04; `dotnet add src/api package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.13` | — | Agente | — |
| 36 | 2026-12-01 | T-04 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; suite 88/88 + 1/1; HTTP registro/login/me/categorías contra MySQL `PASS` (29 llamadas, ver Resultado) | `dotnet build`; `dotnet format --verify-no-changes`; `dotnet test`; `dotnet run --project src/api` + `curl`; tokens vencido/otra clave/otro emisor con programa en scratchpad | `PASS` | Agente | — |
| 37 | 2026-12-01 | T-04 | `IMPLEMENTATION` | Correcciones del revisor: `/me` con `sub`/`email` ausente o inválido → 401 (antes 500); referencias "CAT-001 D-06/D-16" en `ApiControllerBase`; IdentityModel alineado en 8.23.0 | `AuthController.cs`, `ApiControllerBase.cs`, `api.csproj` | — | Agente | — |
| 38 | 2026-12-01 | T-04 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; suite 88/88 + 1/1; `project.assets.json`: todos los `Microsoft.IdentityModel.*` y `System.IdentityModel.Tokens.Jwt` en 8.23.0; HTTP de nuevo: me 200/401/401, login malo 401, categoría inválida 400 | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx`; `curl` | ver Resultado T-04 | Agente | — |
| 39 | 2026-12-01 | T-04 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 40 | 2026-12-01 | T-04 | `TASK_APPROVED` | "apruebo T-04". Sin commit todavía: los archivos de T-04 están en el stage (`git add`) | — | — | Usuario | — |
| 41 | 2026-12-01 | T-05 | `TASK_AUTHORIZED` | "sigue con T-05"; comprobaciones previas OK (T-04 `APPROVED`, D-05 aprobada, ninguna otra tarea abierta) | — | — | Usuario | — |
| 42 | 2026-12-01 | T-05 | `IMPLEMENTATION` | `BearerSecuritySchemeTransformer` (documento + operación) y Bearer preferido en Scalar | `src/api/OpenApi/BearerSecuritySchemeTransformer.cs`, `src/api/Program.cs` | — | Agente | — |
| 43 | 2026-12-01 | T-05 | `VERIFICATION` | build `PASS` (0/0); format `PASS`; suite 88/88 + 1/1; `/openapi/v1.json` `PASS`; Scalar en navegador: con token 200, sin token 401 `PASS`; revisor sin hallazgos; prueba manual del usuario `NOT_RUN` (opcional) | `dotnet build Agora.slnx`; `dotnet format Agora.slnx --verify-no-changes`; `dotnet test Agora.slnx`; `curl /openapi/v1.json`; `playwright-cli` | ver Resultado T-05 | Agente | — |
| 44 | 2026-12-01 | T-05 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 45 | 2026-12-01 | T-05 | `TASK_APPROVED` | "apruebo T-05, cierra USR-001". La prueba manual del usuario en `/scalar` quedó `NOT_RUN` (declarada como opcional y cubierta con navegador automatizado al entregar) | — | — | Usuario | — |
| 46 | 2026-12-01 | T-04 | `COMMIT` | Commit de T-04 detectado en `git log` | `d3efd56` — 12 archivos, +277/−47 | — | Usuario | `d3efd56` |
| 47 | 2026-12-01 | T-05 | `COMMIT` | Commit de T-05 detectado en `git log` | `aad4a5a` — 3 archivos, +90/−12 | — | Usuario | `aad4a5a` |
| 48 | 2026-12-01 | — | `VERIFICATION` | Verificación global de cierre: build 0 advertencias / 0 errores; UnitTests 88/88, IntegrationTests 1/1 | `dotnet build Agora.slnx && dotnet test Agora.slnx` | `PASS` | Agente | — |
| 49 | 2026-12-01 | — | `CLOSURE` | El usuario pide cerrar; T-01 a T-05 `APPROVED`, sin decisiones `PENDING` ni `CHANGES_REQUESTED`, verificación global `PASS`; contexto → `COMPLETED` | — | — | Usuario + Agente | — |

## 9. Cierre

El contexto pasa a `COMPLETED` solo si se cumplen todas las condiciones:

- [x] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario.
- [x] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`.
- [x] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx` → `PASS` (0/0; 88/88 + 1/1; fila 48)
- [x] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora (no hubo).
- [x] La bitácora está al día.

**Excepciones aceptadas:** ninguna

**Commits:**

| Commit | Tareas |
|---|---|
| `6cc74c0` | T-01 |
| `ea21444` | T-02 |
| `ae3a02f` | T-03 |
| `d3efd56` | T-04 |
| `aad4a5a` | T-05 |

**Resumen final:** usuarios con ASP.NET Core Identity (tablas `AspNet*` en MySQL), registro público y login por email que emite un JWT HS256 de 60 min, validado por JwtBearer; `GET /api/auth/me` es el único endpoint protegido (categorías siguen abiertas) y Scalar envía el token Bearer. Pendiente fuera de alcance: refresh tokens, roles/permisos, proteger categorías, y la petición `/weatherforecast/` sobrante en `api.http`.
