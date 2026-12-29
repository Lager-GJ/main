# Lumbre — Los secretos de la casa

Juego de terror 2D hecho en Unity 6 (`6000.3.14f1`). Un niño explora la casa de su abuela de noche con una caja de fósforos limitada: cada fósforo da luz para explorar pero acerca a algo. Estudio: **LAGER**.

## Estado del proyecto

**"Los secretos de la casa"**: un menú de una sola casa con **4 cuartos** que se desbloquean en secuencia (terminar uno desbloquea el siguiente):

1. **La habitación prohibida** (`L1_CajaFosforos`) — desbloqueado por defecto. La mecánica original de fósforos/miedo.
2. **El altillo olvidado** (`L2_Cantuna`)
3. **El recibidor del velo** (`L3_DamaTapada`)
4. **El patio de la procesión** (`L4_PadreAlmeida`) — último, no desbloquea nada más.

Cada cuarto muestra uno de 3 estados en su tarjeta de menú: **bloqueada** (candado), **activa** ("ENFRÉNTALO"), o **completada** ("ESCAPASTE", rejugable).

## Repositorio

Este directorio (`final/Main1Escenario/`) es el repo real y activo. Todo el trabajo va a `Lager-GJ/main` (`origin`, remoto de trabajo). `seanlim-viejo` es un archivo histórico de solo lectura, no usar.

## Documentación

- **`PLAN_MAESTRO.md`** — fuente de verdad para alcance y prioridades del proyecto.
- **`../CLAUDE.md`** (en `final/`, fuera de este repo) — guía técnica para trabajar en el código: convenciones de escenas, gotchas conocidos.
- **`FLUJO_GIT.md`** — ramas, remotos y reglas de `main`.
- **`GUIA_CUARTO_2_PATIO.md`** — notas específicas del cuarto 2.
- **`PLAN_CUARTO1_PULIDO.md`** — plan por fases para terminar el cuarto 1.
- **`PLAN_3D.md`** — el camino elegido (21/12): cada pared en 3D con el dibujo del equipo proyectado, sombras reales del fósforo y Luis caminando en profundidad. Qué está hecho (pared 4, escena de prueba), cómo probarlo, el siguiente paso (paredes 1 a 3) y cómo pasar el juego después.
- **`PLAN_2_5D.md`** — propuesta para pasar a 2.5D (capas con parallax + luz 2D con normal maps): fases, arte que se necesita y riesgos. Versión para compartir: https://claude.ai/artifact/AVRo8oSqNmV8QDdH6p12NF
- **`GUIA_ARMARIO.md`** — el armario en primer plano: vista a pantalla completa, zonas clicables y la lata escondida en el cajón.

## Arquitectura (resumen)

```
Assets/
  Scenes/    Intro (menú), Historia → JUEGO (cuarto 1), Nivel, CreditosPan. `Patio` (cuarto 2) aún no existe: ver GUIA_CUARTO_2_PATIO.md
  Script/
    Core/        estado de juego (GameStateManager, GameEvents) y miedo (FearManager, FearBarUI)
    Fosforo/     PanelInspeccion, InteraccionVelador
    Player/      FosforoManager, ObjetoInteractivo, SecuenciaAperturaLata, NinoController
    Presencia/   la Presencia: audio, feedback visual, HUD
    Audio/       sonidos por objeto, ambiente, voces
    Shell/       menú de cuartos: catálogo, perfil, guardado (PlayerPrefs)
    UI/          armario (ControladorArmario, VistaArmario, HotspotArmario, TransicionPanel), pausa, tutorial
  Datos/     ScriptableObjects de los cuartos
  Recursos/  arte y audio
```

Los scripts se referencian en las escenas por **GUID**, no por nombre de clase: al verificar el cableado buscá el GUID del `.meta`, no el nombre.

## Plataforma

WebGL (itch.io). El guardado usa `PlayerPrefs` (no I/O de archivos) por el flush asíncrono de IndexedDB en WebGL.

## Comandos

No hay pipeline de build/test/lint por CLI. El proyecto se abre y prueba desde el Editor de Unity 6. La serialización de texto forzado está activada, así que los `.unity`/`.asset` son YAML diffable.
