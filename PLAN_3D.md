# Plan: Lumbre en 3D con los dibujos del equipo (opción B)

> Creado 2026-12-21. Reemplaza la idea de `PLAN_2_5D.md` (capas + luz 2D): se eligió la **opción B, "3D con sus dibujos"**.
> **Estado:** la pared 4 está hecha en una escena de prueba aparte y a David le gusta. El juego (escena `JUEGO`) **sigue en 2D**.
> **PR:** #23 (borrador), rama `feat/3d-prueba-pared4`. No se mergea a `main` hasta decidir el paso 2.

## La idea en una frase

Cada pared es un escenario 3D simple (piso, pared, cajas para los muebles) con **el dibujo del equipo proyectado encima desde la misma cámara con que se dibujó**. Desde la cámara se ve igual al dibujo. Sin embargo, la luz del fósforo es 3D y proyecta sombras de verdad, y Luis camina hacia el fondo y hacia la cámara.

---

## Estado al 2026-12-22 (rama `feat/3d-paredes`)

- Una sola escena, `Assets/Scenes/Prueba3D_Cuarto.unity` (menú `Lumbre/Prueba 3D/Construir el cuarto`). Reemplaza a `Prueba3D_Pared4`.
- **Las 4 paredes** están hechas y el recorrido cierra en círculo (1 → 2 → 3 → 4 → 1). Se pasa de una a otra caminando contra el borde con las teclas (`CambioPared3D`).
- Cada pared tiene su archivo (`ConstruirPrueba3D.ParedN.cs`); lo común está en `ConstruirPrueba3D.cs`. Para sumar una pared: su archivo, y agregarla a la lista de `CambioDePared`.
- Pared 1: veladores y cama con cuerpo, objetos de encima como recortes. La pared tapada se rellena por código (decidido por David).
- El clic rodea los muebles por un pasillo delante.
- Pared 2: tocador y banquito como recortes (tienen patas); juguetes, cortina y adornos con su propia profundidad.
- Pared 3: máquina de coser y silla armadas con varios recortes (se ve a través); el mueble de la tele es una caja.
- Falta: jugarlo a mano en el editor, medir fps en WebGL y conectar la lógica del juego (nada está conectado todavía).

## Fase 2 del plan del cuarto 1 (2026-12-23)

- La escena trae de `JUEGO` los fósforos (4), la Presencia, el cuarzo, el inventario, la pausa, el tutorial, el sonido y la derrota (`ConstruirPrueba3D.Juego.cs`). **Cambiar eso en `JUEGO` y volver a construir.**
- `PartidaPrueba3D`: por ahora Luis empieza con la caja en la mano (el cajón del velador es de la fase 3).
- La escena está en Build Settings, para que «Intentar de nuevo» y «Reiniciar» funcionen.
- **F3** muestra los cuadros por segundo.
- Sin hacer: ganar (fase 3), collar y Cuco (fase 4); sin el collar el cuarzo se ve desde el principio.

## Cómo probar lo que hay

1. Abrir `Assets/Scenes/Prueba3D_Cuarto.unity` y dar **Play**. **Antes del Play la cámara se ve mal encuadrada**: la proyección especial se aplica solo en Play.
2. Controles:
   - **WASD** o flechas (mantener apretado), o **clic en el piso**: caminar.
   - **E** encender el fósforo, **Q** apagarlo.
   - **Mouse sobre un objeto cercano**: se marca con un marco amarillo y su nombre, como en el 2D. **Clic**: Luis camina hasta el objeto y lo revisa.
   - Armario: la cámara se acerca y se pueden abrir las puertas y los cajones.
   - **Esc** volver, **H** cambiar sombras (suaves, duras, ninguna).
3. **Versión web:** `~/proyectos/Games/prueba3d-web/abrir.command` (doble clic). No está en git.

Si en Unity "no se ven los cambios", casi siempre es uno de estos casos:
- Se está jugando la escena `JUEGO`, que es 2D.
- La rama local no tiene el último commit de `feat/3d-prueba-pared4`.
- No se dio Play.

---

## Qué hay hecho (pared 4)

### Archivos

