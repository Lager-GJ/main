using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Terror.UI.UIRuntime;

namespace Terror.UI
{
    /// <summary>
    /// Nuevo inicio del cuarto 1 (2026-10-19). Las tarjetas de Historia terminan con Luis
    /// abriendo el cajón de la mesita, y el juego arranca justo ahí:
    ///
    /// 1. Puerta abierta: entra un poco de luz de afuera (luzPuerta) y el cajón se ve en
    ///    primer plano. Todos sus objetos se pueden tocar y muestran su mensaje.
    /// 2. Al tocar la caja de fósforos ("El Cuco") se ve en primer plano: se puede
    ///    voltear y, al abrirla, la puerta se cierra de golpe, se va la luz y todo queda
    ///    casi a oscuras. Recién ahí se pueden prender fósforos (aparece la hoja de
    ///    instrucciones "Pulsa E" del tutorial). Ver VistaCajaFosforos.
    /// 3. Con el primer fósforo encendido aparece la nota que estaba debajo de la caja.
    ///    Desde ese momento el cajón se puede cerrar, y se reabre desde el velador
    ///    (solo con fósforo encendido, como el resto del cuarto).
    ///
    /// El cajón se arma en runtime dentro del Canvas de la UI (igual que CinematicaPuerta
    /// y SelectorDeCuartos), así que el arte, las posiciones y los textos se cambian en
    /// el Inspector de este componente sin tocar la escena. Se muestra con PanelInspeccion,
    /// así Escape, el click afuera y el resto de los sistemas lo tratan como cualquier
    /// otro primer plano (el armario, por ejemplo).
    /// </summary>
    public class InicioCuarto : MonoBehaviour, ICapaEscape
    {
        [Serializable]
        public class ElementoCajon
        {
            [Tooltip("Se muestra al pasar el mouse.")]
            public string nombre;
            public Sprite sprite;
            [Tooltip("Centro del objeto dentro del cajón, en píxeles (0,0 = centro del cajón).")]
            public Vector2 posicion;
            public Vector2 tamano = new Vector2(200f, 200f);
            public float rotacion;
            [Tooltip("El otro lado del objeto: se ve al darle la vuelta en el primer plano. Vacío = no se da vuelta.")]
            public Sprite reverso;
            [Tooltip("Arte de la tarjeta que se abre al tocarlo (como las de Historia). Vacío = el dibujo del objeto en grande sobre una tarjeta gris provisoria.")]
            public Sprite ilustracion;
            [Tooltip("Textos de su tarjeta, en orden: el botón > pasa al siguiente y el último cierra la tarjeta.")]
            [TextArea(1, 3)] public string[] textos;
            [Tooltip("Vacío = sonidoObjeto.")]
            public AudioClip sonido;
        }

        private enum Fase { PuertaAbierta, Oscuro, Iluminado }

        [Header("Escena")]
        [Tooltip("Canvas de la UI (ControladorGeneral). El cajón se crea adentro.")]
        [SerializeField] private RectTransform contenedorUI;
        [Tooltip("El cajón se pone justo después de este hijo (OSCURO), para que la viñeta de la Presencia no lo tape y los mensajes del tutorial queden arriba.")]
        [SerializeField] private RectTransform insertarDespuesDe;
        [Tooltip("Luz que entra por la puerta abierta. Se apaga con el portazo.")]
        [SerializeField] private Light2D luzPuerta;
        [Tooltip("Mueble del cuarto donde está el cajón (VeladorB): la cámara hace zoom hacia él al abrirlo.")]
        [SerializeField] private Transform origenZoom;
        [Tooltip("ObjetoRecogible de los fósforos (el de la Mesita de Diego). Al tomar la caja se llama a su Recoger(): muestra el contador de fósforos y avanza el tutorial.")]
        [SerializeField] private ObjetoRecogible fosforosRecogibles;
        [SerializeField] private TMP_FontAsset fuente;
        [Tooltip("Desmarcado: el juego arranca sin la secuencia (útil para probar el resto del cuarto).")]
        [SerializeField] private bool empezarConCajonAbierto = true;
        [Tooltip("HUD que no se ve durante el inicio. Aparece con el primer fósforo.")]
        [SerializeField] private GameObject[] ocultarHastaPrimerFosforo;

        [Header("En el cuarto (cambio de perspectiva)")]
        [Tooltip("Marcado: el cajón se abre en el velador del cuarto y la cámara se acerca (sin ventana). Desmarcado: la vista vieja a pantalla completa.")]
        [SerializeField] private bool enElCuarto = true;
        [Tooltip("Canvas del mundo (Interactuables).")]
        [SerializeField] private RectTransform contenedorMundo;
        [Tooltip("Imagen del velador cerrado en el cuarto (VeladorB). Se esconde mientras el cajón está abierto.")]
        [SerializeField] private Image veladorCerrado;
        [Tooltip("Dibujo del velador con el cajón afuera, del mismo tamaño que el cerrado (CajonAbr).")]
        [SerializeField] private Sprite spriteVeladorAbierto;
        [Tooltip("El mismo velador abierto pero SIN la caja de fósforos pintada. Al tomar la caja, el dibujo cambia a este. Vacío = la caja pintada se queda. Tiene que tener el mismo recorte y tamaño que el de arriba.")]
        [SerializeField] private Sprite spriteVeladorSinCaja;
        [Tooltip("Tamaño en píxeles de la imagen ORIGINAL del velador abierto (el recorte del sprite). Las coordenadas de abajo se miden en ese tamaño; si Unity reduce la textura (Max Size), el juego las convierte solas. 0,0 = usar el tamaño que tenga el sprite.")]
        [SerializeField] private Vector2 tamanoOriginalDibujo = Vector2.zero;
        [Tooltip("Centro del interior del cajón en el dibujo del velador abierto, en píxeles del dibujo (0,0 = arriba a la izquierda).")]
        [SerializeField] private Vector2 centroCajonEnDibujo = new Vector2(279f, 345f);
        [Tooltip("Ancho y fondo del interior del cajón en el dibujo, en píxeles.")]
        [SerializeField] private Vector2 tamanoCajonEnDibujo = new Vector2(180f, 50f);
        [Tooltip("Marcado: los objetos se acuestan sobre el piso del cajón con perspectiva (cajón inclinado, visto un poco desde arriba). Usa las dos listas de esquinas de abajo en vez de Centro/Tamaño.")]
        [SerializeField] private bool acostarObjetos = true;
        [Tooltip("Borde de arriba del cajón en el dibujo del velador abierto, en píxeles (0,0 arriba a la izquierda): fondo izq., fondo der., frente der., frente izq.")]
        [SerializeField] private Vector2[] bordeCajonEnDibujo =
        {
            new Vector2(198f, 318f), new Vector2(402f, 318f), new Vector2(350f, 436f), new Vector2(132f, 436f)
        };
        [Tooltip("Ese mismo borde en las coordenadas de diseño del cajón (las de la posición de cada objeto; el dibujo Fondo Cajon visto desde arriba).")]
        [SerializeField] private Vector2[] bordeCajonEnDiseno =
        {
            new Vector2(-578.7f, 307.8f), new Vector2(576f, 307.8f), new Vector2(624.6f, -216f), new Vector2(-624.6f, -216f)
        };
        [Tooltip("Tamaño de la cámara respecto del normal (0.25 = cuatro veces más cerca).")]
        [SerializeField, Range(0.1f, 1f)] private float zoomCajon = 0.25f;
        [Tooltip("Color de los objetos del cajón. La luz (puerta, fósforo) hace el resto.")]
        [SerializeField] private Color tinteEnCuarto = new Color(0.85f, 0.83f, 0.8f, 1f);
        [Tooltip("Vacío = el material con luz del fondo.")]
        [SerializeField] private Material materialIluminado;
        [Tooltip("Luz del fósforo sobre el velador mientras se mira el cajón (opcional).")]
        [SerializeField] private GameObject luzVista;

        [Header("Cajón")]
        [SerializeField] private Sprite fondoCajon;
        [SerializeField] private Vector2 tamanoCajon = new Vector2(1260f, 720f);
        [SerializeField] private Vector2 posicionCajon = new Vector2(0f, -60f);
        [SerializeField] private Sprite brilloFosforo;

