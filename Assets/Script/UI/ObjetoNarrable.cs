using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// Objeto del cuarto que Luis "comenta" (una foto, la tele, un cuadro...). Es una
    /// zona invisible (Image transparente) sobre el dibujo del fondo:
    ///   - Al pasar el mouse se ilumina su borde (ResaltadorInteractuables, el mismo para
    ///     todo lo que se puede tocar) y aparece el mensaje en la parte de abajo.
    ///   - Al hacer click la cámara se acerca al objeto en su lugar (AcercamientoObjeto,
    ///     2026-10-30, la misma transición que el joyero): clic en el objeto para leer el
    ///     mensaje y sus textos, y "Voltear" para darle la vuelta. Sin música.
    ///   - Sin dibujo de frente (la tele): como antes, el mensaje en el cartel, y la
    ///     narración solo si tiene una asignada.
    /// Misma regla que el resto del juego: sin fósforo encendido no se ve ni se oye nada.
    /// El cartel de abajo y la fuente de audio son compartidos por todos los objetos
    /// (se arman solos en runtime), así nunca suenan dos narraciones a la vez.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ObjetoNarrable : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("Mensaje")]
        [SerializeField, TextArea(2, 4)] private string mensaje;
        [Tooltip("Narración del mensaje. Suena solo en el primer click.")]
        [SerializeField] private AudioClip narracion;
        [SerializeField, Range(0f, 1f)] private float volumen = 1f;
        [Tooltip("Fuente del cartel de abajo. Vacía = la fuente por defecto de TextMeshPro.")]
        [SerializeField] private TMP_FontAsset fuente;
        [Tooltip("Segundos que el mensaje sigue en pantalla tras el click aunque el mouse se vaya (si la narración dura más, espera a que termine).")]
        [SerializeField] private float segundosMensajeTrasClick = 3f;

        [Header("Dibujo en el cuarto")]
        [Tooltip("Marcado: la Image de este objeto se ve de verdad sobre el fondo (con la luz del cuarto), en vez de ser una zona invisible. Usa el sprite de la Image. Sirve para objetos nuevos dibujados aparte, como el retrato.")]
        [SerializeField] private bool mostrarDibujoEnCuarto;

        [Header("Primer plano")]
        [Tooltip("Desmarcado: el click solo muestra el mensaje (la tele, que tiene su susto).")]
        [SerializeField] private bool primerPlano = true;
        [SerializeField] private string nombre;
        [Tooltip("El objeto en la mano (recorte aclarado del fondo). Vacío = sin primer plano.")]
        [SerializeField] private Sprite frente;
        [Tooltip("El otro lado. Vacío = no se da vuelta.")]
        [SerializeField] private Sprite reverso;
        [Tooltip("Lo que se lee con los clics siguientes en el objeto, después del mensaje.")]
        [SerializeField, TextArea(1, 3)] private string[] textosExtra;

        [Header("Contorno (en desuso: ahora lo dibuja ResaltadorInteractuables)")]
        [Tooltip("Marcado: además dibuja su contorno propio de 4 barras.")]
        [SerializeField] private bool contornoPropio;
        [SerializeField] private Color colorContorno = new Color(1f, 0.78f, 0.45f, 0.9f);
        [SerializeField] private float grosorContorno = 3f;
        [Tooltip("Separación entre el borde de la zona y el contorno.")]
        [SerializeField] private float margenContorno = 4f;

        private bool narrado;
        private bool encima;
        private CanvasGroup contorno;
        private Coroutine fadeContorno;

        private void Awake()
        {
            Image zona = GetComponent<Image>();
            if (mostrarDibujoEnCuarto && zona.sprite != null)
            {
                // El objeto es un dibujo propio: se ve sobre el fondo y recibe la luz como el resto.
                zona.color = Color.white;
                zona.preserveAspect = true;
                SpriteIluminado.Agregar(zona, 0, 1.5f);
            }
            else
            {
                zona.color = new Color(1f, 1f, 1f, 0f);   // invisible, pero sigue recibiendo el mouse
            }
            if (contornoPropio) contorno = CrearContorno();
        }

        private void OnDisable()
        {
            encima = false;
            fadeContorno = null;
            if (contorno != null) contorno.alpha = 0f;
        }

        private void Update()
        {
            // Si el fósforo se apaga (o se pausa, o se gana/pierde) con el mouse encima, se esconde todo.
            if (encima && !PuedeInteractuar())
                Salir();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!PuedeInteractuar()) return;

            encima = true;
            FundirContorno(1f);
            CartelNarrativa.Instancia.Mostrar(this, mensaje, fuente, 0f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (encima) Salir();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!PuedeInteractuar()) return;

            var pp = PrimerPlanoObjeto.Instance;
            if (primerPlano && frente != null && pp != null)
            {
                if (pp.Visible) return;
                Salir();
                var textos = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrEmpty(mensaje)) textos.Add(mensaje);
                if (textosExtra != null) textos.AddRange(textosExtra);
                var datos = new PrimerPlanoObjeto.Datos
                {
                    nombre = nombre,
                    frente = frente,
                    reverso = reverso,
                    textos = textos.ToArray(),
                };
                // Como el joyero: la cámara se acerca al objeto en su lugar (2026-10-30).
                // Si no se puede (sin cámara, o no está en el cuarto), la ventana de siempre.
                var acercamiento = AcercamientoObjeto.Instance;
                if (acercamiento != null && acercamiento.Mostrar(datos, transform as RectTransform)) return;
                pp.Mostrar(datos);
                return;
            }

            AudioClip clip = narrado ? null : narracion;
            narrado = true;

            float duracion = Mathf.Max(segundosMensajeTrasClick, clip != null ? clip.length + 0.5f : 0f);
            CartelNarrativa.Instancia.Mostrar(this, mensaje, fuente, duracion);
            if (clip != null)
                CartelNarrativa.Instancia.Narrar(clip, volumen);

            // Latido del contorno para confirmar el click.
            if (contorno != null)
                StartCoroutine(LatidoContorno());
        }

        private void Salir()
        {
            encima = false;
            FundirContorno(0f);
            CartelNarrativa.Instancia.SoltarHover(this);
        }

        private static bool PuedeInteractuar()
        {
            if (Time.timeScale == 0f) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return false;
            if (PanelInspeccion.Instance != null && (PanelInspeccion.Instance.EstaAbierto || PanelInspeccion.Instance.HayCapaAbierta)) return false;
            return FosforoManager.Instance == null || FosforoManager.Instance.PuedeInteractuar();
        }

        // Cuatro barras finas alrededor de la zona, agrupadas en un CanvasGroup para el fade.
        private CanvasGroup CrearContorno()
        {
            var go = new GameObject("Contorno", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-margenContorno, -margenContorno);
            rect.offsetMax = new Vector2(margenContorno, margenContorno);

            var grupo = go.GetComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            CrearBarra(rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -grosorContorno), Vector2.zero);   // arriba
            CrearBarra(rect, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, grosorContorno));    // abajo
            CrearBarra(rect, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(grosorContorno, 0f));    // izquierda
            CrearBarra(rect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-grosorContorno, 0f), Vector2.zero);   // derecha
            return grupo;
        }

        private void CrearBarra(RectTransform padre, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject("Barra", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(padre, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var imagen = go.GetComponent<Image>();
            imagen.color = colorContorno;
            imagen.raycastTarget = false;
        }

        private void FundirContorno(float destino)
        {
            if (contorno == null || !isActiveAndEnabled) return;
            if (fadeContorno != null) StopCoroutine(fadeContorno);
            fadeContorno = StartCoroutine(Fundir(destino));
        }

        private IEnumerator Fundir(float destino)
        {
            const float duracion = 0.15f;
            float inicio = contorno.alpha;
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                contorno.alpha = Mathf.Lerp(inicio, destino, t / duracion);
                yield return null;
            }
            contorno.alpha = destino;
            fadeContorno = null;
        }

        private IEnumerator LatidoContorno()
        {
            const float duracion = 0.25f;
            Transform t0 = contorno.transform;
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(t / duracion * Mathf.PI);
                t0.localScale = Vector3.one * (1f + 0.04f * k);
                yield return null;
            }
            t0.localScale = Vector3.one;
        }
    }

    /// <summary>
    /// Cartel de texto en la parte de abajo de la pantalla + fuente de audio de las
    /// narraciones. Lo comparten todos los ObjetoNarrable; se crea solo la primera vez
    /// que alguien lo pide y muere con la escena.
    /// </summary>
    public class CartelNarrativa : MonoBehaviour
    {
        private static CartelNarrativa instancia;

        public static CartelNarrativa Instancia
        {
            get
            {
                if (instancia == null)
                    instancia = new GameObject("CartelNarrativa").AddComponent<CartelNarrativa>();
                return instancia;
            }
        }

        private CanvasGroup grupo;
        private TextMeshProUGUI texto;
        private AudioSource fuenteAudio;
        private Object dueno;
        private float visibleHasta;     // tiempo (sin escala) hasta el que se mantiene tras un click
        private bool hoverActivo;
        private bool pausadoPorTiempo;

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            var escalador = gameObject.AddComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;

            grupo = gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            // Diseño del equipo (2026-11-17): una banda que se oscurece hacia abajo y el
            // texto centrado, de 967 px de ancho.
            var franja = new GameObject("Franja", typeof(RectTransform), typeof(Image));
            var rf = (RectTransform)franja.transform;
            rf.SetParent(transform, false);
            rf.anchorMin = new Vector2(0f, 0f);
            rf.anchorMax = new Vector2(1f, 0f);
            rf.pivot = new Vector2(0.5f, 0f);
            rf.anchoredPosition = Vector2.zero;
            rf.sizeDelta = new Vector2(0f, AltoFranja);
            var imagenFranja = franja.GetComponent<Image>();
            imagenFranja.sprite = ArteUI.Degradado();
            imagenFranja.color = new Color(1f, 1f, 1f, 0.85f);
            imagenFranja.raycastTarget = false;

            var goTexto = new GameObject("Texto", typeof(RectTransform));
            var rt = (RectTransform)goTexto.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, 1080f - DesdeArriba);
            rt.sizeDelta = new Vector2(AnchoTexto, 130f);
            texto = goTexto.AddComponent<TextMeshProUGUI>();
            texto.alignment = TextAlignmentOptions.Top;
            texto.fontSize = 44f;
            // Si el mensaje es largo, se achica en vez de salirse.
            texto.enableAutoSizing = true;
            texto.fontSizeMin = 28f;
            texto.fontSizeMax = 44f;
            texto.overflowMode = TextOverflowModes.Truncate;
            texto.fontStyle = FontStyles.Normal;
            texto.color = ArteUI.TextoClaro;
            texto.textWrappingMode = TextWrappingModes.Normal;
            texto.raycastTarget = false;
            ArteUI.Sombra(texto);

            fuenteAudio = gameObject.AddComponent<AudioSource>();
            fuenteAudio.playOnAwake = false;
            fuenteAudio.spatialBlend = 0f;
        }

        // Medidas del diseño, en píxeles de 1920 x 1080.
        private const float AnchoTexto = 967f;
        // El diseño decía 829, pero ahí el texto caía sobre las piernas de Luis (29/12).
        private const float DesdeArriba = 940f;
        private const float AltoFranja = 300f;

        private void OnDestroy()
        {
            if (instancia == this) instancia = null;
        }

        private void Update()
        {
            // Con el juego en pausa (timeScale 0) la narración espera, igual que la Presencia.
            bool pausado = Time.timeScale == 0f;
            if (pausado != pausadoPorTiempo)
            {
                pausadoPorTiempo = pausado;
                if (pausado) fuenteAudio.Pause();
                else fuenteAudio.UnPause();
            }

            // Con la tarjeta de un objeto abierta no se escribe encima de su texto, y lo que
            // llegue mientras tanto espera en la fila.
            bool tarjetaAbierta = TarjetaAbierta;

            // Terminó el mensaje de turno: pasa el siguiente de la fila.
            if (!pausado && !tarjetaAbierta && fila.Count > 0 && !hoverActivo && Time.unscaledTime >= visibleHasta)
            {
                Pendiente p = fila[0];
                fila.RemoveAt(0);
                if (p.quien != null) MostrarYa(p.quien, p.mensaje, p.fuente, p.segundos);
                hoverActivo = false;
            }

            bool visible = !pausado && !tarjetaAbierta && (hoverActivo || Time.unscaledTime < visibleHasta);
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / 0.2f);
        }

        // Mensajes con tiempo que llegaron mientras se leía otro: esperan su turno
        // (2026-11-17: los pensamientos de la Presencia pisaban a los de los objetos).
        private struct Pendiente
        {
            public Object quien;
            public string mensaje;
            public TMP_FontAsset fuente;
            public float segundos;
        }
        private readonly System.Collections.Generic.List<Pendiente> fila = new System.Collections.Generic.List<Pendiente>();
        private const int MaximoEnFila = 3;

        // Un mensaje con tiempo de otro dueño que todavía no se terminó de leer.
        private static bool TarjetaAbierta => CandadoNumerico.HojaALaVista ||
            (TarjetaLectura.Instance != null && TarjetaLectura.Instance.isActiveAndEnabled);

        private bool OcupadoPorOtro(Object quien) =>
            dueno != null && dueno != quien && Time.unscaledTime < visibleHasta - 0.4f;

        /// <param name="segundosMinimos">0 = solo mientras dure el hover; si no, se mantiene al menos ese tiempo.</param>
        public void Mostrar(Object quien, string mensaje, TMP_FontAsset fuente, float segundosMinimos)
        {
            if (string.IsNullOrEmpty(mensaje)) return;

            // Un mensaje con tiempo no corta a otro que se está leyendo: va a la fila.
            // El hover (el jugador señalando algo) sí entra enseguida.
            if (segundosMinimos > 0f && (OcupadoPorOtro(quien) || TarjetaAbierta))
            {
                fila.RemoveAll(p => p.quien == quien); // de cada uno, solo el último
                if (fila.Count >= MaximoEnFila) fila.RemoveAt(0);
                fila.Add(new Pendiente { quien = quien, mensaje = mensaje, fuente = fuente, segundos = segundosMinimos });
                return;
            }

            MostrarYa(quien, mensaje, fuente, segundosMinimos);
        }

        private void MostrarYa(Object quien, string mensaje, TMP_FontAsset fuente, float segundosMinimos)
        {
            if (dueno != quien && fuenteAudio.isPlaying)
                fuenteAudio.Stop();   // la narración de otro objeto no sigue debajo del texto nuevo

            dueno = quien;
            hoverActivo = true;
            texto.text = mensaje;
            if (fuente != null && texto.font != fuente)
            {
                texto.font = fuente;
                ArteUI.Sombra(texto); // la fuente nueva trae su material: se vuelve a poner la sombra
            }
            visibleHasta = segundosMinimos > 0f ? Time.unscaledTime + segundosMinimos : 0f;
        }

        /// <summary>
        /// Un diálogo con su tiempo (según lo largo del texto): lo que piensa Luis, la
        /// descripción de un objeto en primer plano, un aviso.
        /// </summary>
        public void Decir(Object quien, string mensaje, TMP_FontAsset fuente)
        {
            if (string.IsNullOrEmpty(mensaje)) return;
            Mostrar(quien, mensaje, fuente, Mathf.Clamp(mensaje.Length * 0.06f, 2.5f, 5f));
            SoltarHover(quien);
        }

        /// <summary>
        /// Borra el mensaje que se está mostrando y los que esperaban en la fila. Lo usa la
        /// tarjeta de un objeto, que escribe su propio texto en el mismo lugar.
        /// </summary>
        public void Callar()
        {
            fila.Clear();
            dueno = null;
            hoverActivo = false;
            visibleHasta = 0f;
            if (grupo != null) grupo.alpha = 0f;
            if (fuenteAudio != null) fuenteAudio.Stop();
        }

        /// <summary>Corta la frase de ese dueño, si es la que está en pantalla.</summary>
        public static void Soltar(Object quien)
        {
            if (instancia == null || instancia.dueno != quien) return;
            instancia.hoverActivo = false;
            instancia.visibleHasta = 0f;
        }

        /// <summary>Da por leída la frase de turno, sin tocar las que esperan.</summary>
        public void Cortar()
        {
            hoverActivo = false;
            visibleHasta = 0f;
        }

        /// <summary>Hay un texto en pantalla.</summary>
        public bool Hablando => grupo != null && grupo.alpha > 0.01f;

        public void SoltarHover(Object quien)
        {
            if (dueno == quien) hoverActivo = false;
        }

        public void Narrar(AudioClip clip, float volumen)
        {
            fuenteAudio.Stop();
            fuenteAudio.clip = clip;
            fuenteAudio.volume = volumen;
            fuenteAudio.Play();
        }
    }
}