| Archivo | Qué hace |
|---|---|
| `Assets/Editor/ConstruirPrueba3D.cs` | **Arma toda la escena** desde cero. Menú `Lumbre/Prueba 3D/Construir pared 4`. **La escena se regenera: no editarla a mano; cambiar el constructor.** |
| `Script/Prueba3D/CamaraPared3D.cs` | Cámara con proyección descentrada: reproduce la perspectiva del dibujo, sigue un poco a Luis y se acerca a un punto (`Enfocar`/`Soltar`). |
| `Script/Prueba3D/LuzFosforo3D.cs` | Luz puntual 3D en la punta del fósforo. Lee `FosforoManager` (misma curva, mismo rojo) y tiembla. |
| `Script/Prueba3D/LuisEnPlano3D.cs` | Luis sigue siendo el dibujo de Diego: un plano que se ve (sin luz, porque el dibujo trae su luz) y otro invisible que solo tira sombra. |
| `Script/Prueba3D/MovimientoLuis3D.cs` | Caminar en x y en profundidad (teclas y `IrA(punto, alLlegar)`). Choca con colliders y, si el clic cae detrás de un mueble, lo lleva delante. |
| `Script/Prueba3D/Interactuable3D.cs` | Objeto revisable: etiqueta, punto de llegada, distancia para marcarse, textos y evento `alRevisar`. |
| `Script/Prueba3D/RatonPrueba3D.cs` | Raycast del mouse: marca, dibuja el marco del 2D (`ResaltadorInteractuables.CrearSprite`) y manda a Luis. |
| `Script/Prueba3D/ArmarioPrueba3D.cs`, `PiezaQueAbre3D.cs` | Primer plano del armario y sus puertas y cajones que se abren. |
| `Script/Prueba3D/MedidorPrueba3D.cs` | FPS en pantalla, ayuda de teclas y la tecla H. |
| `Assets/Prueba3D/` | Materiales, mallas generadas y `Pared4_Limpia.png` (la pared detrás de los muebles, pintada por código). |

Cambios en código compartido:
- `NinoController.ControlExterno` e `IndicarMovimiento()`. Apagado por defecto: el 2D no cambia.
- `ResaltadorInteractuables.CrearSprite()` pasa a ser público.
- `UniversalRP.asset` suma `Renderer3D` como renderer 1. El 2D sigue siendo el predeterminado. También se activan las sombras de luces puntuales.

### La cámara del dibujo (sirve para las 4 paredes)

Constantes en `CamaraPared3D`. Se midieron sobre el dibujo de 1000×562,5 px:
- Punto de fuga (500, 44).
- Focal 1094 px.
- Altura del ojo 1,93 m.
- Pared del fondo a 6 m.
- El cuarto mide ±2,5 m a los lados.

`CamaraPared3D.Punto(px, py, z)` da el punto 3D que cae en el píxel (px, py) del dibujo a `z` metros. Con eso se ubica todo: se toma el borde de un mueble en el dibujo y se le da una profundidad.

**Las 4 paredes tienen el mismo horizonte y el mismo piso** (verificado el 21/12): estas constantes sirven para todas.

### Medido en WebGL (Chrome, Mac M5)

- 1080p y 1440p: 60 fps con sombras suaves.
- 4K: 31 fps con sombras suaves y 60 con sombras duras.
- **Falta medir en Safari y en una laptop común.** La meta es 60 fps, con 30 como mínimo.

### Decisiones de David (21/12)

- Caminar: con teclas y también con clic.
- Un objeto se marca solo si Luis está cerca, el fósforo encendido y el mouse encima. Con un clic, Luis camina y lo revisa.
- Sin arte nuevo: Luis camina siempre de perfil.
- El **acertijo de sombras** (las sombras de las repisas forman una pista vistas desde un punto exacto) queda **para después**.

### Lo provisional

- Los textos del espejo, el diploma y los frascos.
- La pared detrás del armario y las repisas está rellenada por código.
- El interior del armario es madera lisa.
- Los recortes de los objetos de las repisas son aproximados.
- La pared 4 tiene poco piso hacia el fondo: Luis avanza unos 1,5 m (z de 4,35 a 5,8).

---

## Paso 1 (siguiente): paredes 1, 2 y 3 en la escena de prueba

**Objetivo:** recorrer el cuarto entero en 3D y decidir si convence, **sin tocar `JUEGO` ni `main`**.

