# Plan: Lumbre en 2.5D (capas + luz)

> **Reemplazado el 2026-12-21 por `PLAN_3D.md`** (opción B: 3D con los dibujos del equipo). Se guarda como referencia.

> Creado 2026-11-29. Combina dos técnicas: **A) capas con parallax** y **B) luz 2D con normal maps**.
> **Versión para compartir con el equipo:** https://claude.ai/artifact/AVRo8oSqNmV8QDdH6p12NF (estado: propuesta, sin empezar).
> El juego sigue siendo 2D por dentro: no cambian los acertijos, los primeros planos ni la lógica de paredes.
> **Cuándo:** después de cerrar el cuarto 1 (o junto a la Fase 4 «el miedo» de `PLAN_CUARTO1_PULIDO.md`, porque ahí ya se toca la luz).

## Qué ganamos

- Al caminar, los muebles cercanos se mueven más rápido que la pared del fondo, y el cuarto gana profundidad.
- La llama del fósforo ilumina el **relieve** de los objetos (bordes, arrugas, madera) y no solo «aclara» la imagen.
- Las sombras se mueven con la llama. El Cuco puede ser una sombra que se estira cuando el fósforo se acaba.

## Lo que ya tenemos (no hay que instalar nada)

- URP 17.3 con **Renderer2D** (`Assets/Settings/Renderer2D.asset`).
- El fósforo ya es una `Light2D` (`FosforoManager.luzFosforo`), y ya existe `LuzPuerta` en la Pared1.
- La cámara es ortográfica (`CamaraController`). El parallax se hace por script, sin cambiar a perspectiva.

---

## Proceso por fases (una rama y un PR por fase, como siempre)

### Fase 0: prueba en una sola pared (rama `feat/2-5d-prueba`)
**Objetivo:** decidir si convence antes de pedirle trabajo al equipo.
1. Separar a mano la **Pared1** actual en 3 capas (fondo / muebles / primer plano). Basta con un recorte provisional.
2. Generar un normal map provisional para el velador y la pared (con una herramienta automática, ver abajo).
3. Configurar la luz: luz global casi negra, el fósforo como Point Light2D con sombras, la LuzPuerta con sombras suaves.
4. Medir en una **build WebGL** con Chrome y Safari. Meta: 60 fps en una laptop normal y 30 como mínimo.
5. Grabar un video de antes y después y decidir con el equipo.

**Sale de aquí:** sí o no, y cuántas capas y luces aguanta el navegador.

### Fase 1: sistema de parallax (código)
- Script nuevo `CapaParallax.cs`: cada capa se mueve `factor × desplazamiento de cámara` (por ejemplo fondo 0.3, muebles 0.6, Luis y objetos clicables 1.0, primer plano 1.2).
- **Regla:** los objetos **clicables** van en la capa 1.0, así no se rompen los clics ni los primeros planos.
- Los primeros planos (`AcercamientoObjeto`) **desactivan el parallax** mientras están abiertos.
- Revisar el fade y los saltos entre paredes de `ParedesCuarto`: al cambiar de pared, todas las capas se recolocan sin un tirón.
- Ordenar con Sorting Layers: `Fondo`, `Muebles`, `Interactivos`, `Personaje`, `PrimerPlano`, `UI`.

### Fase 2: iluminación
- **Luz global** de muy baja intensidad (casi negro, un azul muy oscuro), coordinada con el «modo oscuro en las 4 paredes» de la Fase 4.
- **Fósforo:** Point Light2D con `Shadows` activadas. La intensidad y el radio parpadean un poco (ruido) y bajan con la curva 70/20/10 que ya existe.
- Los **Shadow Caster 2D** van solo en los muebles grandes (cama, armario, velador, TV). Con pocos alcanza: cada uno cuesta rendimiento.
- Las **luces fijas** son pocas: LuzPuerta (pared 1) y el brillo de la TV (pared 3, se enlaza con `TeleEmbrujada`).
- **Presencia:** cada nivel puede bajar el radio del fósforo o teñir la luz, y el Cuco aparece como sprite de sombra que solo se ve a contraluz.
- Los materiales de los sprites pasan a `Sprite-Lit-Default`. La UI y los primeros planos siguen **Unlit** para que se lean siempre.

