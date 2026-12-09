# USR-002 — Context: `GET /api/auth/me` devuelve los roles del usuario

## 1. Estado general

- **ID:** USR-002
- **Modo:** normal (autenticación: `src/**/Auth/**` y `AuthController` son área siempre en modo normal; además cambia un contrato público)
- **Estado del contexto:** `COMPLETED` (2026-12-09, bitácora fila 13)
- **Spec / brief:** sin spec — descripción del usuario (2026-12-09): "necesito que GET /api/auth/me devuelva los roles. Hoy ese dato solo viaja dentro del JWT, y el front no debería depender de leerlo ahí."
- **Área:** `src/api` (`Controllers/AuthController.cs`, `Contracts/Auth/CurrentUserResponse.cs`, `api.http`); según D-01, también `src/application`
- **Rama de trabajo:** `development`
- **Creado:** 2026-12-09
- **Última actualización:** 2026-12-09
- **Plan aprobado por el usuario:** sí (2026-12-09, bitácora fila 3)
- **Tarea activa:** ninguna
- **Autorización de ejecución vigente:** ninguna
- **Método de trabajo:** una tarea a la vez. Al terminar cada tarea se actualiza este contexto, se presenta el resultado y se detiene el trabajo. Aprobar una tarea no autoriza la siguiente. Los commits los hace el usuario.

Estados de contexto, tarea y decisión: los de `.claude/skills/sdd-planificacion/templates/context-template.md`.

## 2. Objetivo y alcance

### Objetivo
Que la respuesta de `GET /api/auth/me` incluya los roles del usuario autenticado, para que el front los lea de la API y no del JWT.

### Incluye
- Campo de roles en `CurrentUserResponse` y su llenado en `AuthController.Me`.
- Petición de ejemplo en `api.http` si hace falta mostrar el campo nuevo.

### No incluye
- Cambios en el JWT (sigue llevando los claims `role`), en `login` o en `register`.
- Nuevos roles, políticas o permisos; cambios en `[Authorize(Roles = ...)]` de otros controllers.
- Migraciones o cambios en `AgoraDbContext`.

### Restricciones
- Cambio aditivo: `id` y `email` no cambian de nombre ni de forma.
- Solución mínima (sin abstracciones no pedidas).

## 3. Fuentes consultadas

- **Brief:** descripción del usuario (arriba).
- **Documentos indicados con @:** ninguno.
- **Archivos del proyecto leídos:** `CLAUDE.md`, `docs/contexts/_config.md`, `docs/contexts/USR-001-context.md` (D-02, D-05), `src/api/Controllers/AuthController.cs`, `src/api/Contracts/Auth/CurrentUserResponse.cs`, `src/infrastructure/Identity/JwtTokenGenerator.cs`, `src/api/Program.cs` (comentario sobre `RoleClaimType`), `src/application/Users/IUserAccounts.cs`, `src/application/Users/UseCases/LoginUseCase.cs`, `tests/UnitTests/UnitTests.csproj`, `tests/IntegrationTests/`.
- **Contratos e interfaces:** `GET /api/auth/me` → forma actual leída del código; el nombre y forma del campo nuevo (`roles`, arreglo de strings) lo propone este plan a partir del pedido del usuario: **no verificado** con el front hasta que el usuario lo confirme (D-02). No hay spec ni OpenAPI consultado en ejecución.
- **Material de referencia:** no aplica.

## 4. Estado actual verificado

> Fuente: lectura de código. Nada se reprodujo en ejecución.

- `Me()` lee `sub` y `email` de `User` y devuelve `CurrentUserResponse(id, email)`; si falta alguno, 401 (`src/api/Controllers/AuthController.cs:55-66`).
- `CurrentUserResponse` es `record(Guid Id, string Email)` (`src/api/Contracts/Auth/CurrentUserResponse.cs:4`).
- Los roles viajan en el JWT como un claim `role` por rol (`src/infrastructure/Identity/JwtTokenGenerator.cs:17,38`).
- `Program.cs` usa `JwtTokenGenerator.RoleClaim` como `RoleClaimType` (`src/api/Program.cs:53`), así que `User.FindAll("role")` / `User.IsInRole(...)` ya ven esos roles dentro de la API.
- Existe `IUserAccounts.GetRolesAsync(userId)` que lee los roles de la base (`src/application/Users/IUserAccounts.cs:29`); hoy solo lo usa `LoginUseCase` (`LoginUseCase.cs:30`).
- Los endpoints de categorías y productos exigen `AppRoles.Admin` con `[Authorize(Roles = ...)]`, que evalúa los roles **del token**.
- `UnitTests` solo referencia `application` y `domain`; `IntegrationTests` no referencia ningún proyecto y solo tiene un test vacío (`tests/*/…csproj`, `UnitTest1.cs`). No hay hoy forma de probar `AuthController` sin agregar referencias de proyecto.