### Cómo se arma
- **Cada pared es su propio escenario.** Las 4 no caben en un cuarto 3D real, porque cada dibujo pone la cámara a 6 m de su pared. Se pasa de una a otra con el **fundido negro** que ya usa el juego, así que se ve igual que ahora.
- Conviene separar el constructor en una parte común (cuarto, cámara, luz, Luis, mouse) y una parte por pared (muebles, recortes, revisables, obstáculos).
- **Muebles con cuerpo** (cama, mesitas, mueble de la tele, armario) se hacen como **cajas** con el dibujo proyectado.
- **Muebles con patas o calados** (tocador, banquito, máquina de coser, silla, canasta, cortina) se hacen como **recortes planos del dibujo** parados a su profundidad. Usan alpha clip y tiran sombra con la forma exacta, patas incluidas. Una caja taparía el hueco entre las patas.
- Lo que cuelga de la pared (cuadros, cruz, calendario, plantas secas) queda pintado en la pared.

### Por pared (dibujos `Assets/Recursos/Paredes/LUMBRE_FONDO_0N.png`)
- **Pared 1** (puerta, interruptor, cuadros, calendario, lámpara, cama, dos mesitas, virgen): es la más cargada y donde empieza el juego. Recomendada para empezar: es la que más se luce con sombras.
  - Cajas: cama y mesitas.
  - Recortes: lámpara, virgen y floreros.
  - La puerta puede ser una pieza que se abre (`PiezaQueAbre3D`).
- **Pared 2** (ventana con juguetes, cortina, tocador con espejo, banquito, móvil de plantas): recortes para el tocador, el banquito y la cortina. Los juguetes de la ventana pueden ser recortes chicos, porque tiran lindas sombras.
- **Pared 3** (canasta, máquina de coser, silla, mueble con tele, VHS, planta): recortes para la máquina, la silla y la canasta. El mueble de la tele es una caja.

### Decisiones pendientes (preguntadas a David el 21/12, sin respuesta)
1. ¿Hacerlo en dos pasos (primero el cuarto en la escena de prueba y después el juego) o meterlo directo en `JUEGO`? **Recomendado: dos pasos.**
2. ¿Por qué pared empezar? **Recomendada: la pared 1.**
3. ¿Rellenar por código la pared detrás de los muebles, como en la pared 4, o pedirle al equipo las paredes sin muebles? Se puede arrancar con el relleno y reemplazarlo cuando llegue el arte.

---

## Paso 2 (después): pasar el juego al cuarto 3D

Es el trabajo grande y se planea aparte cuando el paso 1 convenza. En `JUEGO` todo está armado sobre objetos 2D (UI y sprites). Hay que reconectar:
- La **cadena del acertijo**: foto → marco → tocador → agenda → joyero (código 1987) → lata → armario → llave de la puerta. Cada objeto pasa a ser un `Interactuable3D` cuyo `alRevisar` abre el mismo primer plano de hoy.
- Los **primeros planos** (`PrimerPlano...`, `TarjetaLectura`, `CandadoNumerico`, `SecuenciaAperturaLata`) pueden quedar como UI 2D encima del 3D: es lo más barato.
- **`ParedesCuarto`** (cambio de pared), **`CamaraController`** (cámara 2D) y el **fósforo**, que hoy es una `Light2D`, en el 3D es `LuzFosforo3D`.
- **Presencia y cuarzo** (`PeligroCuarzo`), el **tutorial**, el **inventario** y el **objetivo fijo**: son UI y deberían andar sin cambios. Hay que probarlos.
- Hay que decidir si `JUEGO` usa el Renderer3D o si hay una escena nueva.

### Riesgos
- Rendimiento en Safari y en laptops comunes, todavía sin medir.
- El arte necesita paredes limpias y, si se quiere, dibujos de Luis de frente y de espaldas.
- El 2D quedaría sin mantenimiento mientras se migra: hay que decidir si se mantienen los dos.

---

## Notas para quien siga (gotchas)

