# BE-03 — Context: desactivar usuarios, cambiar rol y clave

## 1. Estado general

- **ID:** BE-03 (numeración de Trello; en `backend.md` del 2026-12-11 es BE-02)
- **Modo:** normal (autenticación y autorización, migración, contrato nuevo)
- **Estado del contexto:** `COMPLETED` (2026-12-28, bitácora fila 35)
- **Spec / brief:** tarjeta de Trello BE-03 (https://trello.com/c/M5vMeYQP)
- **Área:** `src/application/Users/`, `src/infrastructure/Identity/`, `src/infrastructure/Persistence/`, `src/api/`
- **Rama de trabajo:** `teat/backend-BE`
- **Creado:** 2026-12-28
- **Última actualización:** 2026-12-28
- **Plan aprobado por el usuario:** sí (2026-12-28, bitácora fila 3)
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

Estados de contexto, tarea y decisión: los de `.claude/skills/sdd-planificacion/templates/context-template.md`.

## 2. Objetivo y alcance

### Objetivo
Que el admin pueda desactivar usuarios, cambiarles el rol y la clave, con registro en la bitácora.

### Incluye
- Desactivar (y reactivar según D-03), cambiar rol y cambiar clave, solo para `Admin`.
- Una entrada de bitácora por acción, en la misma transacción, sin guardar la clave.
- Que un usuario desactivado no pueda entrar, y el efecto sobre sus tokens según D-01.
- Lista de usuarios según D-04.

### No incluye
- Borrar usuarios.
- Login y login fallido en la bitácora (BE-07).
- Cierre por inactividad (BE-05).
- Ediciones simultáneas (BE-02 D-06).
- Recuperar clave por correo.

### Restricciones
- Solución mínima, sin abstracciones no pedidas.

## 3. Fuentes consultadas

- **Brief:** tarjetas de Trello BE-03 y FE-03 (https://trello.com/c/RS0tISLY).
- **Documentos (`~/Descargas/docs`, 2026-12-11):** `00-contexto.md` (Permisos), `05-fiscal-reportes.md` (R-AUD-03, Seguridad), `decisiones.md`, `Historias Usuario/README.md` (no hay regla `R-` para usuarios).
- **Archivos del proyecto leídos:** `ApplicationUser.cs`, `AdminSeeder.cs`, `UserAccounts.cs`, `JwtTokenGenerator.cs`, `JwtSettings.cs`, `Program.cs`, `AuthController.cs`, `IUserAccounts.cs`, `LoginUseCase.cs`, `RegisterUserCommandValidator.cs`, `UserRules.cs`.
- **Contratos e interfaces:** endpoints nuevos → propuestos aquí, no verificados con spec ni con el front.

## 4. Estado actual verificado

> Fuente: lectura de código. Nada se reprodujo en ejecución.

- `ApplicationUser` no tiene estado activo/inactivo.
- El JWT vale 60 min y se valida sin consultar la base (`Program.cs`): un cambio en el usuario no afecta tokens ya emitidos.
- `AddIdentityCore` no registra proveedores de token: no hay reset de clave por token.
- `AdminSeeder` vuelve a asignar `Admin` a `ADMIN_EMAIL` en cada arranque si no lo tiene.
- Hay usuarios sin rol en bases existentes (BE-01 D-03).

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | Tokens ya emitidos tras desactivar, cambiar rol o clave | a) dejan de servir al instante · b) siguen hasta vencer | a) | a) | T-01 | `APPROVED` | 2026-12-28 | Usuario |
| D-02 | Admin sobre sí mismo | a) no puede desactivarse ni cambiar su rol; sí su clave · b) solo se protege al último admin activo | a) | a) | T-02, T-03 | `APPROVED` | 2026-12-28 | Usuario |
| D-03 | Reactivar usuarios | a) sí · b) solo desactivar | a) | a) | T-02 | `APPROVED` | 2026-12-28 | Usuario |
| D-04 | Endpoint para listar usuarios | a) incluir `GET /api/users` · b) no | a) | a) | T-05 | `APPROVED` | 2026-12-28 | Usuario |
| D-05 | Quién cambia claves | a) solo el admin · b) además cada usuario la suya | a) | a) | T-04 | `APPROVED` | 2026-12-28 | Usuario |
| D-06 | `AdminSeeder` devuelve el rol `Admin` a `ADMIN_EMAIL` | a) dejarlo como recuperación · b) asignar solo al crear | a) | a) | T-03 | `APPROVED` | 2026-12-28 | Usuario |