## 5. Decisiones

| ID | Decisión | Opciones | Recomendación | Decisión final | Bloquea | Estado | Fecha | Quién |
|---|---|---|---|---|---|---|---|---|
| D-01 | De dónde salen los roles que devuelve `/me` | a) de los claims del token (`User.FindAll("role")`) · b) de la base, con `IUserAccounts.GetRolesAsync` (nuevo caso de uso + `Me` async) | a) una línea; coincide con lo que `[Authorize(Roles)]` aplica de verdad y con D-05 de USR-001 ("leídos del token") | a) de los claims del token (`User.FindAll("role")`) | T-01 | `APPROVED` | 2026-12-09 | Usuario |
| D-02 | Nombre y forma del campo | a) `roles`: arreglo de strings (`["Admin"]`), vacío si no tiene · b) otro nombre o forma que el front ya espere | a) nombre natural en inglés y `camelCase` como el resto (`id`, `email`) | a) `roles`: arreglo de strings, vacío si no tiene | T-01 | `APPROVED` | 2026-12-09 | Usuario |

## 6. Plan de tareas

### T-01 — `/api/auth/me` incluye `roles`
- **Estado:** `APPROVED` (2026-12-09, bitácora fila 10)
- **Objetivo:** que el front obtenga los roles desde `GET /api/auth/me`.
- **Alcance:** añadir `Roles` a `CurrentUserResponse`; llenarlo en `AuthController.Me` según D-01; actualizar la petición de ejemplo en `api.http` si corresponde. Con D-01 b) se suma un caso de uso en `src/application/Users/UseCases/` (una clase, un `ExecuteAsync`, según `_config.md`) y su test unitario con `FakeUserAccounts`.
- **Archivos previstos:** `src/api/Contracts/Auth/CurrentUserResponse.cs`, `src/api/Controllers/AuthController.cs`, `src/api/api.http`; solo con D-01 b): `src/application/Users/UseCases/<nuevo>.cs`, `src/api/Program.cs` o `DependencyInjection.cs` (registro), `tests/UnitTests/Application/<nuevo>Tests.cs`.
- **Dependencias:** ninguna
- **Decisiones requeridas:** D-01, D-02
- **Criterios de aceptación:**
  - [x] `GET /api/auth/me` con token de Admin responde 200 con `{ id, email, roles: ["Admin"] }`. (fila 8: llamada real)
  - [ ] Con token de un usuario sin roles responde 200 con `roles: []` (no `null`, no se omite). (`NOT_RUN`: excepción aceptada, fila 9)
  - [ ] Sin token o con token sin `sub`/`email` sigue respondiendo 401 como hoy. (fila 8: sin token y con token inválido → 401; el caso de token firmado sin `sub`/`email` no se probó, solo por lectura del guard sin cambios)
  - [x] `id` y `email` no cambian. (respaldado por `git diff` y compilación; los valores salen de los mismos claims)
  - [x] El JWT que emite `login` no cambia. (respaldado por `git status`: `JwtTokenGenerator.cs` y `LoginUseCase.cs` sin modificar)
- **Verificaciones requeridas:**
  - [x] `dotnet build Agora.slnx` (0 errores, 0 advertencias)
  - [x] `dotnet format Agora.slnx --verify-no-changes` (preexistente conocido en `Program.cs:39,42`; no atribuible a esta tarea)
  - [x] `dotnet test Agora.slnx` (regresión; con D-01 b) también el test nuevo)
  - [ ] Prueba manual (del usuario o con su visto bueno): `docker compose up -d`, `dotnet run --project src/api`, login con admin y `GET /api/auth/me`; y con un usuario registrado vía `/register` (sin roles). Con D-01 a) esta es la única verificación del comportamiento del endpoint: no hay forma de probar el controller sin agregar referencias de proyecto a los tests, lo que queda fuera de alcance.
  - [x] Revisor genérico de `sdd-verificacion` (zona de autenticación).