- **El constructor sobrescribe la escena.** Después de correrlo hay que recargar la escena en Unity sin guardar antes.
- **No commitear lo que cambia una build WebGL**: `UniversalRP.asset` (prefiltrado de sombras), `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings.asset` (compresión, preloaded assets) y `Assets/Resources/PerformanceTestRun*.json`.
- **Pruebas automáticas en batch:** se usó una carpeta sin commitear `Assets/_Prueba/` con:
  - `Conductor.cs`: corre en Play, mueve a Luis, saca fotos con la cámara y escribe `[PRUEBA] ...` en el log.
  - `Editor/Lanzar.cs`: `Todo` construye la escena y entra en Play; `Web` arma la build WebGL usando la variable de entorno `SALIDA`.
  - `Editor/Vigia.cs`: mantiene vivo el Play en batch y corta a los 75 s.

  Para correrlas con Unity cerrado en un clon aparte, se copia `Library` del repo real con `cp -cR` y **se borra `Library/ilpp.pid` en la copia**. Si no, el Unity en batch mata el proceso de compilación del Unity abierto de David.
- La build WebGL tarda unos 4 minutos y pesa 72 MB sin comprimir.
- Para la UI encima del 3D, las fotos en batch salen sin los canvas en Overlay. Para verlos hay que probar en la web o en el Editor.

## Fase 3 — la cadena del acertijo (2026-12-23)

Se puede ganar en `Prueba3D_Cuarto`:

1. Pared 1: cajón del velador abierto y luz de la puerta; al revisarlo Luis toma la caja, portazo.
   Volver a revisarlo lee la nota de la abuelita.
2. Pared 3: foto del campo en el piso y agenda sobre la mesa de coser.
3. Pared 2: neceser (cuadros del frente del tocador). Sin las dos pistas, "No sé la clave…"; con
   ellas, candado 1987 y sale la llave del armario.
4. Pared 4: el cajón de arriba del armario tiene la cerradura; adentro, la lata. Ganar.

Reutiliza `CandadoNumerico`, `Cerradura`, `SecuenciaAperturaLata` y `PantallaFinNivel` del 2D
(`ConstruirPrueba3D.Acertijo.cs`). Nuevo en `Script/Prueba3D`: `VeladorPrueba3D`, `TomarPrueba3D`,
`LataPrueba3D`. "Intentar de nuevo" empieza con la caja en la mano.

Falta: el collar (fase 4), la tarjeta de la nota con su dibujo (hoy es texto), mirar la foto y la
agenda de cerca al levantarlas (se ven desde la bolsa), jugarlo con ratón y teclado y con sonido.

## Fase 4 — collar, cuarzo y Cuco (2026-12-23)

- **Collar:** está en el cajón del velador, junto a la caja; se puede pasar por alto (al volver a
  revisar el velador el cajón se abre otra vez). Sin él no se ve el cuarzo, pero el peligro corre.
- **Cuco:** `AparicionesCuco` (cuándo) es la misma del 2D; `VistaCuco3D` (cómo) es la vista 3D.
  Fósforo 1: ojos y puerta del armario entornada. 2: sombra en la cortina, tele con estática, foto
  dada vuelta. 3: susto de la tele y «TE VEO» en el espejo. Último: entero detrás de Luis.

Falta: oír los sonidos, jugarlo a mano, y el arte definitivo (la puerta y la foto siguen siendo
provisionales). El collar que se quiebra y salva a Luis una vez sigue sin programar.

## Fase 5 — el 3D es el juego del menú (2026-12-23)

- Historia, «Omitir» y la cinemática de la puerta llevan a `Prueba3D_Cuarto`; la música del menú se
  corta ahí. `JUEGO` queda fuera de la compilación: sigue en disco porque el constructor copia de ella.
- Ganar guarda (cuarto 1 completado, cuarto 2 desbloqueado). «Volver» de la derrota regresa al menú
  (apuntaba a un objeto del 2D que no viajaba). Reintentar y la pausa, sin cambios.

## Arreglos de la primera prueba con alguien nuevo (video del 24/12)

Ganó en ~4:20, pero con unas 5 ayudas de quien estaba al lado. Lo que se corrigió:

- **Lata:** con el cajón cerrado queda agachada adentro y no se toca (se podía ganar sin la llave).
  Al abrirla, el cuarto se oscurece detrás y desaparece antes de «¡Nivel completado!».
- **Collar:** cada dibujo del Cuco usa su propio material; el collar de Luis salía como otro par de ojos.
- **Tele con estática:** al mirarla dice «Nadie la prendió…», no «Está apagada».
- **Sombra de la cortina:** el borde de abajo se difumina.
- **Inicio:** Luis revisa el velador desde el lado y no tapa la caja; la etiqueta dice «Tomar los fósforos».
  El aviso de caminar es una línea abajo, menciona el clic y no gasta fósforo.
