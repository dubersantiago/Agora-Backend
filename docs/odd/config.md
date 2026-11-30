# ODD — Agora-Backend

## Pruebas
- **TDD:** preguntar una vez al primer cambio de comportamiento con test ejecutable (valor por defecto).
- **Runner enfocado:** `dotnet test tests/<Proyecto>/<Proyecto>.csproj --filter "FullyQualifiedName~<Clase>"`
- **Suite completa:** `dotnet test Agora.slnx`
- **Otros checks:** build: `dotnet build Agora.slnx` (debe quedar con 0 advertencias) · formato: `dotnet format Agora.slnx --verify-no-changes`
- **Fallas preexistentes conocidas** (build y tests en verde al 2026-11-30):
  - `dotnet format Agora.slnx --verify-no-changes` → `src/api/Program.cs(39,28)` y `(42,11)`: `error WHITESPACE` (espacios en `MapGet("/health", ...)` y en `app.Run();`). Se corrige con `dotnet format Agora.slnx`.

## Commits y entrega
- **Commits:** usuario
- **Rama por defecto:** development
- **Estrategia de entrega por defecto:** ask-on-risk
- **Presupuesto por porción:** 400 líneas de autoría cambiadas (heurística).
- **Política de contribución del repo:** ninguna

## Riesgo
- **Áreas de alto riesgo propias del proyecto:** migraciones EF Core en `src/infrastructure/Persistence/Migrations/**` y cambios de modelo en `AgoraDbContext`; autenticación/autorización (`src/**/Auth/**`, JWT/Identity, políticas). Según `CLAUDE.md`, estas zonas van por `sdd`.

## Referencias
- **Instrucciones del proyecto:** `CLAUDE.md`
- **Skills técnicas a cargar al implementar:** ninguna
- **Memoria persistente:** ninguna