        [Header("Caja de fósforos")]
        [SerializeField] private string nombreFosforos = "Fósforos «El Cuco»";
        [Tooltip("Lo que se lee arriba al pasar el mouse por la caja: dice qué se hace con ella.")]
        [SerializeField] private string verboFosforos = "Examinar la caja de fósforos";
        [SerializeField] private Sprite spriteFosforos;
        [SerializeField] private Vector2 posicionFosforos = new Vector2(40f, -10f);
        [SerializeField] private Vector2 tamanoFosforos = new Vector2(306f, 198f);
        [SerializeField] private float rotacionFosforos = -3f;
        [Tooltip("Marcado: la caja ya está pintada en el dibujo del cajón. La zona queda invisible (solo recibe el clic y el resaltado de nombre) y se ubica con Posicion/Tamano Fosforos encima del dibujo.")]
        [SerializeField] private bool fosforosYaDibujados = true;

        [Header("Caja en primer plano (se voltea y se abre)")]
        [Tooltip("Desmarcado: como antes, tocar la caja en el cajón ya provoca el portazo.")]
        [SerializeField] private bool cajaEnPrimerPlano = true;
        [SerializeField] private VistaCajaFosforos.Config caja = new VistaCajaFosforos.Config();

        [Header("Nota (debajo de los fósforos)")]
        [SerializeField] private string nombreNota = "Una nota";
        [SerializeField] private Sprite spriteNota;
        [SerializeField] private Vector2 posicionNota = new Vector2(40f, -18f);
        [SerializeField] private Vector2 tamanoNota = new Vector2(270f, 198f);
        [SerializeField] private float rotacionNota = 4f;
        [Tooltip("Arte de la tarjeta de la nota. Vacío = el dibujo de la nota en grande.")]
        [SerializeField] private Sprite ilustracionNota;
        [Tooltip("El otro lado de la nota (primer plano).")]
        [SerializeField] private Sprite reversoNota;
        [TextArea(1, 3)] [SerializeField] private string[] textosNota =
        {
            "Es la letra de la abuelita... (próximamente)"
        };
        [Tooltip("Para conectar el contenido real de la nota cuando exista.")]
        [SerializeField] private UnityEvent alLeerNota;
        [Tooltip("Marcado: al encender el primer fósforo aparece la nota que estaba debajo de la caja. Desmarcado: no hay nota.")]
        [SerializeField] private bool hayNota = false;

        [Header("Tarjetas (mismo concepto que Historia)")]
        [Tooltip("Borde del cajón y de las tarjetas provisorias. Vacío = borde de tiza generado en código.")]
        [SerializeField] private Sprite marcoTarjeta;
        [Tooltip("Botón > (el mismo de Historia).")]
        [SerializeField] private Sprite spriteSiguiente;
        [SerializeField] private bool cajonConMarco = true;
        [SerializeField] private Vector2 tamanoTarjeta = new Vector2(1000f, 510f);
        [SerializeField] private Vector2 posicionTarjeta = new Vector2(0f, 70f);
        [SerializeField] private Color colorTarjetaProvisoria = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Header("Otros objetos del cajón")]
        [SerializeField] private ElementoCajon[] elementos;

        [Header("Textos")]
        [TextArea(1, 3)] [SerializeField] private string textoAlAbrir = "Aquí guarda la abuelita sus cosas... y los fósforos.";
        [TextArea(1, 3)] [SerializeField] private string textoTomarFosforos = "«El Cuco»... «Cada llama tiene un precio». Qué raro.";
        [TextArea(1, 3)] [SerializeField] private string textoPortazo = "";
        [TextArea(1, 3)] [SerializeField] private string textoSinLuz = "Está muy oscuro. No veo nada.";
        [TextArea(1, 3)] [SerializeField] private string textoNotaAparece = "Debajo de los fósforos había una nota...";
        [SerializeField] private string textoAyudaCerrar = "Esc o clic afuera para volver al cuarto";
        [Tooltip("Lo que piensa Luis si cierra el cajón sin llevarse los fósforos.")]
        [TextArea(1, 2)] [SerializeField] private string textoCerrarSinFosforos = "Mejor me llevo los fósforos del cajón... por si se corta la luz.";

        [Header("Sonidos")]
        [SerializeField] private AudioClip sonidoAbrirCajon;
        [SerializeField] private AudioClip sonidoTomarFosforos;
        [SerializeField] private AudioClip sonidoPortazo;
        [SerializeField] private AudioClip sonidoRevelarNota;
        [SerializeField] private AudioClip sonidoObjeto;

        [Header("Luz del cajón")]
        [Tooltip("Color del cajón mientras entra la luz de la puerta.")]
        [SerializeField] private Color tintePuerta = new Color(0.78f, 0.82f, 0.92f, 1f);
        [Tooltip("Color del cajón a oscuras (después del portazo, sin fósforo).")]
        [SerializeField] private Color tinteOscuro = new Color(0.17f, 0.17f, 0.19f, 1f);
        [Tooltip("Color del cajón con un fósforo encendido.")]
        [SerializeField] private Color tinteFosforo = new Color(1f, 0.93f, 0.82f, 1f);
        [SerializeField, Range(0f, 1f)] private float fondoConPuertaAbierta = 0.55f;
        [SerializeField, Range(0f, 1f)] private float fondoAOscuras = 0.9f;
        [Tooltip("Segundos entre tomar los fósforos y el portazo.")]
        [SerializeField] private float esperaAntesDelPortazo = 0.7f;
        [SerializeField] private float duracionApagarLuz = 0.25f;
        [SerializeField] private float sacudidaPortazo = 22f;

        /// <summary>La puerta se cerró de golpe (fin de la parte con luz de afuera).</summary>
        public static event Action OnPuertaCerrada;

        /// <summary>
        /// Lo pone el botón "Omitir intro" de Historia. Con true el cuarto no pasa por el
        /// cajón ni por el tutorial: Luis empieza con la caja de fósforos, a oscuras, y
        /// solo falta pulsar E para encender el primero. "Volver a ver tutorial" lo apaga.
        /// </summary>
        public static bool OmitirTutorial;

        /// <summary>El jugador leyó la nota de debajo de los fósforos.</summary>
        public static event Action OnNotaLeida;

        private Fase fase = Fase.Iluminado;
        private bool construido;

        private GameObject panel;
        private CanvasGroup grupoPanel;
        private Image fondoOscuro;
        private RectTransform interior;
        private Image imagenInterior;
        private Image luzPuertaOverlay;
        private Image brillo;
        private ZonaCajon zonaFosforos;
        private ZonaCajon zonaNota;
        private Image imagenVeladorAbierto;
        private Sprite spriteVeladorConCaja;
        private ZonaCajon[] zonasElementos;
        private int[] clicksElementos;
        private TextMeshProUGUI textoEtiqueta;
        private AudioSource audioFuente;
        private NinoController nino;

        private Color tinteActual;
        private float intensidadBasePuerta;
        private Vector2 posicionBaseInterior;
        private Vector3 escalaInterior = Vector3.one;
        private Coroutine rutinaTinte;
        private Coroutine rutinaSacudida;
        private ZonaCajon zonaEncima;

        private GameObject tarjeta;
        private CanvasGroup grupoTarjeta;
        private RectTransform rectTarjeta;
        private Image fondoTarjeta;
        private Image ilustracionTarjeta;
        private Image objetoTarjeta;
        private Image bordeTarjeta;
        private TextMeshProUGUI nombreTarjeta;
        private TextMeshProUGUI textoTarjeta;
        private string[] textosTarjeta;
        private int indiceTarjeta;
        private Image marcoCajon;
        private VistaCajaFosforos vistaCaja;
        private bool notaPendiente;
        private GameObject botonVolverATutorial;

        public Color Tinte => tinteActual;

        private bool UsaCuarto => enElCuarto && contenedorMundo != null && veladorCerrado != null;

        private bool Acostando => UsaCuarto && acostarObjetos && bordeCajonEnDibujo != null && bordeCajonEnDibujo.Length == 4
            && bordeCajonEnDiseno != null && bordeCajonEnDiseno.Length == 4;