- **Pistas:** la agenda ya no muestra «19..» a medias (se leía 1969); la foto avisa que tiene algo atrás
  y «Voltear» lo lee; la llave explica dónde va, y el tocador avisa que no es ahí.
- **Textos:** los avisos esperan a que Luis termine de hablar; la frase se corta al cambiar de pared;
  los títulos no pisan el borde; la bolsa se esconde detrás del objeto que se mira.

Comprobado con una partida automática hasta la victoria y capturas. Falta jugarlo a mano, con sonido, y
otra prueba con alguien nuevo **sin ayudarle**.

## La llave cae al piso (25/12, pedido de David)

Al acertar la clave del neceser la llave ya no se guarda sola: cae del tocador, rebota y queda en el
piso hasta que se recoge con un clic (`LlaveQueCae` + `TomarPrueba3D`). El candado la suelta por
`alSoltarLlave`; sin nada conectado hace lo de antes. Luis abre el neceser desde el lado y ya no lo
tapa. El objetivo dice «recoge la llave» mientras tanto. Falta el sonido de la caída.

## Arreglos del Cuco (video del 25/12)

- **Derrota:** el Cuco sale entero y grande, corrido hacia el centro (Luis le tapaba la cara), con los
  cuernos fuera de la pantalla; los fósforos, la bolsa y el objetivo se esconden mientras aparece.
- **Sombra de los cuernos:** sale en la pared donde esté Luis ~1 s después del segundo fósforo, no solo
  en la cortina. En la pared 1 no se distingue de lo oscura que es: espera a que cambie de pared.
- **Espejo:** con «TE VEO» escrito, Luis lo lee.
- **«FREGASTE»:** «Intentar de nuevo» y «Menú principal» a los lados, con la letra del juego; ya no
  tapan los colmillos y la flecha sin texto desapareció.

## Menús nuevos (26/12)

- **Inicio (`Intro.unity`):** de fondo, una copia de la pared 1 en 3D con Luis y su fósforo; la cámara
  se mueve apenas con el mouse. Cada 7 a 13 segundos la llama casi se apaga y se ven los ojos del Cuco.
  Botones en columna: Jugar, Cuartos, Opciones, Créditos y Salir (este no sale en la web).
  La escena la arma el mismo constructor del cuarto (`ConstruirPrueba3D.Menu.cs`), que **borra lo que
  haya en ella** salvo `Audio` y `EventSystem`. Los botones están en `MenuInicio.cs`.
- **Pausa (`HojaPausa.cs`):** una hoja de papel con el objetivo actual y Continuar, Opciones, Empezar de
  nuevo y Menú principal. Los dos últimos preguntan antes, porque se pierde lo hecho en el cuarto.
  «Empezar de nuevo» ya no repite el tutorial si Luis tenía los fósforos.
- **Opciones:** las mismas de siempre, ahora sobre papel y con la pestaña elegida subrayada.
- Los ojos del Cuco en la pared 4 se corrieron: con Luis a la izquierda, uno quedaba cortado.

## Arreglos del video del 26/12

- **Cuartos:** ya no es la escena `Nivel` sino una hoja de papel sobre el menú (`HojaCuartos.cs`). Un cuarto
  sin `nombreEscena` dice «Próximamente»: por eso se vació el de El patio de la procesión, que llevaba al
  provisional. Cuando el cuarto 2 esté hecho, se escribe su escena en `Leyenda_L4_PatioDeLaProcesion`.
  `Nivel.unity` y `Cuarto2.unity` siguen en el proyecto, pero desde el menú no se llega a ellas.
- **Sombra de los cuernos:** una luz fría aclara la pared mientras está, dura un segundo más y «Algo camina
  en el cuarto...» sale a la vez.
- **Textos:** se callan al abrir la bolsa o el neceser, y esperan a que se cierre la hoja del neceser.
- **Luis** toma el color de la llama también cuando se pone roja.
- **Luz de fábrica:** ambiente al doble y llama de 9 a 11, para jugar con el brillo en 0. Lo marcado con el
  mouse brilla menos: con el brillo alto se quemaba en amarillo.