## 6. Plan de tareas

Notas técnicas: columna `IsActive` (verdadero para los usuarios existentes); endpoints en `api/users`, un caso de uso por acción; cada escritura y su entrada de bitácora en una transacción, como `UserAccounts.CreateAsync`; un usuario tiene un solo rol.

Verificaciones de todas las tareas: `dotnet build Agora.slnx`, `dotnet format Agora.slnx --verify-no-changes`, `dotnet test Agora.slnx`, prueba contra la API y MySQL locales, revisor genérico de `sdd-verificacion`.

### T-01 — Estado activo y corte de sesiones
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 9)
- **Objetivo:** que un usuario inactivo no entre y que sus tokens sigan D-01.
- **Alcance:** columna y migración; login rechaza inactivos con el mismo 401; con D-01 a), sello de seguridad en el token y comprobación en la base al validarlo.
- **Archivos previstos:** `ApplicationUser.cs`, `ApplicationUserConfiguration.cs`, `Migrations/*`, `UserAccounts.cs`, `JwtTokenGenerator.cs`, `ITokenGenerator.cs`, `LoginUseCase.cs`, `Program.cs`, tests
- **Dependencias:** ninguna
- **Decisiones requeridas:** D-01
- **Criterios de aceptación:**
  - [x] Los usuarios existentes quedan activos.
  - [x] Un inactivo recibe 401 al hacer login.
  - [x] Con D-01 a), el token de un inactivo responde 401. Los tokens emitidos antes del cambio obligan a entrar de nuevo.
- **Resultado:**
  - **Hecho:** `ApplicationUser.IsActive`; login rechaza inactivos; el token lleva el hash del sello de seguridad y `SessionValidator` lo comprueba en la base en cada petición autenticada.
  - **Archivos:** creados `SessionValidator.cs`, `Migrations/20261228163703_AddUserIsActive{,.Designer}.cs`, `tests/IntegrationTests/Users/SessionTests.cs` · modificados `ApplicationUser.cs`, `JwtTokenGenerator.cs`, `UserAccounts.cs`, `infrastructure/DependencyInjection.cs`, `AgoraDbContextModelSnapshot.cs`, `ITokenGenerator.cs`, `IUserAccounts.cs`, `LoginUseCase.cs`, `Program.cs`, `FakeTokenGenerator.cs`, `FakeUserAccounts.cs`, `LoginUseCaseTests.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 196/196, IntegrationTests 20/20)
    - Migración aplicada en `agora-mysql`; usuarios existentes activos → `PASS`
    - API local: activo login 200 y `/me` 200; inactivo `/me` 401, login 401, GET público 200; sello renovado `/me` 401; nuevo login 200 → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** ajustes menores: el token lleva el hash del sello y no el sello; el valor por defecto `true` se puso a mano en la migración generada. T-02 y T-03 deben renovar el sello al cambiar estado o rol.
  - **Commit:** `1dbd869`

### T-02 — Desactivar (y reactivar)
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 15)
- **Objetivo:** cambiar el estado de un usuario.
- **Alcance:** `PUT /api/users/{id}/status` con `isActive`; `USUARIO_DESACTIVADO` / `USUARIO_ACTIVADO`.
- **Archivos previstos:** `UsersController.cs` (nuevo), `Contracts/Users/`, `application/Users/`, `UserAccounts.cs`, `AuditActions.cs`, `DependencyInjection.cs`, tests
- **Dependencias:** T-01
- **Decisiones requeridas:** D-02, D-03
- **Criterios de aceptación:**
  - [x] Solo `Admin` (401 / 403); usuario inexistente → 404.
  - [x] Cambia el estado y deja la entrada; sin cambio real no deja nada.
  - [x] Se cumple D-02.
- **Resultado:**
  - **Hecho:** `PUT /api/users/{id}/status` con `isActive`, solo `Admin`; responde 204. El admin no puede desactivarse (409). Cada cambio renueva el sello de seguridad y deja `USUARIO_DESACTIVADO` o `USUARIO_ACTIVADO` en la misma transacción.
  - **Archivos:** creados `UsersController.cs`, `Contracts/Users/UpdateUserStatusRequest.cs`, `ChangeUserStatusCommand.cs`, `ChangeUserStatusCommandValidator.cs`, `ChangeUserStatusUseCase.cs`, `UserStatusTests.cs`, `ChangeUserStatusUseCaseTests.cs` · modificados `application/DependencyInjection.cs`, `IUserAccounts.cs`, `AuditActions.cs`, `UserAccounts.cs`, `FakeUserAccounts.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 6 advertencias `NU1903`)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 200/200, IntegrationTests 24/24)
    - API y MySQL locales: sin token 401, `Cajero` 403, inexistente 404, sin `isActive` 400, admin a sí mismo 409, desactivar y reactivar 204, token anterior 401, login inactivo 401, login reactivado 200, entradas en `AuditEntries` → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** la spec no define la respuesta: se eligió 204 sin cuerpo. `NU1903` (`Microsoft.Bcl.Cryptography` 10.0.2, gravedad alta) queda fuera de alcance. La prueba local dejó el usuario `t02-prueba@agora.test` inactivo y sus entradas de bitácora en la base de desarrollo.
  - **Commit:** `829908b`