- **Nota (fila 2):** con D-01 a) rige solo la rama a): archivos `CurrentUserResponse.cs`, `AuthController.cs` y `api.http`; sin caso de uso, registro de DI ni test unitario nuevo. La verificación del endpoint es la prueba manual.
- **Resultado:**
  - **Hecho:** `CurrentUserResponse` suma `Roles` (`IReadOnlyList<string>`). `AuthController.Me` lo llena con los claims `role` del token (`User.FindAll(JwtTokenGenerator.RoleClaim)`), una entrada por rol; usuario sin roles → lista vacía. Se actualizó el resumen XML de `Me` (ya no dice "sirve para probar el token") y el título de la petición en `api.http`. Sin cambios en el JWT, `login`, `register`, base ni otros controllers.
  - **Archivos:** creados ninguno · modificados `src/api/Contracts/Auth/CurrentUserResponse.cs`, `src/api/Controllers/AuthController.cs`, `src/api/api.http` · eliminados ninguno.
  - **Verificaciones:**
    - `dotnet build Agora.slnx` → `PASS` (0 errores, 0 advertencias)
    - `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0; la falla preexistente de `Program.cs` listada en `_config.md` ya no se reproduce)
    - `dotnet test Agora.slnx` → `PASS` (UnitTests 182/182, IntegrationTests 1/1)
    - Revisión genérica (en la sesión principal, solo lectura, sin subagente) → `PASS`: sin hallazgos introducidos ni preexistentes en las líneas tocadas
    - Prueba manual del endpoint: admin → `["Admin"]` y sin token → 401 → `PASS` (fila 8, a pedido del usuario); usuario sin roles → `[]` → `NOT_RUN` (no hay un usuario sin roles de credenciales conocidas)
  - **Limitaciones / desvíos:** el comportamiento del endpoint no está cubierto por tests automáticos (previsto en el plan: no hay referencias de proyecto a `api` en los tests). Ajuste menor en `api.http` (solo el texto del comentario).
  - **Commit:** `ce958eb` (informado por el usuario, fila 11)

## 7. Impacto y riesgos

- **Tipo de cambio:** aditivo (campo nuevo en una respuesta).
- **Archivos que NO cambian:** `JwtTokenGenerator.cs`, `LoginUseCase.cs`, `Program.cs` (salvo registro de DI con D-01 b), migraciones, `AgoraDbContext.cs`, controllers de categorías y productos.
- **Tests que pueden fallar:** ninguno previsto; no hay tests de `AuthController`.
- **Dependencias externas afectadas:** el front, que podrá leer `roles` (cliente existente que ignore campos desconocidos no se rompe; no verificado).
- **Riesgos:**
  - Con D-01 a), si a un usuario se le cambian los roles en la base, `/me` muestra los del token hasta que expire y vuelva a hacer login. Es el mismo desfase que ya sufre `[Authorize(Roles)]`, así que el front ve lo que la API hará cumplir.
  - Con D-01 b), `/me` podría mostrar un rol que el token aún no tiene (la UI lo habilita y la API responde 403) o al revés, y se suma una consulta a la base por llamada.
- **Observaciones fuera de alcance (no tocar sin pedirlo):**
  - El resumen de `Me` dice "Sirve para probar el token (D-05)"; tras este cambio queda desactualizado y se ajusta dentro de T-01 (comentario, sin cambio de lógica).

## 8. Bitácora

| # | Fecha | Tarea | Evento | Detalle | Archivos / comandos | Verificación | Quién | Commit |
|---|---|---|---|---|---|---|---|---|
| 1 | 2026-12-09 | — | `PLANNING` | Contexto creado a partir de la descripción del usuario; ID `USR-002` propuesto por el agente | `docs/contexts/USR-002-context.md` | Leídos los archivos de §3; sin ejecución | Agente | — |
| 2 | 2026-12-09 | — | `DECISION` | Usuario: "D-01 a) y D-02 a)". D-01 → roles de los claims del token; D-02 → campo `roles`, arreglo de strings, `[]` si no tiene. Con D-01 a) no se crea caso de uso ni test unitario: los archivos de la rama b) de T-01 quedan fuera | `docs/contexts/USR-002-context.md` | — | Usuario | — |
| 3 | 2026-12-09 | — | `PLAN_APPROVED` | Usuario: "Apruebo el plan". Contexto → `PLAN_APPROVED`; ninguna tarea autorizada ni activa; T-01 sigue `PENDING` hasta una orden explícita | `docs/contexts/USR-002-context.md` | — | Usuario | — |
| 4 | 2026-12-09 | T-01 | `TASK_AUTHORIZED` | Usuario: "autorizo T-01". Comprobaciones previas OK; T-01 → `IN_PROGRESS` | `docs/contexts/USR-002-context.md` | — | Usuario | — |
| 5 | 2026-12-09 | T-01 | `IMPLEMENTATION` | `Roles` en `CurrentUserResponse`; `Me` lo llena con los claims `role` (D-01 a, D-02 a); comentario de `Me` y título en `api.http` | `src/api/Contracts/Auth/CurrentUserResponse.cs`, `src/api/Controllers/AuthController.cs`, `src/api/api.http` | — | Agente | — |
| 6 | 2026-12-09 | T-01 | `VERIFICATION` | `dotnet build Agora.slnx` → `PASS` (0 errores, 0 advertencias) · `dotnet format Agora.slnx --verify-no-changes` → `PASS` (exit 0) · `dotnet test Agora.slnx` → `PASS` (182/182 + 1/1) · revisión genérica en sesión principal → `PASS`, sin hallazgos · prueba manual → `NOT_RUN` (la hace el usuario) | comandos indicados | ver detalle | Agente | — |
| 7 | 2026-12-09 | T-01 | `READY_FOR_REVIEW` | T-01 presentada al usuario; pendiente su prueba manual y su aprobación | `docs/contexts/USR-002-context.md` | — | Agente | — |
| 8 | 2026-12-09 | T-01 | `VERIFICATION` | A pedido del usuario ("prueba el endpoint con el usuario de prueba que había creado"): API levantada en local (`dotnet run --no-build`, MySQL en podman, puerto 5050) y detenida al terminar. `POST /api/auth/login` con el admin del `.env` → 200; `GET /api/auth/me` con ese token → 200 `{"id":"08df4feb-…","email":"<admin>","roles":["Admin"]}` → `PASS`; sin token → 401 → `PASS`; token inválido → 401 → `PASS`. Caso `roles: []` → `NOT_RUN` | llamadas HTTP locales | `PASS` parcial | Agente | — |
| 9 | 2026-12-09 | T-01 | `EXCEPTION_ACCEPTED` | Se acepta cerrar T-01 sin probar en ejecución el caso `roles: []` (usuario sin roles). El agente preguntó "¿Apruebas T-01 así, con `roles: []` sin probar…?" y el usuario respondió "apruebo T-01". El resultado real sigue siendo `NOT_RUN` | — | `NOT_RUN` (sin cambio) | Usuario | — |
| 10 | 2026-12-09 | T-01 | `TASK_APPROVED` | Usuario: "apruebo T-01". T-01 → `APPROVED`; contexto → `PLAN_APPROVED`; tarea activa y autorización vigente: ninguna. Commit pendiente | `docs/contexts/USR-002-context.md` | — | Usuario | — |
| 11 | 2026-12-09 | T-01 | `COMMIT` | Usuario: "ce958eb es el commit de T-01". `ce958eb` "feat: incluye roles en respuesta de GET /api/auth/me y actualiza documentación": `CurrentUserResponse.cs`, `AuthController.cs`, `api.http` y `USR-002-context.md` (este último en su estado previo a las filas 8-10) | `git log`, `git show --stat ce958eb` | — | Usuario | `ce958eb` |
| 12 | 2026-12-09 | — | `VERIFICATION` | Verificación global: `dotnet build Agora.slnx` → `PASS` (0 errores, 0 advertencias); `dotnet test Agora.slnx` → `PASS` (UnitTests 182/182, IntegrationTests 1/1) | comandos indicados | `PASS` | Agente | — |
| 13 | 2026-12-09 | — | `CLOSURE` | Usuario: "ciérralo". Condiciones de cierre cumplidas. Resumen: `GET /api/auth/me` devuelve `{ id, email, roles }` con los roles del token (D-01 a, D-02 a); verificado en ejecución con el admin (200 con `["Admin"]`, 401 sin token o con token inválido); `roles: []` aceptado sin probar (fila 9). Contexto → `COMPLETED` | `docs/contexts/USR-002-context.md` | — | Usuario | — |

## 9. Cierre

- [x] Todas las tareas están `APPROVED` o `DESCOPED` por decisión del usuario.
- [x] No hay `CHANGES_REQUESTED` ni decisiones `PENDING`.
- [x] Verificación global ejecutada: `dotnet build Agora.slnx && dotnet test Agora.slnx` (fila 12: `PASS`)
- [x] Las excepciones aceptadas están registradas como `EXCEPTION_ACCEPTED` en la bitácora.
- [x] La bitácora está al día.

**Excepciones aceptadas:** caso `roles: []` de T-01 sin probar en ejecución (fila 9).

**Commits:**

| Commit | Tareas |
|---|---|
| `ce958eb` | T-01 (incluye este contexto en un estado anterior al cierre; los cambios posteriores del contexto quedan sin commitear) |