## Flecha de salida y precarga (29/12)

- **Flecha (`FlechaDeSalida3D`, pedido de David):** si Luis camina de lado y un mueble no lo deja avanzar, a
  los 0,35 s sale sobre su cabeza una flecha con la tecla para rodearlo. Apunta a la salida más corta (`MovimientoLuis3D.BuscarSalida`) y se va cuando el paso queda libre. No sale en los bordes del
  cuarto ni donde no hay paso cerca. Se agrega sola en Play: no está en la escena ni en el constructor.
- **Tirones:** la primera entrada a cada pared frenaba el juego 100 a 320 ms en la web. `CambioPared3D`
  dibuja las cuatro una vez detrás del negro al empezar; ahora el peor cuadro es de unos 30 ms.
- Versión web completa: `~/proyectos/Games/lumbre-web/abrir.command` (no está en git). Chrome, 1080p: 60 fps.

## Correcciones del video del 29/12

- Menú: «Cuartos» ahora dice «Niveles». El objetivo dice siempre «lata» y «busca la llave del armario».
- **Nombres de los objetos:** si Luis está en el lugar del nombre, va arriba del objeto o al costado de Luis.
- **Frases:** bajaron de 829 a 940 px (`CartelNarrativa.DesdeArriba`), debajo de los pies de Luis. La hoja de
  diseño del equipo decía 829: avisarles.
- **Llave del neceser:** de 60 a 34 cm, menos brillante y más cerca del tocador. Al recogerla se corta la
  frase anterior.
- **Susto de la tele:** la bolsa, los fósforos y el objetivo se esconden mientras dura.
- **Foto volteada:** en gris, provisoria hasta que llegue el dibujo.
- **Letra:** al tomar un objeto como primera frase de la partida (sin tutorial) el texto salía rojo y en otra letra.
- **Costado de la cama:** se abre hacia la cámara y Luis quedaba encerrado a la derecha con A y con S. Ahora
  se desliza por los costados inclinados (`MovimientoLuis3D.Mover`), no contra los bordes del cuarto.

## Más terror (30/12, rama `feat/terror`)

El cuarto se veía acogedor. Pedido de David: que se sienta de terror. Nada de esto cambia las reglas
para perder: la Presencia, el cuarzo y los 4 fósforos siguen igual.

- **Luz más chica:** el fósforo alcanza 2,8 m (antes 7) y, con él encendido, el resto del cuarto queda
  casi negro. Al apagarse, la vista tarda 5 s en acostumbrarse (`LuzFosforo3D`).
- **Sombras que se vuelven caras** (`SombraConCara3D`): a oscuras, la sombra de unas hierbas, un florero o
  una prenda se deforma en una cara. Con luz cerca vuelve a su forma y se deshace. Hay una por pared
  desde el principio, dos desde el primer fósforo gastado y tres desde el tercero.
  Lugares y tiempos: la tabla `CarasEnLaPared` de `ConstruirPrueba3D.Sombras.cs`.
- **La sombra de Luis** (`SombraDeLuis3D`): con el fósforo encendido a veces le crecen cuernos; desde el
  segundo fósforo gastado, aparece al lado la sombra del Cuco. Son figuras invisibles que tapan la luz.
- **Ojos a oscuras** (`OjosAOscuras3D`): desde el primer fósforo gastado, cada vez más cerca. Encender los borra.
- **Menos palabras:** se quitaron «Algo camina en el cuarto...», «Está aquí. Me está mirando.» y
  «...¿Quién está ahí?». Queda «¿Abuelita...? ¿Eres tú?». «FREGASTE» no se toca (David).
- **Silencio antes del susto:** `AudioManager.Callar(segundos)` calla la música y el ambiente. La
  respiración y las voces del fósforo pasaron al canal de música y ambiente de Opciones.

**Arte provisional**, hecho por código, en `Assets/Recursos/Sombras`. Cada textura guarda dos siluetas como
distancia al borde (rojo = la sombra normal, verde = la cara), por eso una se deforma en la otra. Para
reemplazarlas alcanza con que arte mande cada par en dos dibujos negros sobre blanco, del mismo tamaño.

**Falta:** la respiración real y el sonido de encender el fósforo en el cuarto 3D, y probarlo con alguien nuevo.