### T-03 — Cambiar rol
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 21)
- **Objetivo:** cambiar entre `Admin` y `Cajero`.
- **Alcance:** `PUT /api/users/{id}/role` con `role`; `ROL_CAMBIADO` con antes y después.
- **Archivos previstos:** los de T-02 y `AdminSeeder.cs` si D-06 b)
- **Dependencias:** T-02
- **Decisiones requeridas:** D-02, D-06
- **Criterios de aceptación:**
  - [x] Solo `Admin`; rol no válido → 400; inexistente → 404.
  - [x] El usuario queda con un solo rol y queda la entrada; el mismo rol no deja nada.
  - [x] Se cumple D-02.
- **Resultado:**
  - **Hecho:** `PUT /api/users/{id}/role` con `role`, solo `Admin`; responde 204. El admin no puede cambiar su rol (409). El usuario queda solo con el rol pedido, se renueva el sello y queda `ROL_CAMBIADO` en la misma transacción.
  - **Archivos:** creados `UpdateUserRoleRequest.cs`, `ChangeUserRoleCommand.cs`, `ChangeUserRoleCommandValidator.cs`, `ChangeUserRoleUseCase.cs`, `UserRoleTests.cs`, `ChangeUserRoleUseCaseTests.cs` · modificados `UsersController.cs`, `application/DependencyInjection.cs`, `IUserAccounts.cs`, `AuditActions.cs`, `UserAccounts.cs`, `FakeUserAccounts.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 6 advertencias `NU1903`)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 206/206, IntegrationTests 30/30)
    - API y MySQL locales: sin token 401, `Cajero` 403, rol no válido 400, inexistente 404, admin a sí mismo 409, mismo rol 204 sin cortar la sesión, cambios 204, token anterior 401, `/me` con el rol nuevo, entradas en `AuditEntries` → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** 204 sin cuerpo, igual que T-02. Con D-06 a), si se baja a `Cajero` el usuario de `ADMIN_EMAIL`, al reiniciar `AdminSeeder` le suma `Admin` y queda con dos roles (lectura de código, no probado).
  - **Commit:** `7575825`

### T-04 — Cambiar clave
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 27)
- **Objetivo:** que el admin ponga una clave nueva.
- **Alcance:** `PUT /api/users/{id}/password` con `password`; `CLAVE_CAMBIADA` sin valores.
- **Archivos previstos:** los de T-02
- **Dependencias:** T-02
- **Decisiones requeridas:** D-05
- **Criterios de aceptación:**
  - [x] Solo quien diga D-05; clave que no cumple la política → 400 y la anterior sigue sirviendo.
  - [x] La nueva permite entrar y la anterior no.
  - [x] La entrada no contiene la clave.
- **Resultado:**
  - **Hecho:** `PUT /api/users/{id}/password` con `password`, solo `Admin`; responde 204. Identity comprueba la política; el cambio renueva el sello y deja `CLAVE_CAMBIADA` sin valores en la misma transacción.
  - **Archivos:** creados `UpdateUserPasswordRequest.cs`, `ChangeUserPasswordCommand.cs`, `ChangeUserPasswordCommandValidator.cs`, `ChangeUserPasswordUseCase.cs`, `UserPasswordTests.cs`, `ChangeUserPasswordUseCaseTests.cs` · modificados `UsersController.cs`, `application/DependencyInjection.cs`, `IUserAccounts.cs`, `AuditActions.cs`, `UserAccounts.cs`, `FakeUserAccounts.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 6 advertencias `NU1903`)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 210/210, IntegrationTests 34/34)
    - API y MySQL locales: sin token 401, `Cajero` 403, inexistente 404, sin clave 400, clave débil 400 y la anterior sigue sirviendo, cambio 204, token anterior 401, login anterior 401, login nuevo 200, entrada sin valores, claves ausentes del log de la API → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** 204 sin cuerpo, igual que T-02 y T-03. Si el admin cambia su propia clave, su token deja de servir y debe entrar de nuevo (D-01 a); cubierto por test del caso de uso, no probado contra la API.
  - **Commit:** `d7ed1e5`

