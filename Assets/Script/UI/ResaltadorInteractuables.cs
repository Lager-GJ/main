using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// Ilumina el borde de lo que se puede tocar cuando el mouse pasa por encima (pedido
    /// de David, 2026-10-28): fotos, cuadros, objetos de los cajones, muebles, cerraduras...
    /// Así se distingue lo interactuable del dibujo del fondo.
    ///
    /// Uno solo por escena. Mira lo que hay debajo del mouse en el Canvas del mundo (el
    /// mismo raycast que recibe el clic) y, si es algo tocable ahora, le pone alrededor un
    /// borde que brilla y late. Igual que el resto del cuarto, sin fósforo no se marca nada
    /// (salvo lo que se ve con la luz de la puerta al principio).
    /// Las pantallas de UI (inventario, pausa, primeros planos) no se marcan.
    ///
    /// Si el objeto tiene EtiquetaObjeto, además aparece su etiqueta ("Revisar el armario")
    /// centrada justo debajo: IM Fell 32 px, clara, con sombra negra (diseño 2026-11-17).
    /// </summary>
    public class ResaltadorInteractuables : MonoBehaviour
    {
        [SerializeField] private Color color = new Color(1f, 0.83f, 0.52f, 1f);
        [Tooltip("Separación entre el objeto y el borde (unidades del Canvas del mundo).")]
        [SerializeField] private float margen = 8f;
        [Tooltip("Grosor del brillo (unidades del Canvas del mundo).")]
        [SerializeField] private float grosor = 16f;
        [SerializeField] private float velocidadLatido = 4f;
        [Tooltip("Fuente de las etiquetas de objeto (IM Fell English).")]
        [SerializeField] private TMP_FontAsset fuente;

        private readonly List<RaycastResult> resultados = new List<RaycastResult>();
        private PointerEventData datos;
        private RectTransform objetivo;
        private RectTransform brillo;
        private Image imagenBrillo;
        private readonly Vector3[] esquinas = new Vector3[4];
        private Vector3 minMundo, maxMundo; // la caja del objeto resaltado, en el mundo

        // La etiqueta va en un Canvas de pantalla propio (debajo de los diálogos, orden 40).
        private RectTransform lienzoEtiqueta;
        private RectTransform rectEtiqueta;
        private TextMeshProUGUI textoEtiqueta;
        private const float SeparacionEtiqueta = 14f;

        // Orden de dibujo del borde: por encima de los muebles abiertos (4), los objetos (5) y el
        // cajón (6), que dibujan con SpriteRenderer. Con 8 quedaba detrás del dibujo del cajón.
        private const int OrdenDelBorde = 40;

        // Con la cámara acercada (el cajón) el borde se afina: sus medidas son del Canvas del mundo
        // y, sin esto, se veía enorme al lado de un objeto chico.
        private float escalaZoom = 1f;

        private void LateUpdate()
        {
            // Opciones → Accesibilidad → Resaltar objetos: 0 apagado, 1 normal, 2 alto contraste.
            int modo = Preferencias.ResaltadoObjetos;
            // Con la vista bloqueada (la lata abriéndose) no hay nada que señalar: la
            // etiqueta quedaba escrita encima del texto del chiste.
            bool bloqueado = PanelInspeccion.Instance != null && PanelInspeccion.Instance.CierreBloqueado;
            RectTransform nuevo = modo == 0 || bloqueado ? null : Buscar();
            if (nuevo != objetivo)
            {
                objetivo = nuevo;
                if (objetivo == null && brillo != null) brillo.gameObject.SetActive(false);
            }
            if (objetivo == null)
            {
                MostrarEtiqueta(null);
                return;
            }

            escalaZoom = EscalaZoom();

            bool alto = modo == 2;
            Ubicar(objetivo, (alto ? grosor * 1.7f : grosor) * escalaZoom);
            // Alto contraste: más grueso, casi blanco y sin bajar tanto al latir.
            Color c = alto ? new Color(1f, 0.97f, 0.75f, 1f) : color;
            float a = Mathf.Lerp(alto ? 0.85f : 0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * velocidadLatido));
            imagenBrillo.color = new Color(c.r, c.g, c.b, c.a * a);

            var etiqueta = objetivo.GetComponentInParent<EtiquetaObjeto>();
            MostrarEtiqueta(etiqueta != null ? etiqueta.texto : null);
        }

        /// <summary>Cuánto está acercada la cámara (1 = normal, menos = acercada). Afina el borde.</summary>
        internal static float EscalaZoom()
        {
            var camara = CamaraController.Instance;
            if (camara != null && camara.TamanoBase > 0f && Camera.main != null)
                return Mathf.Clamp(Camera.main.orthographicSize / camara.TamanoBase, 0.2f, 1f);
            return 1f;
        }

        private void OnDisable()
        {
            objetivo = null;
            if (brillo != null) brillo.gameObject.SetActive(false);
            MostrarEtiqueta(null);
        }

        private void OnDestroy()
        {
            if (lienzoEtiqueta != null) Destroy(lienzoEtiqueta.gameObject);
        }

        // ---------- La etiqueta ----------

        private void MostrarEtiqueta(string texto)
        {
            if (string.IsNullOrEmpty(texto))
            {
                if (rectEtiqueta != null && rectEtiqueta.gameObject.activeSelf) rectEtiqueta.gameObject.SetActive(false);
                return;
            }
            var cam = Camera.main;
            if (cam == null) return;
            if (rectEtiqueta == null) ConstruirEtiqueta();

            textoEtiqueta.text = texto;
            if (!rectEtiqueta.gameObject.activeSelf) rectEtiqueta.gameObject.SetActive(true);

            // Debajo del objeto, al centro. Si no entra abajo (lo que está en el piso), arriba.
            Vector3 abajo = new Vector3((minMundo.x + maxMundo.x) * 0.5f, minMundo.y, minMundo.z);
            Vector3 arriba = new Vector3(abajo.x, maxMundo.y, minMundo.z);
            Vector2 local = APantalla(cam, abajo) - new Vector2(0f, SeparacionEtiqueta);
            Rect r = lienzoEtiqueta.rect;
            float alto = textoEtiqueta.preferredHeight;
            if (local.y - alto < r.yMin + 20f)
            {
                local = APantalla(cam, arriba) + new Vector2(0f, SeparacionEtiqueta + alto);
            }
            float medio = Mathf.Min(textoEtiqueta.preferredWidth, rectEtiqueta.sizeDelta.x) * 0.5f;
            local.x = Mathf.Clamp(local.x, r.xMin + medio + 20f, r.xMax - medio - 20f);
            rectEtiqueta.anchoredPosition = local;
        }

        private Vector2 APantalla(Camera cam, Vector3 mundo)
        {
            Vector2 pantalla = cam.WorldToScreenPoint(mundo);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzoEtiqueta, pantalla, null, out Vector2 local);
            return local;
        }

        private void ConstruirEtiqueta()
        {
            var go = new GameObject("EtiquetaObjeto", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;
            var escalador = go.AddComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;
            lienzoEtiqueta = (RectTransform)go.transform;

            textoEtiqueta = UIRuntime.NuevoTexto("Texto", lienzoEtiqueta, Vector2.zero, new Vector2(900f, 50f), 32f, FontStyles.Normal, fuente);
            rectEtiqueta = textoEtiqueta.rectTransform;
            rectEtiqueta.pivot = new Vector2(0.5f, 1f);
            textoEtiqueta.alignment = TextAlignmentOptions.Top;
            textoEtiqueta.color = ArteUI.TextoClaro;
            textoEtiqueta.textWrappingMode = TextWrappingModes.NoWrap;
            ArteUI.Sombra(textoEtiqueta);
            rectEtiqueta.gameObject.SetActive(false);
        }

        // ---------- Qué hay debajo del mouse ----------

        private RectTransform Buscar()
        {
            var es = EventSystem.current;
            if (es == null || Mouse.current == null) return null;
            if (Time.timeScale == 0f) return null;
            if (PauseManager.Instance != null && PauseManager.Instance.EstaPausado) return null;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return null;

            if (datos == null) datos = new PointerEventData(es);
            datos.position = Mouse.current.position.ReadValue();
            resultados.Clear();
            es.RaycastAll(datos, resultados);
            if (resultados.Count == 0) return null;

            // Solo lo de más arriba: lo que recibiría el clic.
            GameObject go = resultados[0].gameObject;
            if (go == null) return null;
            var canvas = go.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.rootCanvas.renderMode != RenderMode.WorldSpace) return null;

            // El raycast puede caer en un hijo (el texto de un botón): se sube un poco.
            Transform t = go.transform;
            for (int i = 0; i < 3 && t != null; i++, t = t.parent)
                if (Tocable(t.gameObject)) return Alumbrado(t as RectTransform) ? t as RectTransform : null;
            return null;
        }

        private static bool HayLuz => FosforoManager.Instance == null || FosforoManager.Instance.PuedeInteractuar();

        private static bool Tocable(GameObject g)
        {
            // El cajón decide si se puede. Las zonas invisibles (la caja de fósforos, pintada en el
            // fondo) dibujan su propio borde: ZonaCajon.
            var zona = g.GetComponent<ZonaCajon>();
            if (zona != null) return !zona.Invisible;
            if (g.GetComponent<ObjetoInventario>() != null) return HayLuz;
            if (g.GetComponent<ObjetoNarrable>() != null) return HayLuz;
            if (g.GetComponent<ObjetoEnPrimerPlano>() != null) return HayLuz;
            var hotspot = g.GetComponent<HotspotArmario>();
            if (hotspot != null) return hotspot.enabled && HayLuz;

            var b = g.GetComponent<Button>();
            if (b == null || !b.IsInteractable()) return false;
            // Los fondos que cierran y las zonas armadas por código no tienen llamadas
            // guardadas en la escena; los objetos del cuarto, sí.
            int n = b.onClick.GetPersistentEventCount();
            if (n == 0) return false;
            for (int i = 0; i < n; i++)
            {
                // El fondo de una vista que la cierra al tocar afuera no es un objeto.
                if (b.onClick.GetPersistentMethodName(i) == "Cerrar") return false;
                if (b.onClick.GetPersistentTarget(i) is InicioCuarto ic && ic.SeAbreSinFosforo) return true;
            }
            return HayLuz;
        }

        // Con el fósforo encendido, un objeto lejos de Luis está a oscuras: el borde salía
        // dibujado sobre negro (video del 21/12). En una vista de cerca todo está a la vista.
        private static readonly Vector3[] esquinasLuz = new Vector3[4];
        private static bool Alumbrado(RectTransform t)
        {
            var fm = FosforoManager.Instance;
            if (t == null || fm == null || !fm.Encendido) return true;
            var vista = PanelInspeccion.Instance;
            if (vista != null && vista.EstaAbierto) return true;

            t.GetWorldCorners(esquinasLuz);
            Vector2 luz = fm.PosicionLuz;
            var cerca = new Vector2(Mathf.Clamp(luz.x, esquinasLuz[0].x, esquinasLuz[2].x),
                                    Mathf.Clamp(luz.y, esquinasLuz[0].y, esquinasLuz[2].y));
            return Vector2.Distance(luz, cerca) <= fm.RadioLuz;
        }

        // ---------- El borde ----------

        private void Ubicar(RectTransform t, float grosor)
        {
            var raiz = t.GetComponentInParent<Canvas>()?.rootCanvas;
            if (raiz == null) return;
            if (brillo == null) Construir();
            if (brillo.parent != raiz.transform)
            {
                brillo.SetParent(raiz.transform, false);
                var c = brillo.GetComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder = OrdenDelBorde;
            }

            // La caja que ocupa en el mundo (sirve aunque esté rotado o escalado distinto en x e y).
            t.GetWorldCorners(esquinas);
            Vector3 min = esquinas[0], max = esquinas[0];
            for (int i = 1; i < 4; i++) { min = Vector3.Min(min, esquinas[i]); max = Vector3.Max(max, esquinas[i]); }
            minMundo = min;
            maxMundo = max;
            Vector3 escala = raiz.transform.lossyScale;
            Vector3 centro = (min + max) * 0.5f;
            brillo.position = new Vector3(centro.x, centro.y, raiz.transform.position.z);
            brillo.rotation = raiz.transform.rotation;
            brillo.sizeDelta = new Vector2((max.x - min.x) / escala.x, (max.y - min.y) / escala.y) + Vector2.one * (margen * escalaZoom + grosor) * 2f;
            imagenBrillo.pixelsPerUnitMultiplier = BordeSprite / grosor;
            if (!brillo.gameObject.activeSelf) brillo.gameObject.SetActive(true);
        }

        private const int TamSprite = 64;
        internal const float BordeSprite = 24f;

        private static Sprite spriteBorde;

        /// <summary>El sprite del borde que brilla (9-slice), compartido con quien dibuje un resalte propio.</summary>
        internal static Sprite SpriteBorde()
        {
            if (spriteBorde == null) spriteBorde = CrearSprite();
            return spriteBorde;
        }

        private void Construir()
        {
            var go = new GameObject("ResaltadoInteractuable", typeof(RectTransform), typeof(Image));
            brillo = (RectTransform)go.transform;
            brillo.anchorMin = brillo.anchorMax = brillo.pivot = new Vector2(0.5f, 0.5f);
            imagenBrillo = go.GetComponent<Image>();
            imagenBrillo.sprite = CrearSprite();
            imagenBrillo.type = Image.Type.Sliced;
            imagenBrillo.fillCenter = false;
            imagenBrillo.raycastTarget = false;
            // Encima de todo lo del cuarto (muebles abiertos 4, objetos 5, cajón 6), sin luz:
            // es una marca del juego, se tiene que ver.
            var c = go.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = OrdenDelBorde;
            go.SetActive(false);
        }

        // Un borde que brilla: línea clara al medio del margen y un halo que se apaga hacia
        // los dos lados. Con 9-slice, así sirve para cualquier tamaño.
        /// <summary>El marco con halo (9-slice). También lo usa la prueba 3D.</summary>
        public static Sprite CrearSprite()
        {
            var tex = new Texture2D(TamSprite, TamSprite, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float linea = BordeSprite * 0.5f;
            for (int y = 0; y < TamSprite; y++)
            for (int x = 0; x < TamSprite; x++)
            {
                // Distancia al rectángulo de la línea (con esquinas redondeadas).
                float dx = Mathf.Max(linea - x, x - (TamSprite - 1 - linea), 0f);
                float dy = Mathf.Max(linea - y, y - (TamSprite - 1 - linea), 0f);
                float fuera = Mathf.Sqrt(dx * dx + dy * dy);
                float dentro = Mathf.Min(Mathf.Min(x - linea, TamSprite - 1 - linea - x), Mathf.Min(y - linea, TamSprite - 1 - linea - y));
                float d = fuera > 0f ? fuera : Mathf.Max(0f, dentro);
                float halo = Mathf.Exp(-d * d / (2f * 4.5f * 4.5f)) * 0.75f;
                float nucleo = Mathf.Clamp01(1.6f - d) * 0.6f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(halo + nucleo)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, TamSprite, TamSprite), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(BordeSprite, BordeSprite, BordeSprite, BordeSprite));
        }
    }
}
