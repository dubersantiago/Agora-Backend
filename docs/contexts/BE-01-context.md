# BE-01 — Context: rol cajero y registro de usuarios solo para el admin

## 1. Estado general

- **ID:** BE-01
- **Modo:** normal (autenticación y autorización; además cambia un contrato público)
- **Estado del contexto:** `COMPLETED` (2026-12-28, bitácora fila 18)
- **Spec / brief:** tarjeta de Trello BE-01 (https://trello.com/c/gAFIdDJG) y su desglose en Backlog POS
- **Área:** `src/infrastructure/Identity/`, `src/api/Controllers/AuthController.cs`, `src/api/api.http`
- **Rama de trabajo:** `development`
- **Creado:** 2026-12-28
- **Última actualización:** 2026-12-28
- **Plan aprobado por el usuario:** sí (2026-12-28, bitácora fila 3)
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

Estados de contexto, tarea y decisión: los de `.claude/skills/sdd-planificacion/templates/context-template.md`.

## 2. Objetivo y alcance

### Objetivo
Que exista el rol cajero y que solo el admin pueda crear usuarios.

### Incluye
- Rol cajero, creado al arrancar la API.
- `POST /api/auth/register` exige token de admin (401 sin token, 403 sin el rol).
- El admin indica el rol con un campo `role` (D-02); el usuario puede iniciar sesión.

### No incluye
- Bitácora de la creación de usuarios (según D-01).
- Desactivar usuarios, cambiar rol o clave (BE-03).
- Permisos del cajero sobre otros endpoints.
- Registro público de clientes (e-commerce futuro): será otro trabajo.
- Migraciones o cambios en `AgoraDbContext`: los roles son filas de las tablas de Identity existentes.

### Restricciones
- Solución mínima, sin abstracciones no pedidas.

## 3. Fuentes consultadas

- **Brief:** tarjeta BE-01 y la tarjeta "Agregar el rol cajero y restringir POST /api/auth/register al admin (BE-01)" (Backlog POS). Criterio de "Terminado" de esta última: "sin token responde 401; con un cajero, 403; el admin crea un cajero que puede iniciar sesión, y la creación queda en la bitácora".
- **No consultado:** `historias/backend.md`, `00-contexto` (Permisos) y `R-AUD-03`, citados por las tarjetas; no están en el repo.
- **Archivos del proyecto leídos:** `CLAUDE.md`, `docs/contexts/_config.md`, `docs/contexts/USR-002-context.md`, `AuthController.cs`, `ApiControllerBase.cs`, `Program.cs`, `Contracts/Auth/*`, `infrastructure/Identity/*`, `infrastructure/DependencyInjection.cs`, `api.http`; `USR-001-context.md` (D-02).
- **Contratos e interfaces:** `POST /api/auth/register` → forma actual leída del código; el cambio de autorización sale de la tarjeta; el cuerpo y el nombre del rol salen de D-02, D-04 y D-05 (no verificados con spec ni con el front).

## 4. Estado actual verificado

> Fuente: lectura de código. Nada se reprodujo en ejecución.

- `register` es público (`src/api/Controllers/AuthController.cs:17-36`); fue decisión D-02 de USR-001, que este trabajo reemplaza.
- El único rol es `Admin` (`src/infrastructure/Identity/AppRoles.cs`).
- `UserAccounts.CreateAsync` crea el usuario sin rol (`src/infrastructure/Identity/UserAccounts.cs`).
- `AdminSeeder.SeedAsync` crea el rol `Admin` y el usuario admin; sale antes de crear nada si faltan `ADMIN_EMAIL` y `ADMIN_PASSWORD`.
- `[Authorize(Roles = AppRoles.Admin)]` ya se usa en categorías y productos; `Program.cs` ya configura `RoleClaimType`.
- No hay tests de `AuthController` ni de `infrastructure`: `UnitTests` cubre `application` y `domain`.

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | La creación en la bitácora, que aún no existe (BE-02) | a) dejarlo para BE-02 · b) hacer BE-02 antes | a) BE-01 no declara dependencias | a) | — | `APPROVED` | 2026-12-28 | Usuario |
| D-02 | Qué rol recibe el usuario que crea el admin | a) siempre cajero · b) campo `role` en el cuerpo | a) | b) campo `role`: a futuro habrá clientes de un e-commerce sobre esta API | T-02 | `APPROVED` | 2026-12-28 | Usuario |
| D-03 | Usuarios ya registrados sin rol | a) dejarlos · b) asignarles cajero | a) | a) | T-02 | `APPROVED` | 2026-12-28 | Usuario |
| D-04 | Nombre del rol | a) `Cajero` · b) `Cashier` | a) | a) `Cajero` | T-02 | `APPROVED` | 2026-12-28 | Usuario |
| D-05 | Valores de `role` y qué pasa si se omite | a) opcional, `Cajero` o `Admin`, por defecto `Cajero`; otro valor → 400 · b) obligatorio, `Cajero` o `Admin` · c) solo `Cajero` | a) no obliga a enviarlo y permite crear otro admin | a) opcional, `Cajero` o `Admin`, por defecto `Cajero` | T-02 | `APPROVED` | 2026-12-28 | Usuario |