### T-05 — Listar usuarios (si D-04 a)
- **Estado:** `APPROVED` (2026-12-28, bitácora fila 34)
- **Objetivo:** que el admin vea a quién administrar.
- **Alcance:** `GET /api/users` con `id`, `email`, `fullName`, `role`, `isActive`.
- **Archivos previstos:** `UsersController.cs`, `application/Users/`, `UserAccounts.cs`, tests
- **Dependencias:** T-02
- **Decisiones requeridas:** D-04
- **Criterios de aceptación:**
  - [x] Solo `Admin`; devuelve todos los usuarios, sin datos de la clave.
- **Resultado:**
  - **Hecho:** `GET /api/users`, solo `Admin`: `id`, `email`, `fullName`, `role`, `isActive` de todos los usuarios, ordenados por email.
  - **Archivos:** creados `UserListItemResponse.cs`, `ListUsersUseCase.cs`, `UserListTests.cs` · modificados `UsersController.cs`, `application/DependencyInjection.cs`, `IUserAccounts.cs`, `UserAccounts.cs`, `FakeUserAccounts.cs`
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 6 advertencias `NU1903`)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 210/210, IntegrationTests 35/35)
    - API y MySQL locales: sin token 401, `Cajero` 403, `Admin` 200 con 18 usuarios (igual que `AspNetUsers`), solo los cinco campos, ordenados por email → `PASS`
    - Revisión genérica en la sesión principal, sin subagente → `PASS`, sin hallazgos
  - **Limitaciones / desvíos:** ajustes menores: `role` es `null` si el usuario no tiene rol (BE-01 D-03) y `Admin` si tiene dos. Sin paginación ni filtros (no pedidos).
  - **Commit:** pendiente

## 7. Impacto y riesgos