        // Del diseño del cajón (visto desde arriba) al rectángulo del velador en el cuarto.
        private PlanoInclinado plano;
        private Vector2 tamanoDibujo = new Vector2(626f, 626f);
        private Vector2 tamanoEnCuarto;

        private Vector2 DisenoACuarto(Vector2 d)
        {
            Vector2 px = plano.Aplicar(d);
            return new Vector2((px.x / tamanoDibujo.x - 0.5f) * tamanoEnCuarto.x, (0.5f - px.y / tamanoDibujo.y) * tamanoEnCuarto.y);
        }

        private bool PanelAbierto => panel != null && panel.activeSelf;

        /// <summary>Con la puerta abierta el cajón se reabre sin fósforo (para el resaltado del velador).</summary>
        public bool SeAbreSinFosforo => construido && fase == Fase.PuertaAbierta;

        private bool TarjetaAbierta => tarjeta != null && tarjeta.activeSelf;

        // La tarjeta de un objeto es una "capa": Escape la cierra antes que el cajón.
        public bool CapaAbierta => TarjetaAbierta && PanelAbierto;
        public void CerrarCapa() => CerrarTarjeta();

        // ---------- Ciclo de vida ----------

        private void OnEnable()
        {
            FosforoManager.OnFosforoEncendido += AlEncenderFosforo;
            FosforoManager.OnFosforoApagado += AlApagarFosforo;
            PanelInspeccion.OnCerrado += AlCerrarseUnPrimerPlano;
        }

        private void OnDisable()
        {
            FosforoManager.OnFosforoEncendido -= AlEncenderFosforo;
            FosforoManager.OnFosforoApagado -= AlApagarFosforo;
            PanelInspeccion.OnCerrado -= AlCerrarseUnPrimerPlano;

            // Nunca dejamos el HUD oculto ni al niño quieto si esto se apaga a mitad de camino.
            AlfaHudOculto(1f);
            if (nino != null) nino.enabled = true;
        }

        private void Start()
        {
            nino = FindFirstObjectByType<NinoController>();

            if (luzPuerta != null)
            {
                intensidadBasePuerta = luzPuerta.intensity;
                luzPuerta.gameObject.SetActive(empezarConCajonAbierto);
            }

            if (empezarConCajonAbierto)
                StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            // Un frame: que PanelInspeccion, FosforoManager y el tutorial terminen su Start
            // (el tutorial bloquea la E hasta que se recojan los fósforos).
            yield return null;

            Construir();
            StartCoroutine(SilenciarMusicaDelMenu());
            AlfaHudOculto(0f);

            FosforoManager.Instance?.HabilitarEncendido(false);

            // La bandera vale solo para esta entrada: si se vuelve a cargar el cuarto
            // (reintentar, abrir JUEGO directo) el tutorial completo sale de nuevo.
            bool omitir = OmitirTutorial;
            OmitirTutorial = false;
            if (!omitir) CollarCuarzo.RecogidoEnElIntentoAnterior = false;
            if (omitir)
            {
                EmpezarConLaCajaEnLaMano();
                yield break;
            }

            fase = Fase.PuertaAbierta;
            PonerTinte(tintePuerta);
            FondoAlfa(fondoConPuertaAbierta);
            luzPuertaOverlay.color = Color.white;
            brillo.color = new Color(1f, 1f, 1f, 0f);

            // El cajón se puede cerrar desde el principio (pedido de David, 2026-10-28):
            // Luis queda en el cuarto con la luz de la puerta y vuelve tocando el velador.
            Mostrar();

            Sonar(sonidoAbrirCajon);
            Decir(textoAlAbrir);
        }

        // Es el estado en que queda el cuarto justo después del portazo (ver TomarFosforos),
        // pero con el cajón cerrado y sin pasar por el tutorial: la caja ya es de Luis y el
        // paso "Pulsa E" del tutorial se dispara al recoger los fósforos.
        private const string NombreCollar = "Collar de cuarzo";
        private static readonly string[] TextosCollar =
        {
            "El collar de la abuela.",
            "Una notita atada al cordón: «Si se pone rojo, quédate a oscuras».",
        };
        private ZonaCajon zonaCollar;

        private void EmpezarConLaCajaEnLaMano()
        {
            var collar = FindFirstObjectByType<CollarCuarzo>();
            if (collar != null && CollarCuarzo.RecogidoEnElIntentoAnterior)
            {
                collar.Poner();
                if (zonaCollar != null) zonaCollar.gameObject.SetActive(false);
            }

            QuitarCajaDelCajon();
            fase = Fase.Oscuro;
            PonerTinte(tinteOscuro);
            FondoAlfa(fondoAOscuras);
            luzPuertaOverlay.color = new Color(1f, 1f, 1f, 0f);
            brillo.color = new Color(1f, 1f, 1f, 0f);
            if (luzPuerta != null) luzPuerta.gameObject.SetActive(false);
            zonaFosforos.gameObject.SetActive(false); // ya están en la mano

            var tutorial = FindFirstObjectByType<TutorialSecuencial>();
            if (tutorial != null) tutorial.Omitir();

            if (fosforosRecogibles != null) fosforosRecogibles.Recoger();
            FosforoManager.Instance?.HabilitarEncendido(true);

            ConstruirBotonVolverATutorial();
        }

        // Abajo a la derecha: arriba pisaba la caja de fósforos. Solo se ve hasta que
        // se enciende el primer fósforo: después volver a empezar el cuarto perdería progreso.
        private void ConstruirBotonVolverATutorial()
        {
            Transform padre = contenedorUI != null ? contenedorUI : transform;
            RectTransform rt = NuevoRect("BotonVolverATutorial", padre, new Vector2(610f, -490f), new Vector2(640f, 70f));
            botonVolverATutorial = rt.gameObject;
            botonVolverATutorial.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // recibe el clic
            BotonPlano(botonVolverATutorial, VolverAVerTutorial);

            TextMeshProUGUI texto = NuevoTexto("Texto", rt, Vector2.zero, rt.sizeDelta, 42f, FontStyles.Normal);
            texto.text = "Volver a ver tutorial  »";

            if (panel != null && panel.transform.parent == padre)
                rt.SetSiblingIndex(panel.transform.GetSiblingIndex() + 1);
        }

        private void VolverAVerTutorial()
        {
            OmitirTutorial = false;
            Time.timeScale = 1f; // global: sobrevive a la recarga
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---------- API pública ----------

        /// <summary>
        /// Reabre el cajón. Conectado al botón VeladorB. Con la puerta abierta alcanza su
        /// luz; después, solo con un fósforo encendido, igual que el resto del cuarto.
        /// </summary>
        public void AbrirCajon()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return;
            if (PanelInspeccion.Instance != null && (PanelInspeccion.Instance.CierreBloqueado || PanelInspeccion.Instance.EstaAbierto)) return;
            if (PauseManager.Instance != null && PauseManager.Instance.EstaPausado) return;

            if (fase == Fase.PuertaAbierta && construido)
            {
                PonerTinte(tintePuerta);
                FondoAlfa(fondoConPuertaAbierta);
                luzPuertaOverlay.color = Color.white;
                brillo.color = new Color(1f, 1f, 1f, 0f);
                Mostrar();
                Sonar(sonidoAbrirCajon);
                Decir(textoAlAbrir);
                return;
            }

            if (fase != Fase.Iluminado) return; // a oscuras, sin fósforo, no se ve nada
            if (FosforoManager.Instance != null && !FosforoManager.Instance.PuedeInteractuar()) return;

            Construir();
            PonerTinte(tinteFosforo);
            FondoAlfa(fondoAOscuras);
            luzPuertaOverlay.color = new Color(1f, 1f, 1f, 0f);
            brillo.color = new Color(1f, 1f, 1f, 0.55f);

            Mostrar();
            Sonar(sonidoAbrirCajon);
        }

        // ---------- Clicks en el cajón ----------

        internal void ClicEnZona(ZonaCajon zona)
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return;
            if (PauseManager.Instance != null && PauseManager.Instance.EstaPausado) return;
            if (TarjetaAbierta) return;

            if (zona == zonaFosforos)
            {
                if (fase != Fase.PuertaAbierta) return;
                if (vistaCaja != null) AbrirVistaCaja();
                else StartCoroutine(TomarFosforos());
                return;
            }

            if (fase == Fase.Oscuro)
            {
                Decir(textoSinLuz);
                return;
            }