## 6. Plan de tareas

El orden importa: `register` se cierra antes de aceptar `role`; al revés, cualquiera podría crearse como `Admin`.

### T-01 — `register` solo para el admin
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 9)
- **Objetivo:** que solo el admin cree usuarios.
- **Alcance:** `[Authorize(Roles = AppRoles.Admin)]` y respuestas 401/403 declaradas en `register`; comentarios que dicen que el registro es público (`AuthController`, `AdminSeeder`); `api.http` con el token del admin y el caso 401.
- **Archivos previstos:** `src/api/Controllers/AuthController.cs`, `src/api/api.http`, `src/infrastructure/Identity/AdminSeeder.cs`
- **Dependencias:** ninguna
- **Decisiones requeridas:** ninguna
- **Criterios de aceptación:**
  - [x] `register` sin token → 401.
  - [x] `register` con token de un usuario sin rol `Admin` → 403.
  - [x] `register` con token de admin → 201.
  - [x] `login` y `/me` no cambian.
  - [x] El OpenAPI marca `register` con seguridad Bearer.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx`
  - [x] Prueba manual: los tres casos de `register` y `/openapi/v1.json`.
  - [x] Revisor genérico de `sdd-verificacion`.
- **Resultado:**
  - **Hecho:** `register` exige el rol `Admin` y declara 401/403; comentarios actualizados; `api.http` envía el token del admin e incluye el caso 401.
  - **Archivos:** modificados `src/api/Controllers/AuthController.cs`, `src/api/api.http`, `src/infrastructure/Identity/AdminSeeder.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 0 advertencias)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 182/182, IntegrationTests 1/1)
    - En ejecución (API y `agora-mysql` locales): sin token 401; admin 201; usuario sin rol 403; login del usuario nuevo 200; `/me` 200 con `roles: []`; OpenAPI con `Bearer` y 201/400/401/403/409 → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** la prueba dejó el usuario `be01-t01@agora.test` en la base local. Sin tests automáticos de la autorización.
  - **Commit:** `006821e`