- **Tipo de cambio:** mixto (endpoints nuevos; con D-01 a) cambia la validación de todo token).
- **Archivos que NO cambian:** productos, categorías.
- **Tests que pueden fallar:** login y registro (firmas de `IUserAccounts` e `ITokenGenerator`).
- **Riesgos:**
  - D-01 a) agrega una consulta a la base por cada petición autenticada.
  - Al desplegar D-01 a), todas las sesiones abiertas se cierran.
  - Un error en la validación del token deja fuera a todos los usuarios.

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-12-28 | — | `PLANNING` | Contexto creado a partir de la tarjeta de Trello | `docs/contexts/BE-03-context.md` | Leído lo de §3; sin ejecución | Agente | — |
| 2 | 2026-12-28 | — | `DECISION` | Usuario: "ok apruebo el plan con las decisiones recomendadas" → D-01 a D-06: a) | — | — | Usuario | — |
| 3 | 2026-12-28 | — | `PLAN_APPROVED` | Mismo mensaje | — | — | Usuario | — |
| 4 | 2026-12-28 | T-01 | `TASK_AUTHORIZED` | Usuario: "autorizo T-01"; comprobaciones previas OK | — | — | Usuario | — |
| 5 | 2026-12-28 | T-01 | `IMPLEMENTATION` | Estado activo, migración y validación de sesión | ver Resultado T-01 | — | Agente | — |
| 6 | 2026-12-28 | T-01 | `SCOPE_CHANGE` | Menor: hash del sello en el token; `defaultValue: true` en la migración | — | — | Agente | — |
| 7 | 2026-12-28 | T-01 | `VERIFICATION` | build, format, test (196/196 + 20/20), migración en local, prueba de API, revisión en sesión principal | ver Resultado T-01 | `PASS` | Agente | — |
| 8 | 2026-12-28 | T-01 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 9 | 2026-12-28 | T-01 | `TASK_APPROVED` | Usuario: "apruebo T-01" | — | — | Usuario | — |
| 10 | 2026-12-28 | T-01 | `COMMIT` | feat: implementar desactivación de usuarios y validación de sesión con sello de seguridad | `git log` | — | Usuario | `1dbd869` |
| 11 | 2026-12-28 | T-02 | `TASK_AUTHORIZED` | Usuario: "inicia con T-02"; comprobaciones previas OK | — | — | Usuario | — |
| 12 | 2026-12-28 | T-02 | `IMPLEMENTATION` | Activar y desactivar usuarios | ver Resultado T-02 | — | Agente | — |
| 13 | 2026-12-28 | T-02 | `VERIFICATION` | build, format, test (200/200 + 24/24), prueba de API y MySQL, revisión en sesión principal | ver Resultado T-02 | `PASS` | Agente | — |
| 14 | 2026-12-28 | T-02 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 15 | 2026-12-28 | T-02 | `TASK_APPROVED` | Usuario: "apruebo T-02 vamos con T-03" | — | — | Usuario | — |
| 16 | 2026-12-28 | T-02 | `COMMIT` | feat: implementar activación y desactivación de usuarios con auditoría y pruebas | `git log` | — | Usuario | `829908b` |
| 17 | 2026-12-28 | T-03 | `TASK_AUTHORIZED` | Mismo mensaje; comprobaciones previas OK | — | — | Usuario | — |
| 18 | 2026-12-28 | T-03 | `IMPLEMENTATION` | Cambiar rol | ver Resultado T-03 | — | Agente | — |
| 19 | 2026-12-28 | T-03 | `VERIFICATION` | build, format, test (206/206 + 30/30), prueba de API y MySQL, revisión en sesión principal | ver Resultado T-03 | `PASS` | Agente | — |
| 20 | 2026-12-28 | T-03 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 21 | 2026-12-28 | T-03 | `TASK_APPROVED` | Usuario: "arpuebo T-03 y vamos con T-04" | — | — | Usuario | — |
| 22 | 2026-12-28 | T-03 | `COMMIT` | feat: implementar cambio de rol de usuario con auditoría y pruebas | `git log` | — | Usuario | `7575825` |
| 23 | 2026-12-28 | T-04 | `TASK_AUTHORIZED` | Mismo mensaje; comprobaciones previas OK | — | — | Usuario | — |
| 24 | 2026-12-28 | T-04 | `IMPLEMENTATION` | Cambiar clave | ver Resultado T-04 | — | Agente | — |
| 25 | 2026-12-28 | T-04 | `VERIFICATION` | build, format, test (210/210 + 34/34), prueba de API y MySQL, revisión en sesión principal | ver Resultado T-04 | `PASS` | Agente | — |
| 26 | 2026-12-28 | T-04 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 27 | 2026-12-28 | T-04 | `TASK_APPROVED` | Usuario: "apruebo T-04 y vamos con T-05" | — | — | Usuario | — |
| 28 | 2026-12-28 | T-04 | `COMMIT` | feat: implementar cambio de clave de usuario con auditoría y pruebas | `git log` | — | Usuario | `d7ed1e5` |
| 29 | 2026-12-28 | T-05 | `TASK_AUTHORIZED` | Mismo mensaje; comprobaciones previas OK | — | — | Usuario | — |
| 30 | 2026-12-28 | T-05 | `IMPLEMENTATION` | Lista de usuarios | ver Resultado T-05 | — | Agente | — |
| 31 | 2026-12-28 | T-05 | `SCOPE_CHANGE` | Menor: valor de `role` sin rol o con dos roles | — | — | Agente | — |
| 32 | 2026-12-28 | T-05 | `VERIFICATION` | build, format, test (210/210 + 35/35), prueba de API, revisión en sesión principal | ver Resultado T-05 | `PASS` | Agente | — |
| 33 | 2026-12-28 | T-05 | `READY_FOR_REVIEW` | Entregada al usuario | — | — | Agente | — |
| 34 | 2026-12-28 | T-05 | `TASK_APPROVED` | Usuario: "apruebo T-05 y cierra BE-03" | — | — | Usuario | — |
| 35 | 2026-12-28 | — | `CLOSURE` | Mismo mensaje; T-01 a T-05 aprobadas; commit de T-05 pendiente | `dotnet build Agora.slnx && dotnet test Agora.slnx` | `PASS` (0 errores; 210/210 + 35/35) | Usuario + Agente | — |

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
| `1dbd869` | T-01 |
| `829908b` | T-02 |
| `7575825` | T-03 |
| `d7ed1e5` | T-04 |
| pendiente | T-05 |

**Resumen:** el admin ya puede listar usuarios, activarlos o desactivarlos, cambiarles el rol y la clave; cada cambio queda en la bitácora y corta las sesiones del usuario afectado.
