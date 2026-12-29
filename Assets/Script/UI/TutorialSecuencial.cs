using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Terror.UI
{
    /// <summary>
    /// Tutorial del cuarto 1 como una lista de pasos en orden. Cada paso espera su
    /// "disparador" (llegar a un marcador, recoger un objeto, encender el fósforo...),
    /// muestra su panel de mensaje y lo oculta solo. Reemplaza a ManagerTutorial y
    /// TutorialManager, que se desactivan en la escena (sin borrar sus scripts).
    /// Los textos viven en los paneles de UI, no aquí: se editan en el Editor.
    /// Es parecido a un array de "pasos" en JS que se va recorriendo con un índice.
    /// </summary>
    public class TutorialSecuencial : MonoBehaviour
    {
        public enum Disparador
        {
            AlIniciar,              // pasa el "retraso inicial" desde que arranca la escena
            AlTerminarPasoAnterior, // en cuanto se cierra el mensaje del paso anterior
            PasarMarcador,          // el niño llega (hacia la derecha) a la X del marcador
            ObjetoRecogido,         // el jugador recogió un ObjetoRecogible
            FosforoEncendido,       // el jugador encendió un fósforo
            FosforoApagado,         // se apagó un fósforo (se consumió o lo apagó el jugador con Q)
            ObjetoInspeccionado,    // el jugador abrió un ObjetoInteractivo
            PrimerPlanoCerrado,     // se cerró una vista de primer plano (el cajón del inicio, el armario...).
            ObjetoGuardado,         // se guardó algo en el Inventario (la foto, una llave...).
            ConFosforoEncendido     // hay un fósforo encendido en este momento (no "alguna vez").
                                    // Los nuevos van al final: los pasos se guardan en la escena por número.
        }

        // Los campos son public porque el tutorial (otra clase) los lee; es solo un
        // contenedor de datos que se rellena en el Inspector.
        [Serializable]
        public class Paso
        {
            [Tooltip("Solo para identificarlo en el Inspector y en la Consola.")]
            public string nombre;

            [Tooltip("Qué tiene que pasar para que aparezca el mensaje de este paso.")]
            public Disparador disparador;

            [Tooltip("Solo si el disparador es PasarMarcador: objeto vacío colocado en la escena.")]
            public Transform marcador;

            [Tooltip("Panel de UI con el texto del mensaje. Se enciende y apaga solo.")]
            public GameObject panel;

            [Tooltip("Marcado: congela el juego y el mensaje se cierra al pulsar A o D (flechas también). Úsalo solo en el paso de movimiento.")]
            public bool esperaMovimiento;

            [Tooltip("Segundos que se ve el mensaje. Se ignora si 'Espera Movimiento' está marcado.")]
            public float segundosVisible = 6f;

            [Tooltip("Opcional: objeto que parpadea desde que sale este mensaje hasta que arranca el paso siguiente.")]
            public ResaltadoParpadeo resaltar;

            [Tooltip("Marcado: si se apaga un fósforo antes de que este paso haya salido, el paso se salta. Evita que el tutorial se quede esperando algo que ya no puede pasar con el primer fósforo (por ejemplo, examinar un objeto con un fósforo que ya se consumió).")]
            public bool saltarSiSeApagaUnFosforo;

            [Tooltip("Marcado: el mensaje no se oculta por tiempo, se queda hasta que arranca el paso siguiente. Úsalo para indicaciones que el jugador debe cumplir (\"Pulsa E\"). En el último paso se queda en pantalla para siempre: sirve para el objetivo fijo.")]
            public bool mantenerHastaSiguientePaso;

            [Tooltip("Marcado: el mensaje se cierra al pulsar A o D (o las flechas), sin congelar el juego. Si no se pulsa, se cierra igual a los 'Segundos Visible'.")]
            public bool cerrarAlMoverse;

            [Tooltip("Marcado: el mensaje puede salir con una vista de cerca abierta (el cajón del inicio, el armario...). Desmarcado: espera a que se cierre, y si ya estaba a la vista se esconde mientras tanto.")]
            public bool permitirEnPrimerPlano;

            [Tooltip("Marcado: el mensaje queda en pantalla para siempre, aunque sigan otros pasos (el objetivo fijo de la esquina). Solo se esconde mientras hay una vista de cerca abierta.")]
            public bool permanente;

            [Tooltip("Marcado: este paso y los siguientes que también lo tengan pueden salir en cualquier orden, según qué pase primero (apagar un fósforo, guardar algo...).")]
            public bool enCualquierOrden;
        }

        [Header("Referencias")]
        [Tooltip("El niño. Si queda vacío se busca el NinoController en la escena.")]
        [SerializeField] private Transform jugador;

        [Header("Configuración")]
        [Tooltip("Segundos de juego antes de que arranque un paso con disparador AlIniciar.")]
        [SerializeField] private float retrasoInicial = 1f;

        [Tooltip("Si está marcado, la tecla E no enciende fósforos hasta que se recoja un ObjetoRecogible.")]
        [SerializeField] private bool bloquearFosforosHastaRecoger = true;

        [Header("Pasos (en orden)")]
        [SerializeField] private Paso[] pasos;

        private int indice;                 // paso actual
        private bool mensajeVisible;        // false = esperando disparador, true = mostrando el mensaje
        private bool terminado;
        private bool pausandoJuego;
        private bool fosforosBloqueados;
        private float silencio;             // cuánto hace que Luis no dice nada
        private float tiempoActivo;
        private float temporizadorMensaje;
        private GameObject panelPendiente;  // mensaje que sigue visible esperando al paso siguiente
        private bool pendientePermitido;    // ese mensaje puede verse con una vista de cerca abierta
        private GameObject panelPermanente; // objetivo fijo: queda para siempre
        private readonly System.Collections.Generic.HashSet<GameObject> escondidos = new System.Collections.Generic.HashSet<GameObject>();

        // Banderas "ya pasó": si el jugador hace algo antes de que le toque ese paso
        // (por ejemplo recoge el objeto antes de llegar al marcador), el tutorial no
        // se queda esperando un evento que ya ocurrió.
        private const float EsperaDeSilencio = 1.5f;
        private bool fosforoYaEncendido;
        private bool fosforoYaApagado;
        private bool objetoYaRecogido;
        private bool objetoYaInspeccionado;
        private bool primerPlanoYaCerrado;
        private bool objetoYaGuardado;

        private void OnEnable()
        {
            FosforoManager.OnFosforoEncendido += MarcarFosforoEncendido;
            FosforoManager.OnFosforoApagado += MarcarFosforoApagado;
            ObjetoRecogible.OnRecogido += MarcarObjetoRecogido;
            ObjetoInteractivo.OnObjetoInspeccionado += MarcarObjetoInspeccionado;
            PanelInspeccion.OnCerrado += MarcarPrimerPlanoCerrado;
            Inventario.OnObjetoAgregado += MarcarObjetoGuardado;
        }

        private void OnDisable()
        {
            FosforoManager.OnFosforoEncendido -= MarcarFosforoEncendido;
            FosforoManager.OnFosforoApagado -= MarcarFosforoApagado;
            ObjetoRecogible.OnRecogido -= MarcarObjetoRecogido;
            ObjetoInteractivo.OnObjetoInspeccionado -= MarcarObjetoInspeccionado;
            PanelInspeccion.OnCerrado -= MarcarPrimerPlanoCerrado;
            Inventario.OnObjetoAgregado -= MarcarObjetoGuardado;
            FosforoSinGastar(false);

            // timeScale es global y sobrevive al cambio de escena: nunca lo dejamos en 0.
            if (pausandoJuego)
            {
                Time.timeScale = 1f;
                pausandoJuego = false;
            }

            // Si el tutorial se apaga a medias, no dejamos al jugador sin poder encender fósforos.
            DesbloquearFosforos();
        }

        private void Start()
        {
            // Al perder (o ganar) los mensajes se van: no queda el "Objetivo: ..." sobre el final.
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.OnStateChanged += AlCambiarEstado;

            if (jugador == null)
            {
                var nino = FindFirstObjectByType<NinoController>();
                if (nino != null) jugador = nino.transform;
            }

            // Todo apagado de entrada: cada paso enciende lo suyo cuando le toca.
            foreach (var paso in pasos)
            {
                if (paso.panel != null)
                {
                    HacerLegible(paso.panel);
                    paso.panel.SetActive(false);
                }
                if (paso.resaltar != null) paso.resaltar.Desactivar();

                // El objetivo fijo de la esquina cambia con el avance.
                if (paso.permanente && paso.panel != null) paso.panel.AddComponent<ObjetivoProgresivo>();
            }

            if (bloquearFosforosHastaRecoger && FosforoManager.Instance != null)
            {
                FosforoManager.Instance.HabilitarEncendido(false);
                fosforosBloqueados = true;
            }

            if (pasos.Length == 0) terminado = true;
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.OnStateChanged -= AlCambiarEstado;
        }

        // Derrota o victoria: se apagan todos los mensajes del tutorial, también el objetivo fijo,
        // y el tutorial se da por terminado.
        private void AlCambiarEstado(GameState estado)
        {
            if (estado != GameState.Derrota && estado != GameState.Victoria) return;

            FosforoSinGastar(false);
            foreach (var paso in pasos) Apagar(paso.panel);
            Apagar(panelPermanente);
            Apagar(panelPendiente);
            panelPermanente = null;
            panelPendiente = null;

            if (pausandoJuego)
            {
                Time.timeScale = 1f;
                pausandoJuego = false;
            }
            DesbloquearFosforos();
            mensajeVisible = false;
            terminado = true;
        }

        private void Update()
        {
            // Con una vista de cerca abierta (cajón, armario, inventario, tarjeta...) los
            // mensajes no se ven: no tienen que ver con lo que se está mirando.
            // Con el menú de pausa abierto tampoco: se veían a través del velo, pisando
            // los botones (video de David, 2026-12-21).
            bool pausado = PauseManager.Instance != null && PauseManager.Instance.EstaPausado;
            bool tapado = HayPrimerPlanoAbierto() || pausado;
            // El objetivo fijo también se aparta mientras hay otro mensaje del tutorial a
            // la vista: de a un mensaje por vez (2026-11-17).
            Esconder(panelPermanente, tapado || HayOtroMensaje());
            Esconder(panelPendiente, tapado && (pausado || !pendientePermitido));

            if (terminado) return;

            // Con el menú de pausa abierto el tutorial espera: si no, pulsar A/D en la
            // pausa cerraba el paso de movimiento y ponía timeScale en 1 debajo del menú.
            // Su mensaje se esconde y vuelve al reanudar (más abajo, con 'oculto').
            if (pausado)
            {
                if (mensajeVisible) Esconder(pasos[indice].panel, true);
                return;
            }

            tiempoActivo += PasoDeTiempo();
            silencio = CartelNarrativa.Instancia.Hablando ? 0f : silencio + PasoDeTiempo();
            Paso paso = pasos[indice];

            if (!mensajeVisible)
            {
                if (paso.saltarSiSeApagaUnFosforo && fosforoYaApagado)
                {
                    SaltarPaso();
                    return;
                }

                if (paso.enCualquierOrden && !DisparadorCumplido(paso))
                {
                    TraerAdelanteElQueYaSeCumplio();
                    paso = pasos[indice];
                }

                // Los avisos sueltos (al apagarse un fósforo, al guardar algo) esperan a que Luis
                // termine de hablar: salían dos textos a la vez (video del 24/12).
                if (paso.enCualquierOrden && silencio < EsperaDeSilencio) return;

                if ((!tapado || paso.permitirEnPrimerPlano) && DisparadorCumplido(paso)) MostrarPaso(paso);
                return;
            }

            // El mensaje ya estaba a la vista y se abrió un primer plano: se esconde y su
            // tiempo no corre hasta que se cierre.
            bool oculto = tapado && !paso.permitirEnPrimerPlano;
            Esconder(paso.panel, oculto);
            if (oculto) return;

            if (paso.cerrarAlMoverse && (JugadorPulsoMovimiento() || HizoClicParaCaminar(paso)))
            {
                CerrarPaso(paso);
                return;
            }

            if (paso.esperaMovimiento)
            {
                if (JugadorPulsoMovimiento()) CerrarPaso(paso);
            }
            else if (paso.mantenerHastaSiguientePaso)
            {
                // Este paso ya cumplió su parte: pasamos al siguiente, pero su mensaje queda a la vista.
                CerrarPaso(paso);
            }
            else
            {
                temporizadorMensaje -= PasoDeTiempo();
                if (temporizadorMensaje <= 0f) CerrarPaso(paso);
            }
        }

        // Tiempo real, pero quieto con el juego congelado (timeScale 0): así la cámara
        // lenta de los primeros planos no estira los mensajes del tutorial.
        private static bool HayPrimerPlanoAbierto()
        {
            var panel = PanelInspeccion.Instance;
            return panel != null && (panel.EstaAbierto || panel.HayCapaAbierta);
        }

        private bool HayOtroMensaje()
        {
            if (panelPendiente != null && panelPendiente != panelPermanente && panelPendiente.activeSelf) return true;
            if (terminado || !mensajeVisible || indice >= pasos.Length) return false;
            GameObject actual = pasos[indice].panel;
            return actual != null && actual != panelPermanente && actual.activeSelf;
        }

        // Solo vuelve a mostrar lo que escondió él: si el jugador cerró un mensaje (la X
        // de la tarjeta "Pulsa E"), no reaparece al cerrar una vista de cerca.
        // Los mensajes van sobre el cuarto: con contorno y sombra se leen también sobre
        // la luz de la puerta o del fósforo (2026-11-17). La hoja de instrucciones no:
        // es tinta oscura sobre papel.
        private static void HacerLegible(GameObject panel)
        {
            if (panel.GetComponentInChildren<TarjetaTutorial>(true) != null) return;
            // Es solo estética: si algo falla, el tutorial sigue igual.
            foreach (var t in panel.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                try
                {
                    UIRuntime.Legible(t);
                    // Los textos cortos (las teclas A y D) ya tienen su propio marco.
                    if (t.text.Length > 3)
                    {
                        t.color = ArteUI.TextoClaro;
                        FondoMensaje.Poner(t);
                    }
                }
                catch (Exception e) { Debug.LogWarning($"No se pudo poner contorno a {t.name}: {e.Message}"); }
            }
        }

        /// <summary>
        /// Para un arranque sin el cajón del inicio (la escena 3D, por ahora): los pasos que
        /// esperaban a que se cerrara ese primer plano no quedan trabados.
        /// </summary>
        public void SinPrimerPlanoInicial() => primerPlanoYaCerrado = true;

        /// <summary>
        /// Sin tutorial (reintentar tras perder, o "Omitir intro y tutorial"): no sale
        /// ningún mensaje, solo el objetivo fijo, y los fósforos quedan habilitados.
        /// </summary>
        public void Omitir()
        {
            foreach (var paso in pasos)
            {
                Apagar(paso.panel);
                if (paso.resaltar != null) paso.resaltar.Desactivar();
                if (paso.permanente) panelPermanente = paso.panel;
            }
            if (panelPermanente != null) panelPermanente.SetActive(true);
            panelPendiente = null;
            mensajeVisible = false;
            terminado = true;
            DesbloquearFosforos();
        }

        private void Esconder(GameObject panel, bool esconder)
        {
            if (panel == null) return;
            if (esconder)
            {
                if (panel.activeSelf)
                {
                    panel.SetActive(false);
                    escondidos.Add(panel);
                }
            }
            else if (escondidos.Remove(panel))
            {
                panel.SetActive(true);
            }
        }

        private void Apagar(GameObject panel)
        {
            if (panel == null) return;
            panel.SetActive(false);
            escondidos.Remove(panel);
        }

        // Entre los pasos "en cualquier orden", el primero cuyo disparador ya se cumplió
        // pasa a ser el actual (intercambia su lugar con el que estaba esperando).
        private void TraerAdelanteElQueYaSeCumplio()
        {
            for (int j = indice + 1; j < pasos.Length; j++)
            {
                if (!pasos[j].enCualquierOrden) break;
                if (!DisparadorCumplido(pasos[j])) continue;

                (pasos[indice], pasos[j]) = (pasos[j], pasos[indice]);
                return;
            }
        }

        private static float PasoDeTiempo() => Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;

        private bool DisparadorCumplido(Paso paso)
        {
            switch (paso.disparador)
            {
                case Disparador.AlIniciar:
                    return tiempoActivo >= retrasoInicial;

                case Disparador.AlTerminarPasoAnterior:
                    return true;

                case Disparador.PasarMarcador:
                    if (paso.marcador == null || jugador == null)
                    {
                        // Preferimos saltar el paso a dejar el tutorial trabado para siempre.
                        Debug.LogWarning($"[Tutorial] El paso '{paso.nombre}' no tiene marcador o jugador asignado. Se muestra de inmediato.");
                        return true;
                    }
                    return jugador.position.x >= paso.marcador.position.x;

                case Disparador.ObjetoRecogido:
                    return objetoYaRecogido;

                case Disparador.FosforoEncendido:
                    return fosforoYaEncendido;

                case Disparador.FosforoApagado:
                    return fosforoYaApagado;

                case Disparador.ObjetoInspeccionado:
                    return objetoYaInspeccionado;

                case Disparador.PrimerPlanoCerrado:
                    return primerPlanoYaCerrado;
                case Disparador.ObjetoGuardado:
                    return objetoYaGuardado;

                case Disparador.ConFosforoEncendido:
                    return FosforoManager.Instance != null && FosforoManager.Instance.Encendido;

                default:
                    return true;
            }
        }

        private void MostrarPaso(Paso paso)
        {
            // El resalte del paso anterior dura hasta que arranca este.
            if (indice > 0 && pasos[indice - 1].resaltar != null)
                pasos[indice - 1].resaltar.Desactivar();

            // Igual que el mensaje que se quedó esperando: se oculta cuando arranca el siguiente.
            if (panelPendiente != null)
            {
                Apagar(panelPendiente);
                panelPendiente = null;
            }

            mensajeVisible = true;
            temporizadorMensaje = paso.segundosVisible;
            if (paso.permanente) panelPermanente = paso.panel;

            if (paso.cerrarAlMoverse) FosforoSinGastar(true);
            if (paso.panel != null) paso.panel.SetActive(true);
            if (paso.resaltar != null) paso.resaltar.Activar();

            if (paso.esperaMovimiento)
            {
                Time.timeScale = 0f;
                pausandoJuego = true;
            }

            Debug.Log($"[Tutorial] Paso {indice + 1}/{pasos.Length}: {paso.nombre}");
        }

        private void CerrarPaso(Paso paso)
        {
            if (paso.cerrarAlMoverse) FosforoSinGastar(false);
            if (paso.panel != null && !paso.permanente)
            {
                if (paso.mantenerHastaSiguientePaso)
                {
                    panelPendiente = paso.panel;
                    pendientePermitido = paso.permitirEnPrimerPlano;
                }
                else Apagar(paso.panel);
            }

            if (pausandoJuego)
            {
                Time.timeScale = 1f;
                pausandoJuego = false;
            }

            mensajeVisible = false;
            indice++;

            if (indice >= pasos.Length) Terminar();
        }

        private void SaltarPaso()
        {
            Debug.Log($"[Tutorial] Paso {indice + 1} saltado: ya se apagó un fósforo.");

            indice++;
            if (indice >= pasos.Length) Terminar();
        }

        private void Terminar()
        {
            terminado = true;

            // El último resalte no tiene "paso siguiente" que lo apague.
            var ultimo = pasos[pasos.Length - 1];
            if (ultimo.resaltar != null) ultimo.resaltar.Desactivar();

            Debug.Log("[Tutorial] Terminado.");
        }

        private bool JugadorPulsoMovimiento()
        {
            var teclado = Keyboard.current;
            if (teclado == null) return false;

            return Terror.Controles.Pulsada(Terror.Accion.Izquierda) || Terror.Controles.Pulsada(Terror.Accion.Derecha);
        }

        // También se camina con clic. El primer segundo no cuenta: puede ser el clic que cerró la hoja.
        private bool HizoClicParaCaminar(Paso paso) =>
            temporizadorMensaje < paso.segundosVisible - 1f && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        // Mientras se enseña a caminar el fósforo no se gasta.
        private static void FosforoSinGastar(bool si)
        {
            if (FosforoManager.Instance != null) FosforoManager.Instance.SinGastar = si;
        }

        private void DesbloquearFosforos()
        {
            if (!fosforosBloqueados) return;
            fosforosBloqueados = false;

            if (FosforoManager.Instance != null)
                FosforoManager.Instance.HabilitarEncendido(true);
        }

        private void MarcarFosforoEncendido() => fosforoYaEncendido = true;

        private void MarcarFosforoApagado()
        {
            fosforoYaApagado = true;
            silencio = 0f; // lo que Luis piensa al quedar a oscuras va primero
        }

        private void MarcarObjetoRecogido(ObjetoRecogible objeto)
        {
            objetoYaRecogido = true;
            // El cajón del inicio se puede cerrar antes de tomar los fósforos: ese cierre
            // no cuenta para el paso que espera "volver al cuarto" después de prender uno.
            primerPlanoYaCerrado = false;
            DesbloquearFosforos();
        }

        private void MarcarObjetoInspeccionado(ObjetoInteractivo objeto) => objetoYaInspeccionado = true;

        private void MarcarPrimerPlanoCerrado() => primerPlanoYaCerrado = true;
        private void MarcarObjetoGuardado(DefinicionObjeto _) => objetoYaGuardado = true;
    }
}