            if (fase == Fase.Iluminado && FosforoManager.Instance != null && !FosforoManager.Instance.PuedeInteractuar())
                return;

            if (zona == zonaNota)
            {
                MirarObjeto(nombreNota, spriteNota, reversoNota, ilustracionNota, textosNota, sonidoObjeto, zona);
                alLeerNota?.Invoke();
                OnNotaLeida?.Invoke();
                return;
            }

            if (zona == zonaCollar)
            {
                var collar = FindFirstObjectByType<CollarCuarzo>();
                if (collar == null) return;
                collar.Poner();
                MirarObjeto(NombreCollar, Resources.Load<Sprite>("Cuco/collar"), null, null, TextosCollar, sonidoObjeto, zona,
                    () => zonaCollar.gameObject.SetActive(false));
                return;
            }

            int i = Array.IndexOf(zonasElementos, zona);
            if (i < 0) return;

            ElementoCajon e = elementos[i];
            clicksElementos[i]++;
            MirarObjeto(e.nombre, e.sprite, e.reverso, e.ilustracion, e.textos, e.sonido != null ? e.sonido : sonidoObjeto, zona);
        }

        // Mirar un objeto del cajón (clic para leerlo, "Voltear" para darle la vuelta).
        // Con el cajón abierto en el cuarto, la cámara se acerca al objeto ahí mismo
        // (AcercamientoObjeto, 2026-10-30); si no, la ventana de primer plano, y sin
        // PrimerPlanoObjeto en la escena, la tarjeta de antes.
        private void MirarObjeto(string nombre, Sprite dibujo, Sprite reverso, Sprite ilustracion, string[] textos, AudioClip sonido, ZonaCajon zona = null, Action alCerrar = null)
        {
            var pp = PrimerPlanoObjeto.Instance;
            Sprite frente = dibujo != null ? dibujo : ilustracion;
            if (pp == null || frente == null)
            {
                AbrirTarjeta(nombre, dibujo, ilustracion, textos, sonido);
                return;
            }
            if (pp.Visible) return;
            var datos = new PrimerPlanoObjeto.Datos
            {
                nombre = nombre,
                frente = frente,
                reverso = reverso,
                textos = textos,
                alCerrar = () => { alCerrar?.Invoke(); ActualizarEtiqueta(); },
            };
            var acercamiento = AcercamientoObjeto.Instance;
            bool enCuarto = acercamiento != null && zona != null && acercamiento.Mostrar(datos, zona.transform as RectTransform);
            if (!enCuarto) pp.Mostrar(datos);
            Sonar(sonido);
            ActualizarEtiqueta();
        }

        // ---------- Tarjeta de un objeto ----------

        private void AbrirTarjeta(string nombre, Sprite dibujo, Sprite ilustracion, string[] textos, AudioClip sonido)
        {
            if (tarjeta == null) return;

            textosTarjeta = textos != null ? textos : Array.Empty<string>();
            indiceTarjeta = 0;

            // Con arte final la ilustración es la tarjeta entera (trae su propio borde,
            // como las de Historia). Sin arte: el dibujo del objeto en grande sobre gris.
            bool conArte = ilustracion != null;
            ilustracionTarjeta.sprite = ilustracion;
            ilustracionTarjeta.enabled = conArte;
            fondoTarjeta.color = conArte ? new Color(0f, 0f, 0f, 0f) : colorTarjetaProvisoria;
            bordeTarjeta.enabled = !conArte;
            objetoTarjeta.enabled = !conArte;
            objetoTarjeta.sprite = dibujo;
            objetoTarjeta.color = dibujo != null ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);
            objetoTarjeta.rectTransform.sizeDelta = dibujo != null ? tamanoTarjeta * 0.7f : new Vector2(tamanoTarjeta.y * 0.75f, tamanoTarjeta.y * 0.55f);
            nombreTarjeta.gameObject.SetActive(!conArte);
            nombreTarjeta.text = nombre;

            MostrarTextoTarjeta();
            tarjeta.SetActive(true);
            PanelInspeccion.Instance?.AbrirCapa(this);
            // Mientras se lee, el fósforo no se gasta.
            FosforoManager.Instance?.PausarQuemado(this);
            StartCoroutine(Animar(0.25f, p =>
            {
                grupoTarjeta.alpha = p;
                rectTarjeta.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, p);
            }));
            Sonar(sonido);
            ActualizarEtiqueta();
        }

        private void MostrarTextoTarjeta()
        {
            textoTarjeta.text = indiceTarjeta < textosTarjeta.Length ? textosTarjeta[indiceTarjeta] : "";
        }

        /// <summary>Botón &gt; y click sobre la tarjeta: siguiente texto; después del último, cierra.</summary>
        private void AvanzarTarjeta()
        {
            if (!TarjetaAbierta) return;
            if (PauseManager.Instance != null && PauseManager.Instance.EstaPausado) return;

            indiceTarjeta++;
            if (indiceTarjeta >= textosTarjeta.Length)
                CerrarTarjeta();
            else
                MostrarTextoTarjeta();
        }

        private void CerrarTarjeta()
        {
            if (!TarjetaAbierta) return;
            tarjeta.SetActive(false);
            SoltarTarjeta();
            ActualizarEtiqueta();
        }

        private void SoltarTarjeta()
        {
            PanelInspeccion.Instance?.QuitarCapa(this);
            FosforoManager.Instance?.ReanudarQuemado(this);
        }

        internal void EncimaDeZona(ZonaCajon zona, bool encima)
        {
            if (encima) zonaEncima = zona;
            else if (zonaEncima == zona) zonaEncima = null;
            ActualizarEtiqueta();
        }

        // ---------- Caja en primer plano ----------

        private void AbrirVistaCaja()
        {
            if (vistaCaja.Visible) return;
            zonaFosforos.gameObject.SetActive(false); // está en la mano
            // Y tampoco se ve pintada en el cajón: antes había dos cajas a la vez (2026-11-17).
            if (imagenVeladorAbierto != null && spriteVeladorSinCaja != null && imagenVeladorAbierto.sprite != spriteVeladorSinCaja)
            {
                spriteVeladorConCaja = imagenVeladorAbierto.sprite;
                imagenVeladorAbierto.sprite = spriteVeladorSinCaja;
            }
            vistaCaja.Mostrar(tintePuerta, FosforoManager.Instance != null ? FosforoManager.Instance.FosforosRestantes : 4);
            Sonar(sonidoObjeto);
            Decir(textoTomarFosforos);
            ActualizarEtiqueta();
        }

        // Se abrió la caja: recién ahí la puerta se cierra de golpe.
        private void AlAbrirCaja()
        {
            if (fase != Fase.PuertaAbierta) return;
            StartCoroutine(TomarFosforos(enLaMano: true));
        }

        private void AlCerrarVistaCaja(bool abierta)
        {
            // Sin abrir: la caja vuelve al cajón y todo sigue como antes.
            if (!abierta && fase == Fase.PuertaAbierta)
            {
                zonaFosforos.gameObject.SetActive(true);
                if (imagenVeladorAbierto != null && spriteVeladorConCaja != null)
                    imagenVeladorAbierto.sprite = spriteVeladorConCaja;
            }

            if (notaPendiente) MostrarNota();
            ActualizarEtiqueta();
        }

        /// <summary>Se tomó la caja: el dibujo del velador pasa a la versión sin la caja pintada.</summary>
        private void QuitarCajaDelCajon()
        {
            if (spriteVeladorSinCaja != null && imagenVeladorAbierto != null)
                imagenVeladorAbierto.sprite = spriteVeladorSinCaja;
        }

        private IEnumerator TomarFosforos(bool enLaMano = false)
        {
            fase = Fase.Oscuro;
            QuitarCajaDelCajon();
            if (!enLaMano)
            {
                Sonar(sonidoTomarFosforos);
                Decir(textoTomarFosforos);
                StartCoroutine(Levantar(zonaFosforos));
            }

            yield return EsperarSinPausa(enLaMano ? 0.15f : esperaAntesDelPortazo);

            // El portazo: se va la luz de afuera y el cajón queda casi a oscuras.
            Sonar(sonidoPortazo);
            Sacudir(sacudidaPortazo);
            vistaCaja?.Sacudir(sacudidaPortazo);
            vistaCaja?.CambiarTinte(tinteOscuro, duracionApagarLuz);
            Decir(textoPortazo);
            StartCoroutine(Animar(duracionApagarLuz, p =>
            {
                if (luzPuerta != null) luzPuerta.intensity = Mathf.Lerp(intensidadBasePuerta, 0f, p);
                luzPuertaOverlay.color = new Color(1f, 1f, 1f, 1f - p);
                FondoAlfa(Mathf.Lerp(fondoConPuertaAbierta, fondoAOscuras, p));
            }));
            CambiarTinte(tinteOscuro, duracionApagarLuz);

            yield return EsperarSinPausa(duracionApagarLuz);
            if (luzPuerta != null) luzPuerta.gameObject.SetActive(false);

            OnPuertaCerrada?.Invoke();

            // Recién ahora los fósforos son del jugador: aparece el contador y el tutorial
            // muestra "Pulsa E". Si se recogieran antes, se podría prender uno con la puerta abierta.
            if (fosforosRecogibles != null) fosforosRecogibles.Recoger();
            FosforoManager.Instance?.HabilitarEncendido(true);
        }

        // ---------- Fósforo ----------

        private void AlEncenderFosforo()
        {
            if (!construido) return;

            CambiarTinte(tinteFosforo, 0.35f);
            StartCoroutine(Animar(0.35f, p => brillo.color = new Color(1f, 1f, 1f, 0.55f * p)));

            // Prender con la caja en la mano guarda la caja y vuelve al cuarto en el acto:
            // se cierran la caja y el cajón, y el fósforo sale de la cajita de arriba a la
            // izquierda (InventarioFosforo), que se ve desde ese momento (pedido de David,
            // 2026-11-17).
            bool conLaCaja = vistaCaja != null && vistaCaja.Visible;
            bool primerFosforo = fase == Fase.Oscuro;

            if (primerFosforo)
            {
                // Primer fósforo: con luz se ve la nota que estaba debajo de la caja.
                // Si todavía se está mirando la caja, aparece al volver al cajón.
                fase = Fase.Iluminado;
                if (botonVolverATutorial != null) botonVolverATutorial.SetActive(false);
                notaPendiente = hayNota;
                if (hayNota && !conLaCaja) MostrarNota();
                StartCoroutine(Animar(0.8f, AlfaHudOculto));

                if (PanelInspeccion.Instance != null)
                    PanelInspeccion.Instance.CierreBloqueado = false;
                ActualizarEtiqueta();
            }

            // Con nota pendiente se vuelve al cajón para verla; si no, al cuarto.
            if ((conLaCaja || primerFosforo) && !notaPendiente)
            {
                VolverAlCuarto();
                return;
            }

            if (conLaCaja)
            {
                vistaCaja.CambiarTinte(tinteFosforo, 0.35f);
                vistaCaja.Halo(true);
                vistaCaja.SacarFosforo(FosforoManager.Instance != null ? FosforoManager.Instance.FosforosRestantes : 0);
            }
        }

        private void VolverAlCuarto()
        {
            if (vistaCaja != null && vistaCaja.Visible) vistaCaja.CerrarSinAnimar();
            if (PanelAbierto && PanelInspeccion.Instance != null) PanelInspeccion.Instance.Cerrar();
        }

        private void MostrarNota()
        {
            notaPendiente = false;
            zonaNota.gameObject.SetActive(true);
            StartCoroutine(Pop(zonaNota.transform));
            Sonar(sonidoRevelarNota);
            Decir(textoNotaAparece);
        }

        private void AlApagarFosforo()
        {
            if (!construido) return;

            if (vistaCaja != null)
            {
                vistaCaja.CambiarTinte(tinteOscuro, 0.3f);
                vistaCaja.Halo(false);
            }

            CambiarTinte(tinteOscuro, 0.3f);
            brillo.color = new Color(1f, 1f, 1f, 0f);

            // Igual que el armario: sin luz no se sigue mirando el cajón.
            if (fase == Fase.Iluminado && PanelAbierto && PanelInspeccion.Instance != null)
                PanelInspeccion.Instance.Cerrar();
        }

        private void AlCerrarseUnPrimerPlano()
        {
            if (vistaCaja != null && vistaCaja.Visible && panel != null && !panel.activeSelf)
                vistaCaja.CerrarSinAnimar();

            if (tarjeta != null && panel != null && !panel.activeSelf && tarjeta.activeSelf)
            {
                tarjeta.SetActive(false);
                SoltarTarjeta();
            }

            if (panel != null && !panel.activeSelf && nino != null)
                nino.enabled = true;

            if (panel != null && !panel.activeSelf && fase == Fase.PuertaAbierta && !string.IsNullOrEmpty(textoCerrarSinFosforos))
            {
                var cartel = CartelNarrativa.Instancia;
                if (cartel != null)
                {
                    cartel.Mostrar(this, textoCerrarSinFosforos, fuente, 3f);
                    cartel.SoltarHover(this);
                }
            }
        }

        // ---------- Mostrar ----------

        private void Mostrar()
        {
            if (PanelInspeccion.Instance != null)
                PanelInspeccion.Instance.Mostrar(panel, origenZoom);
            else
                panel.SetActive(true);

            // Mientras se mira el cajón, el niño no camina por el cuarto de fondo.
            if (nino != null) nino.enabled = false;

            grupoPanel.alpha = 0f;
            StartCoroutine(AparecerCuandoSeMuestre());
            ActualizarEtiqueta();
        }

        // El panel recién se activa cuando la cámara termina de acercarse al velador.
        private IEnumerator AparecerCuandoSeMuestre()
        {
            for (float t = 0f; !panel.activeInHierarchy && t < 2f; t += Time.unscaledDeltaTime)
                yield return null;

            yield return Animar(0.3f, p =>
            {
                grupoPanel.alpha = p;
                if (!Acostando) interior.localScale = escalaInterior * Mathf.Lerp(0.92f, 1f, p);
            });
        }

        // ---------- Construcción ----------

        private void Construir()
        {
            if (construido) return;
            construido = true;

            audioFuente = gameObject.AddComponent<AudioSource>();
            audioFuente.playOnAwake = false;
            audioFuente.spatialBlend = 0f;

            Transform padre = contenedorUI != null ? contenedorUI : transform;

            panel = new GameObject("PanelCajonPrimerPlano", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            panel.transform.SetParent(padre, false);
            Estirar((RectTransform)panel.transform);
            if (insertarDespuesDe != null && insertarDespuesDe.parent == padre)
                panel.transform.SetSiblingIndex(insertarDespuesDe.GetSiblingIndex() + 1);
            grupoPanel = panel.GetComponent<CanvasGroup>();
            fondoOscuro = panel.GetComponent<Image>();
            FondoAlfa(fondoAOscuras);
            var botonFondo = panel.GetComponent<Button>();
            botonFondo.transition = Selectable.Transition.None;
            botonFondo.onClick.AddListener(() => PanelInspeccion.Instance?.Cerrar());

            // El cajón. El Button vacío evita que un click sobre el dibujo llegue al fondo y lo cierre.
            if (UsaCuarto)
            {
                // En el cuarto: el panel de la pantalla queda solo con los textos y las
                // tarjetas; el velador se abre en su lugar y el cajón lleva los objetos.
                fondoOscuro.raycastTarget = false;
                interior = ConstruirEnCuarto();
            }
            else
            {
                interior = NuevoRect("CajonInterior", panel.transform, posicionCajon, tamanoCajon);
            }
            posicionBaseInterior = interior.anchoredPosition;
            escalaInterior = interior.localScale;
            imagenInterior = interior.gameObject.AddComponent<Image>();
            imagenInterior.sprite = UsaCuarto ? null : fondoCajon;
            if (UsaCuarto) imagenInterior.color = new Color(0f, 0f, 0f, 0f); // solo para que un clic en el cajón no cierre
            else if (fondoCajon == null) imagenInterior.color = new Color(0.25f, 0.23f, 0.21f, 1f);
            var botonInterior = interior.gameObject.AddComponent<Button>();
            botonInterior.transition = Selectable.Transition.None;

            // La nota va antes que los fósforos: queda debajo y aparece cuando se los lleva.
            zonaNota = NuevaZona(nombreNota, spriteNota, posicionNota, tamanoNota, rotacionNota);
            zonaNota.gameObject.SetActive(false);

            zonasElementos = new ZonaCajon[elementos != null ? elementos.Length : 0];
            clicksElementos = new int[zonasElementos.Length];
            for (int i = 0; i < zonasElementos.Length; i++)
            {
                ElementoCajon e = elementos[i];
                zonasElementos[i] = NuevaZona(e.nombre, e.sprite, e.posicion, e.tamano, e.rotacion);
            }

            // El collar de la abuela, a un costado: recogerlo es opcional.
            var cuarzo = FindFirstObjectByType<CollarCuarzo>();
            var dibujoCollar = Resources.Load<Sprite>("Cuco/collar");
            if (cuarzo != null && dibujoCollar != null && !cuarzo.Puesto)
                zonaCollar = NuevaZona(NombreCollar, dibujoCollar, new Vector2(330f, 40f), new Vector2(440f, 450f), -8f);

            zonaFosforos = NuevaZona(nombreFosforos, fosforosYaDibujados ? null : spriteFosforos, posicionFosforos, tamanoFosforos, rotacionFosforos, fosforosYaDibujados);

            // Luz fría que entra desde la puerta (a la izquierda) y se pierde hacia la derecha.
            luzPuertaOverlay = NuevaImagen("LuzDeLaPuerta", interior, Vector2.zero, tamanoCajon * 1.15f, CrearDegradeHorizontal());
            luzPuertaOverlay.raycastTarget = false;
            if (UsaCuarto) luzPuertaOverlay.gameObject.SetActive(false); // en el cuarto alumbra la luz de verdad

            // Halo cálido del fósforo.
            brillo = NuevaImagen("BrilloFosforo", interior, new Vector2(0f, 30f), tamanoCajon * 1.3f, brilloFosforo);
            brillo.raycastTarget = false;
            brillo.color = new Color(1f, 1f, 1f, 0f);
            if (UsaCuarto) brillo.gameObject.SetActive(false);

            // Arriba: abajo va la franja de subtítulos (2026-11-17).
            textoEtiqueta = NuevoTexto("EtiquetaCajon", panel.transform, new Vector2(0f, 480f), new Vector2(1500f, 44f), 32f, FontStyles.Italic);
            textoEtiqueta.color = ArteUI.TextoClaro;
            UIRuntime.Legible(textoEtiqueta);

            // El cajón se presenta como una tarjeta de Historia: con su borde blanco de tiza.
            if (cajonConMarco && !UsaCuarto)
            {
                marcoCajon = NuevaImagen("MarcoTarjeta", interior, Vector2.zero, tamanoCajon + new Vector2(30f, 30f), SpriteMarco());
                marcoCajon.type = Image.Type.Sliced;
                marcoCajon.raycastTarget = false;
            }

            ConstruirTarjeta();

            if (cajaEnPrimerPlano && caja != null && caja.frente != null)
                vistaCaja = VistaCajaFosforos.Crear(panel.transform, caja, fuente, audioFuente,
                    AlAbrirCaja, AlCerrarVistaCaja, () => fase == Fase.PuertaAbierta);

            panel.SetActive(false);
        }

        private void FondoAlfa(float alfa)
        {
            if (fondoOscuro != null) fondoOscuro.color = new Color(0f, 0f, 0f, UsaCuarto ? 0f : alfa);
        }

        /// <summary>
        /// Arma el velador abierto encima del velador del cuarto y devuelve el interior del
        /// cajón (en el mismo tamaño de diseño que la vista vieja, achatado por la perspectiva).
        /// </summary>
        private RectTransform ConstruirEnCuarto()
        {
            RectTransform enCuarto = RectSobre("VeladorEnCuarto", veladorCerrado.rectTransform, contenedorMundo);
            enCuarto.SetAsLastSibling();
            CapaEncimaEnCuarto(enCuarto.gameObject);
            Vector2 tam = enCuarto.sizeDelta;

            // Clic afuera del velador: se vuelve al cuarto (si el inicio ya lo permite).
            var afuera = NuevaImagen("TocarAfueraCierra", enCuarto, Vector2.zero, new Vector2(40000f, 40000f), null);
            afuera.color = new Color(0f, 0f, 0f, 0f);
            BotonPlano(afuera.gameObject, () => PanelInspeccion.Instance?.Cerrar());

            var abierto = NuevaImagen("VeladorAbierto", enCuarto, Vector2.zero, tam, spriteVeladorAbierto != null ? spriteVeladorAbierto : veladorCerrado.sprite);
            imagenVeladorAbierto = abierto;
            // El velador cerrado puede ser transparente (el mueble ya está dibujado en la
            // pared); el abierto se ve siempre.
            Color c = veladorCerrado.color;
            abierto.color = new Color(c.r, c.g, c.b, 1f);
            BotonPlano(abierto.gameObject, null); // un clic en el mueble no cierra
            SpriteIluminado.Agregar(abierto, 4, 1f, materialIluminado);

            // Del dibujo (píxeles, y hacia abajo) al rectángulo del velador.
            Vector2 dibujo = spriteVeladorAbierto != null ? spriteVeladorAbierto.rect.size : new Vector2(626f, 626f);
            // Unity puede achicar la textura (Max Size 2048): las medidas se pasan a su tamaño real.
            Vector2 aEscala = tamanoOriginalDibujo.x > 0f && tamanoOriginalDibujo.y > 0f
                ? new Vector2(dibujo.x / tamanoOriginalDibujo.x, dibujo.y / tamanoOriginalDibujo.y)
                : Vector2.one;
            Vector2 centroPx = Vector2.Scale(centroCajonEnDibujo, aEscala);
            Vector2 tamanoPx = Vector2.Scale(tamanoCajonEnDibujo, aEscala);
            Vector2 centro = new Vector2(
                (centroPx.x / dibujo.x - 0.5f) * tam.x,
                (0.5f - centroPx.y / dibujo.y) * tam.y);
            Vector2 tamCajon = new Vector2(tamanoPx.x / dibujo.x * tam.x, tamanoPx.y / dibujo.y * tam.y);

            RectTransform cajon;
            RectTransform foco;
            if (Acostando)
            {
                // Cajón inclinado: los objetos se acuestan sobre su piso (ver NuevaZona).
                tamanoDibujo = dibujo;
                tamanoEnCuarto = tam;
                var bordePx = new Vector2[bordeCajonEnDibujo.Length];
                for (int i = 0; i < bordePx.Length; i++) bordePx[i] = Vector2.Scale(bordeCajonEnDibujo[i], aEscala);
                plano = PlanoInclinado.Desde(bordeCajonEnDiseno, bordePx);
                cajon = NuevoRect("CajonInterior", enCuarto, Vector2.zero, tam);

                // La cámara apunta al centro del piso del cajón.
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
                foreach (var p in bordeCajonEnDiseno)
                {
                    Vector2 q = DisenoACuarto(p);
                    min = Vector2.Min(min, q); max = Vector2.Max(max, q);
                }
                foco = NuevoRect("PisoCajon", enCuarto, (min + max) * 0.5f, max - min);
            }
            else
            {
                cajon = NuevoRect("CajonInterior", enCuarto, centro, tamanoCajon);
                cajon.localScale = new Vector3(tamCajon.x / tamanoCajon.x, tamCajon.y / tamanoCajon.y, 1f);
                foco = cajon;
            }

            var vista = panel.AddComponent<VistaEnCuarto>();
            vista.Configurar(enCuarto.gameObject, foco, zoomCajon, veladorCerrado);
            vista.Luz = luzVista;
            return cajon;
        }

        private Sprite SpriteMarco() => marcoTarjeta != null ? marcoTarjeta : MarcoDibujado.Obtener(128, 7f, 6f, 1f);

        private void ConstruirTarjeta()
        {
            tarjeta = new GameObject("TarjetaObjeto", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            tarjeta.transform.SetParent(panel.transform, false);
            Estirar((RectTransform)tarjeta.transform);
            grupoTarjeta = tarjeta.GetComponent<CanvasGroup>();
            tarjeta.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            var botonFondo = tarjeta.GetComponent<Button>();
            botonFondo.transition = Selectable.Transition.None;
            botonFondo.onClick.AddListener(CerrarTarjeta); // click afuera de la tarjeta: la cierra

            rectTarjeta = NuevoRect("Tarjeta", tarjeta.transform, posicionTarjeta, tamanoTarjeta);
            fondoTarjeta = rectTarjeta.gameObject.AddComponent<Image>();
            var botonTarjeta = rectTarjeta.gameObject.AddComponent<Button>();
            botonTarjeta.transition = Selectable.Transition.None;
            botonTarjeta.onClick.AddListener(AvanzarTarjeta);

            objetoTarjeta = NuevaImagen("Dibujo", rectTarjeta, new Vector2(0f, -10f), tamanoTarjeta * 0.7f, null);
            objetoTarjeta.preserveAspect = true;
            objetoTarjeta.raycastTarget = false;

            ilustracionTarjeta = NuevaImagen("Ilustracion", rectTarjeta, Vector2.zero, tamanoTarjeta, null);
            ilustracionTarjeta.preserveAspect = true;
            ilustracionTarjeta.raycastTarget = false;

            bordeTarjeta = NuevaImagen("Borde", rectTarjeta, Vector2.zero, tamanoTarjeta + new Vector2(14f, 14f), SpriteMarco());
            bordeTarjeta.type = Image.Type.Sliced;
            bordeTarjeta.raycastTarget = false;

            nombreTarjeta = NuevoTexto("Nombre", rectTarjeta, new Vector2(0f, tamanoTarjeta.y * 0.5f - 40f), new Vector2(tamanoTarjeta.x - 60f, 50f), 30f, FontStyles.Italic);
            nombreTarjeta.color = new Color(1f, 1f, 1f, 0.75f);

            textoTarjeta = NuevoTexto("TextoTarjeta", tarjeta.transform,
                new Vector2(0f, posicionTarjeta.y - tamanoTarjeta.y * 0.5f - 100f), new Vector2(1500f, 140f), 42f, FontStyles.Normal);

            Image siguiente = NuevaImagen("BotonSiguiente", tarjeta.transform, new Vector2(800f, -420f), new Vector2(130f, 110f), spriteSiguiente);
            siguiente.preserveAspect = true;
            if (spriteSiguiente == null)
            {
                siguiente.color = new Color(0f, 0f, 0f, 0f);
                NuevoTexto("Flecha", siguiente.transform, Vector2.zero, new Vector2(130f, 110f), 80f, FontStyles.Normal).text = ">";
            }
            var botonSiguiente = siguiente.gameObject.AddComponent<Button>();
            botonSiguiente.onClick.AddListener(AvanzarTarjeta);

            tarjeta.SetActive(false);
        }

        private ZonaCajon NuevaZona(string nombre, Sprite sprite, Vector2 posicion, Vector2 tamano, float rotacion, bool invisible = false)
        {
            Image img = NuevaImagen(string.IsNullOrEmpty(nombre) ? "Objeto" : nombre, interior, posicion, tamano, sprite);
            img.preserveAspect = true;
            img.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotacion);
            if (Acostando) Acostar(img.rectTransform, sprite, posicion, ref tamano);
            if (Acostando) img.preserveAspect = false;

            // Sin dibujo todavía: un papel gris con borde blanco (sirve para la foto y la estampita).
            Image borde = null;
            if (sprite == null && !invisible)
            {
                borde = NuevaImagen("Borde", img.transform, Vector2.zero, tamano, MarcoDibujado.Obtener(64, 4f, 3f, 1f));
                borde.type = Image.Type.Sliced;
                borde.raycastTarget = false;
            }

            if (UsaCuarto && !invisible)
            {
                SpriteIluminado.Agregar(img, 5, 2f, materialIluminado);
                if (borde != null) SpriteIluminado.Agregar(borde, 5, 2.5f, materialIluminado);
            }

            var zona = img.gameObject.AddComponent<ZonaCajon>();
            zona.Invisible = invisible;
            zona.Iniciar(this, nombre, img, borde);
            return zona;
        }

        /// <summary>
        /// Pone un objeto acostado sobre el piso del cajón inclinado: su posición de diseño
        /// pasa al dibujo del velador con perspectiva y el tamaño se achica hacia el fondo
        /// y se aplasta como el piso. 'tamano' vuelve con el tamaño final.
        /// </summary>
        private void Acostar(RectTransform rt, Sprite sprite, Vector2 posicion, ref Vector2 tamano)
        {
            Vector2 t = tamano;
            if (sprite != null && sprite.rect.height > 0f)
            {
                float asp = sprite.rect.width / sprite.rect.height;
                t = t.x / t.y > asp ? new Vector2(t.y * asp, t.y) : new Vector2(t.x, t.x / asp);
            }
            Vector2 mx = new Vector2(t.x * 0.5f, 0f), my = new Vector2(0f, t.y * 0.5f);
            float ancho = (DisenoACuarto(posicion + mx) - DisenoACuarto(posicion - mx)).magnitude;
            float alto = (DisenoACuarto(posicion + my) - DisenoACuarto(posicion - my)).magnitude;
            rt.anchoredPosition = DisenoACuarto(posicion);
            tamano = new Vector2(ancho, alto);
            rt.sizeDelta = tamano;
        }

        private TextMeshProUGUI NuevoTexto(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, float tamanoFuente, FontStyles estilo)
            => UIRuntime.NuevoTexto(nombre, padre, posicion, tamano, tamanoFuente, estilo, fuente);

        private static Sprite CrearDegradeHorizontal()
        {
            const int ancho = 256;
            var tex = new Texture2D(ancho, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < ancho; x++)
            {
                float t = x / (ancho - 1f);
                float a = Mathf.Pow(1f - t, 1.8f) * 0.42f; // fuerte junto a la puerta, se pierde hacia adentro
                tex.SetPixel(x, 0, new Color(0.85f, 0.9f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, ancho, 1), new Vector2(0.5f, 0.5f));
        }

        // ---------- Tinte ----------

        private void PonerTinte(Color c)
        {
            // En el cuarto la luz de verdad oscurece y alumbra: el color queda fijo.
            tinteActual = UsaCuarto ? tinteEnCuarto : c;
            AplicarTinte();
        }

        private void CambiarTinte(Color destino, float duracion)
        {
            if (rutinaTinte != null) StopCoroutine(rutinaTinte);
            Color desde = tinteActual;
            rutinaTinte = StartCoroutine(Animar(duracion, p => PonerTinte(Color.Lerp(desde, destino, p))));
        }

        private void AplicarTinte()
        {
            if (imagenInterior != null && fondoCajon != null && !UsaCuarto) imagenInterior.color = tinteActual;
            if (marcoCajon != null) marcoCajon.color = tinteActual;
            zonaFosforos?.AplicarTinte();
            zonaNota?.AplicarTinte();
            zonaCollar?.AplicarTinte();
            if (zonasElementos != null)
                foreach (var z in zonasElementos) z?.AplicarTinte();
        }

        // ---------- Texto ----------

        // Los pensamientos de Luis van a la franja de subtítulos de abajo, la misma que usa
        // todo el cuarto (2026-11-17): antes salían en un texto propio que quedaba debajo
        // del botón Inspeccionar de la caja y se tapaban.
        private void Decir(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var cartel = CartelNarrativa.Instancia;
            cartel.Mostrar(this, texto, fuente, Mathf.Clamp(texto.Length * 0.06f, 2.5f, 5f));
            cartel.SoltarHover(this);
        }

        private void ActualizarEtiqueta()
        {
            if (textoEtiqueta == null) return;

            if (zonaEncima != null && zonaEncima == zonaFosforos && !string.IsNullOrEmpty(verboFosforos))
                textoEtiqueta.text = verboFosforos;
            else if (zonaEncima != null && !string.IsNullOrEmpty(zonaEncima.Nombre))
                textoEtiqueta.text = zonaEncima.Nombre;
            else if (TarjetaAbierta || (vistaCaja != null && vistaCaja.Visible) ||
                     (PrimerPlanoObjeto.Instance != null && PrimerPlanoObjeto.Instance.Visible))
                textoEtiqueta.text = "";
            else
                textoEtiqueta.text = textoAyudaCerrar;
        }

        // ---------- Efectos ----------

        private void Sonar(AudioClip clip)
        {
            if (audioFuente != null && clip != null) audioFuente.PlayOneShot(clip);
        }

        private void Sacudir(float amplitud)
        {
            amplitud *= Preferencias.FactorSacudidas; // Opciones → Accesibilidad → Sacudidas (0 = ninguna).
            if (interior == null || amplitud <= 0f) return;
            if (rutinaSacudida != null) StopCoroutine(rutinaSacudida);
            rutinaSacudida = StartCoroutine(HacerSacudida(amplitud));
        }

        private IEnumerator HacerSacudida(float amplitud)
        {
            const float duracion = 0.3f;
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / duracion;
                interior.anchoredPosition = posicionBaseInterior + new Vector2(
                    Mathf.Sin(t * 30f * Mathf.PI * 2f) * amplitud * k,
                    Mathf.Cos(t * 39f * Mathf.PI * 2f) * amplitud * 0.5f * k);
                yield return null;
            }
            interior.anchoredPosition = posicionBaseInterior;
            rutinaSacudida = null;
        }

        private IEnumerator Levantar(ZonaCajon zona)
        {
            var rt = (RectTransform)zona.transform;
            Vector2 p0 = rt.anchoredPosition;
            zona.Bloquear();
            yield return Animar(0.35f, p =>
            {
                rt.anchoredPosition = p0 + new Vector2(0f, (Acostando ? rt.sizeDelta.y * 0.6f : 60f) * p);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.15f, p);
                zona.Imagen.color = new Color(zona.Imagen.color.r, zona.Imagen.color.g, zona.Imagen.color.b, 1f - p);
            });
            zona.gameObject.SetActive(false);
        }

        // Con CanvasGroup y no SetActive: lo oculto sigue escuchando sus eventos.
        private void AlfaHudOculto(float alfa)
        {
            if (ocultarHastaPrimerFosforo == null) return;
            foreach (var go in ocultarHastaPrimerFosforo)
            {
                if (go == null) continue;
                var grupo = go.GetComponent<CanvasGroup>();
                if (grupo == null) grupo = go.AddComponent<CanvasGroup>();
                grupo.alpha = alfa;
            }
        }

        // La música del menú (PersistentAudio) llegaba hasta acá; antes la cortaba la cinemática.
        private IEnumerator SilenciarMusicaDelMenu()
        {
            PersistentAudio musica = FindFirstObjectByType<PersistentAudio>();
            AudioSource src = musica != null ? musica.GetComponent<AudioSource>() : null;
            if (src == null) yield break;

            float v0 = src.volume;
            yield return Animar(1f, p => src.volume = Mathf.Lerp(v0, 0f, p));
            Destroy(musica.gameObject);
        }
    }

    /// <summary>
    /// Un objeto tocable dentro del cajón del inicio. Se crea en runtime desde InicioCuarto.
    /// Se ilumina un poco con el mouse encima y avisa los clicks a InicioCuarto.
    /// </summary>
    public class ZonaCajon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private InicioCuarto dueno;
        private bool encima;
        private bool bloqueada;

        private Image borde;

        // Resalte propio de las zonas invisibles (la caja de fósforos, pintada en el fondo): un borde
        // que brilla y late, el mismo del resto del cuarto. Medidas en unidades del Canvas del mundo.
        private RectTransform resalte;
        private Image imagenResalte;
        private static readonly Color ColorResalte = new Color(1f, 0.83f, 0.52f, 1f);
        private const float GrosorResalte = 16f;
        private const float MargenResalte = 8f;
        private const float VelocidadLatido = 4f;

        public string Nombre { get; private set; }
        public Image Imagen { get; private set; }

        /// <summary>Sin dibujo propio (ya está pintada en el fondo): solo recibe el mouse.</summary>
        internal bool Invisible { get; set; }

        internal void Iniciar(InicioCuarto inicio, string nombre, Image imagen, Image bordeSinDibujo)
        {
            dueno = inicio;
            Nombre = nombre;
            Imagen = imagen;
            borde = bordeSinDibujo;
            if (Invisible) CrearResalte();
            AplicarTinte();
        }

        private void CrearResalte()
        {
            var go = new GameObject("Resalte", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            resalte = (RectTransform)go.transform;
            resalte.anchorMin = resalte.anchorMax = resalte.pivot = new Vector2(0.5f, 0.5f);
            resalte.anchoredPosition = Vector2.zero;
            imagenResalte = go.GetComponent<Image>();
            imagenResalte.sprite = ResaltadorInteractuables.SpriteBorde();
            imagenResalte.type = Image.Type.Sliced;
            imagenResalte.fillCenter = false;
            imagenResalte.raycastTarget = false;
            go.SetActive(false);
        }

        private void OcultarResalte()
        {
            if (resalte != null && resalte.gameObject.activeSelf) resalte.gameObject.SetActive(false);
        }

        // Mientras el mouse está encima: el borde se ajusta al rectángulo de la zona y late.
        private void Update()
        {
            if (resalte == null) return;
            int modo = Preferencias.ResaltadoObjetos; // 0 apagado, 1 normal, 2 alto contraste
            if (!encima || bloqueada || modo == 0) { OcultarResalte(); return; }
            if (!resalte.gameObject.activeSelf) resalte.gameObject.SetActive(true);

            // Del Canvas del mundo a las unidades de esta zona (puede estar escalada por el cajón).
            var raiz = GetComponentInParent<Canvas>()?.rootCanvas;
            Vector3 escalaRaiz = raiz != null ? raiz.transform.lossyScale : Vector3.one;
            Vector3 escala = transform.lossyScale;
            float porX = Mathf.Abs(escala.x) > 0.0001f ? escalaRaiz.x / escala.x : 1f;
            float porY = Mathf.Abs(escala.y) > 0.0001f ? escalaRaiz.y / escala.y : 1f;

            float zoom = ResaltadorInteractuables.EscalaZoom();
            bool alto = modo == 2;
            float grosor = (alto ? GrosorResalte * 1.7f : GrosorResalte) * zoom;
            float separacion = (MargenResalte * zoom + grosor) * 2f;
            resalte.sizeDelta = ((RectTransform)transform).rect.size + new Vector2(separacion * porX, separacion * porY);
            imagenResalte.pixelsPerUnitMultiplier = ResaltadorInteractuables.BordeSprite / (grosor * porX);

            Color c = alto ? new Color(1f, 0.97f, 0.75f, 1f) : ColorResalte;
            float a = Mathf.Lerp(alto ? 0.85f : 0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * VelocidadLatido));
            imagenResalte.color = new Color(c.r, c.g, c.b, a);
        }

        internal void Bloquear()
        {
            bloqueada = true;
            Imagen.raycastTarget = false;
            OcultarResalte();
            if (encima) dueno.EncimaDeZona(this, false);
            encima = false;
        }

        internal void AplicarTinte()
        {
            if (Imagen == null || bloqueada) return;
            if (Invisible) { Imagen.color = new Color(1f, 1f, 1f, 0f); return; }
            Color c = dueno.Tinte;
            float f = encima ? 1.3f : 1f;
            // Sin dibujo, la zona es un papel gris: se tiñe igual para que no brille en la oscuridad.
            float baseGris = Imagen.sprite == null ? 0.62f : 1f;
            Imagen.color = new Color(Mathf.Min(1f, c.r * f * baseGris), Mathf.Min(1f, c.g * f * baseGris), Mathf.Min(1f, c.b * f * baseGris), 1f);
            if (borde != null)
                borde.color = new Color(Mathf.Min(1f, c.r * f), Mathf.Min(1f, c.g * f), Mathf.Min(1f, c.b * f), 1f);
        }

        private void OnDisable()
        {
            if (encima && dueno != null) dueno.EncimaDeZona(this, false);
            encima = false;
            OcultarResalte();
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (bloqueada) return;
            encima = true;
            transform.localScale = Vector3.one * 1.04f;
            AplicarTinte();
            dueno.EncimaDeZona(this, true);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (bloqueada) return;
            encima = false;
            transform.localScale = Vector3.one;
            AplicarTinte();
            dueno.EncimaDeZona(this, false);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!bloqueada) dueno.ClicEnZona(this);
        }
    }
}