### T-02 — Rol `Cajero` y campo `role` en `register`
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 15)
- **Objetivo:** que el admin cree usuarios con rol.
- **Alcance:** nombres de rol en `application` para que el validador los use (`AppRoles` los referencia); `role` en `RegisterRequest`, `RegisterUserCommand`, validador, caso de uso e `IUserAccounts.CreateAsync`; `UserAccounts` crea el usuario y asigna el rol en una transacción; `AdminSeeder` crea `Cajero` siempre, también sin `ADMIN_*`; tests y `api.http`.
- **Archivos previstos:** `src/application/Users/{UserRoles (nuevo),IUserAccounts}.cs`, `Commands/RegisterUserCommand.cs`, `Validators/RegisterUserCommandValidator.cs`, `UseCases/RegisterUserUseCase.cs`, `src/infrastructure/Identity/{AppRoles,AdminSeeder,UserAccounts}.cs`, `src/api/Contracts/Auth/RegisterRequest.cs`, `src/api/Controllers/AuthController.cs`, `src/api/api.http`, `tests/UnitTests/Application/{FakeUserAccounts,RegisterUserUseCaseTests,RegisterUserCommandValidatorTests}.cs`
- **Dependencias:** T-01
- **Decisiones requeridas:** D-02, D-03, D-04, D-05
- **Criterios de aceptación:**
  - [x] Al arrancar existe el rol `Cajero`; un segundo arranque no falla.
  - [x] El usuario creado queda con el rol según D-05, inicia sesión y `/me` lo devuelve.
  - [x] Un `role` no permitido → 400 con error en `role`, sin crear el usuario.
  - [x] `register` con token de cajero → 403.
  - [x] El admin sembrado sigue con `Admin`; los usuarios existentes no cambian.
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx`
  - [x] `dotnet format Agora.slnx --verify-no-changes`
  - [x] `dotnet test Agora.slnx`
  - [x] Prueba manual: crear cajero, login, `/me`, 403 y 400.
  - [x] Revisor genérico de `sdd-verificacion`.
- **Resultado:**
  - **Hecho:** rol `Cajero` creado al arrancar; `register` acepta `role` opcional (`Cajero` por defecto o `Admin`); usuario y rol se guardan en una transacción; tests y `api.http`.
  - **Archivos:** creados `src/application/Users/UserRoles.cs` · modificados `IUserAccounts.cs`, `RegisterUserCommand.cs`, `RegisterUserCommandValidator.cs`, `RegisterUserUseCase.cs`, `AppRoles.cs`, `AdminSeeder.cs`, `UserAccounts.cs`, `RegisterRequest.cs`, `AuthController.cs`, `api.http`, `FakeUserAccounts.cs`, `RegisterUserUseCaseTests.cs`, `RegisterUserCommandValidatorTests.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 0 advertencias)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS`
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 188/188, IntegrationTests 1/1)
    - Local, dos arranques: rol `Cajero` creado una vez; admin `["Admin"]`; alta sin `role` 201 y `/me` `["Cajero"]`; cajero → `register` 403; `role: Cliente` → 400 sin crear usuario; usuario de T-01 sigue sin rol → `PASS`
    - Alta con `role: Admin` en ejecución → `NOT_RUN` (cubierto por test unitario del caso de uso con fake)
    - Rollback de la transacción si falla la asignación → `NOT_RUN` (no se forzó el fallo)
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** quedan en la base local `be01-t01@agora.test` (sin rol) y `be01-t02@agora.test` (`Cajero`).
  - **Commit:** `43fd922`

## 7. Impacto y riesgos

- **Tipo de cambio:** disruptivo (`register` deja de ser público).
- **Archivos que NO cambian:** migraciones, `AgoraDbContext`, `Program.cs`, otros controllers.
- **Tests que pueden fallar:** los de registro, por el parámetro nuevo (T-02).
- **Riesgos:**
  - Un cliente que use el registro público dejará de funcionar (no verificado en el front).
  - Sin `ADMIN_EMAIL` y `ADMIN_PASSWORD` ni admin previo, nadie puede crear usuarios.
  - La autorización y la asignación del rol no tienen tests automáticos; se verifican a mano.

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-12-28 | — | `PLANNING` | Contexto creado a partir de las tarjetas de Trello | `docs/contexts/BE-01-context.md` | Leídos los archivos de §3; sin ejecución | Agente | — |
| 2 | 2026-12-28 | — | `DECISION` | Usuario: D-01 a), D-02 b), D-03 a), D-04 a). Plan reordenado: cerrar `register` pasa a T-01; rol y campo `role` a T-02. Surge D-05 | `docs/contexts/BE-01-context.md` | — | Usuario | — |
| 3 | 2026-12-28 | — | `PLAN_APPROVED` | Usuario: "apruebo el plan" | — | — | Usuario | — |
| 4 | 2026-12-28 | — | `DECISION` | Usuario: "D-05 opcional Cajero o Admin" → opción a) (por defecto `Cajero`) | — | — | Usuario | — |
| 5 | 2026-12-28 | T-01 | `TASK_AUTHORIZED` | Usuario: "empieza con T-01"; comprobaciones previas OK | — | — | Usuario | — |
| 6 | 2026-12-28 | T-01 | `IMPLEMENTATION` | `register` solo para `Admin`; comentarios y `api.http` | `AuthController.cs`, `api.http`, `AdminSeeder.cs` | — | Agente | — |
| 7 | 2026-12-28 | T-01 | `VERIFICATION` | build, format, test (182/182 + 1/1), llamadas locales (401, 201, 403, OpenAPI), revisión en sesión principal | ver Resultado T-01 | `PASS` | Agente | — |
| 8 | 2026-12-28 | T-01 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 9 | 2026-12-28 | T-01 | `TASK_APPROVED` | Usuario: "apruebo T-01" | — | — | Usuario | — |
| 10 | 2026-12-28 | T-01 | `COMMIT` | Visto en `git log`: "feat: restringe registro de usuarios solo a admin y actualiza documentación" | `git log` | — | Agente | `006821e` |
| 11 | 2026-12-28 | T-02 | `TASK_AUTHORIZED` | Usuario: "vamos con T-02"; comprobaciones previas OK | — | — | Usuario | — |
| 12 | 2026-12-28 | T-02 | `IMPLEMENTATION` | Rol `Cajero` y campo `role` | ver Resultado T-02 | — | Agente | — |
| 13 | 2026-12-28 | T-02 | `VERIFICATION` | build, format, test (188/188 + 1/1), llamadas locales | ver Resultado T-02 | `PASS`; `NOT_RUN`: alta `Admin` en ejecución y rollback | Agente | — |
| 14 | 2026-12-28 | T-02 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 15 | 2026-12-28 | T-02 | `TASK_APPROVED` | Usuario: "apruebo T-02" | — | — | Usuario | — |
| 16 | 2026-12-28 | T-02 | `COMMIT` | Visto en `git log`: "feat: agrega rol opcional en registro de usuarios y actualiza documentación correspondiente" | `git log` | — | Agente | `43fd922` |
| 17 | 2026-12-28 | — | `VERIFICATION` | Global: `dotnet build Agora.slnx` (0 errores, 0 advertencias) y `dotnet test` (188/188 + 1/1) | comandos indicados | `PASS` | Agente | — |
| 18 | 2026-12-28 | — | `CLOSURE` | Usuario: "cierra BE-01". `register` solo para `Admin`, con `role` opcional `Cajero`/`Admin`. La bitácora de creación de usuarios queda para BE-02 (D-01) | — | — | Usuario | — |

## 9. Cierre

- [x] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario.
- [x] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`.
- [x] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx`
- [x] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora.
- [x] La bitácora está al día.

**Excepciones aceptadas:** ninguna

**Commits:**

| Commit | Tareas |
|---|---|
| `006821e` | T-01 |
| `43fd922` | T-02 |