### Fase 3: arte final en capas (equipo)
- El equipo entrega las 4 paredes separadas en capas, con normal map en las piezas importantes.
- Reemplazo pieza por pieza, con pruebas en Play después de cada pared.

### Fase 4: pulido y WebGL
- Ajustar calidad: tamaño de textura (máximo 2048), compresión, cantidad de Shadow Casters.
- Una opción en `Opciones` → «Sombras: sí/no» para equipos lentos.
- Probar la partida completa del cuarto 1 en itch.io.

---

## Qué se necesita

### Del equipo de arte (Anavi, Diego y los de `arte/*`)
Por cada pared (4) se pide:

| Capa | Contenido | Formato |
|---|---|---|
| 1. Fondo | Pared, ventana, cosas lejanas | PNG con transparencia |
| 2. Muebles | Cama, armario, TV, mesa (lo que no se toca) | PNG con transparencia, cada mueble suelto si se puede |
| 3. Interactivos | Velador, foto, agenda, neceser, cajón… | PNG suelto por objeto (ya casi lo tenemos) |
| 4. Primer plano (opcional) | Un borde de cortina, una silla cercana, para dar profundidad | PNG con transparencia |

- **Dibujar con luz neutra y plana**, sin sombras fuertes pintadas, porque la luz la pone el motor. Esta es la regla más importante.
- **Normal maps** solo para fondo, muebles grandes e interactivos. Opciones, de más fácil a mejor:
  1. Generarlos automáticamente con Laigter (gratis) o SpriteIlluminator a partir del PNG.
  2. Pintar a mano un mapa de alturas en gris (claro = sobresale) y convertirlo.
- Mantener el **mismo tamaño y la misma posición** que el PNG de color, y entregar los dos con nombres pareados (`Velador.png` / `Velador_N.png`).
- Mandar los **archivos fuente** (.psd, .kra o .procreate) con las capas, no solo el PNG plano.

### De código (David + Claude)
- `CapaParallax.cs` y la integración con `CamaraController`, `ParedesCuarto` y `AcercamientoObjeto`.
- Ajustes en `FosforoManager` (parpadeo, sombras, radio por Presencia).
- Sorting Layers nuevas y materiales Lit/Unlit.
- La opción «Sombras» en Opciones.

### Herramientas
- Unity 6.3 + URP (ya instalado).
- Laigter (gratis) o SpriteIlluminator para los normal maps.
- Un build WebGL de prueba en itch.io (página privada o en borrador).

---

## Riesgos y cómo los cubrimos

| Riesgo | Mitigación |
|---|---|
| WebGL va lento con sombras | Fase 0 mide primero, pocos Shadow Casters y opción para apagar sombras |
| El parallax rompe los clics o los primeros planos | Los interactivos van en la capa 1.0, y el parallax se apaga en los primeros planos |
| El arte tiene sombras pintadas y choca con la luz | Pedir dibujo con luz plana desde el inicio |
| Se retrasa el cuarto 1 | Esto va después del cuarto 1 o dentro de la Fase 4, nunca antes de la Fase 2 |
| Se pierde legibilidad (todo muy oscuro) | La UI y los primeros planos son Unlit, y el brillo es ajustable en Opciones |

## Orden resumido
1. Terminar las fases 2 y 3 del cuarto 1.
2. **Fase 0** (prueba en Pared1) → decisión con video.
3. Si es sí: pedir arte en capas al equipo **en ese momento**, para que trabajen en paralelo.
4. Fases 1 y 2 de código, que se pueden hacer con arte provisional.
5. Fase 3: el arte final reemplaza al provisional.
6. Fase 4: pulido y prueba en itch.io.
