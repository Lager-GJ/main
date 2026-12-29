using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Terror.UI.UIRuntime;

namespace Terror.UI
{
    /// <summary>
    /// Convierte un mensaje del tutorial en una tarjeta (boceto de David, 2026-10-26):
    /// arriba el texto del mensaje, en el medio dos imágenes con una flecha (por ejemplo
    /// "a oscuras" → "con un fósforo"), una X arriba a la derecha y un botón abajo.
    ///
    /// Con 'papel' asignado (2026-10-27) es la hoja de instrucciones de la caja de
    /// fósforos: papel viejo con borde roto, tinta oscura y el encabezado "INSTRUCCIONES"
    /// (el reverso de la caja dice "Lea las instrucciones antes de usar").
    ///
    /// Tiene tres páginas (2026-12-06): 1) el mensaje con las dos imágenes; 2) el cuarzo, con sus dos imágenes;
    /// 3) qué hacer cuando se pone rojo, solo texto. Desde la segunda suma el botón "Anterior". "Siguiente"
    /// avanza y en la última página el botón dice "Entendido" y cierra la tarjeta (empieza el juego).
    ///
    /// Va en el mismo objeto del mensaje (su texto pasa a ser el título de la tarjeta).
    /// El tutorial lo enciende y lo apaga como cualquier mensaje. La X, el botón o la
    /// tecla indicada lo cierran.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TarjetaTutorial : MonoBehaviour
    {
        [Header("Imágenes")]
        [SerializeField] private Sprite imagenAntes;
        [SerializeField] private Sprite imagenDespues;
        [SerializeField] private string textoAntes = "A oscuras";
        [SerializeField] private string textoDespues = "Con un fósforo";

        [Header("Tarjeta")]
        [SerializeField] private Vector2 tamano = new Vector2(1080f, 700f);
        [SerializeField] private Vector2 posicion = new Vector2(0f, 20f);
        [Tooltip("Alto del bloque de texto del mensaje (con papel). Si el texto es largo se achica para entrar.")]
        [SerializeField] private float alturaTexto = 270f;
        [Tooltip("Altura del centro de las dos imágenes (con papel). Más negativo = más abajo.")]
        [SerializeField] private float yImagenes = -100f;
        [Tooltip("Ancho de cada imagen como fracción del ancho de la hoja.")]
        [SerializeField] private float anchoImagen = 0.28f;
        [Tooltip("Papel de fondo (Tutorial_Papel). Vacío = rectángulo oscuro con borde de tiza.")]
        [SerializeField] private Sprite papel;
        [Tooltip("Color del texto, los marcos y los botones sobre el papel.")]
        [SerializeField] private Color tinta = new Color(0.2f, 0.13f, 0.09f, 1f);
        [SerializeField] private string encabezado = "INSTRUCCIONES";
        [SerializeField] private Color colorFondo = new Color(0.06f, 0.06f, 0.07f, 0.94f);
        [SerializeField] private string textoBoton = "Siguiente";
        [SerializeField] private string textoBotonAnterior = "Anterior";
        [Tooltip("El botón de la última página, el que cierra la tarjeta.")]
        [SerializeField] private string textoBotonFinal = "Entendido";
        [Header("Segunda página")]
        [Tooltip("Texto de la segunda página. Vacío = la tarjeta tiene una sola página y \"Siguiente\" la cierra. " +
                 "<size=40%>\n\n</size> deja un espacio corto entre párrafos.")]
        [TextArea(3, 8)]
        [SerializeField] private string textoSegundaPagina =
            "El collar de cuarzo de la abuela reacciona ante una presencia cercana. Búscalo.<size=40%>\n\n</size>" +
            "Mientras tu fósforo está encendido, su barra se llena y se vuelve roja. Cuanto más llena, más cerca estará el peligro.";
        [Tooltip("cuarzoHUD_Tintable.png: el cuarzo en blanco y negro. La segunda página lo muestra gris (sin peligro) y rojo " +
                 "(peligro cerca), con los colores de CuarzoColor. Vacío = la segunda página va solo con texto.")]
        [SerializeField] private Sprite cuarzo;
        [SerializeField] private string textoCuarzoGris = "Sin peligro";
        [SerializeField] private string textoCuarzoRojo = "Peligro cerca";
        [Tooltip("Texto de la tercera página, solo texto. Vacío = la última página es la segunda.")]
        [TextArea(3, 8)]
        [SerializeField] private string textoTerceraPagina =
            "Para calmarlo, apaga tu fósforo y quédate en la oscuridad: la barra baja sola. " +
            "Si enciendes tres fósforos seguidos sin dejar que el cuarzo se calme, aquello que te busca te encontrará.";
        [Tooltip("Altura del texto de las páginas que no tienen imágenes (0 = centro de la hoja).")]
        [SerializeField] private float yTextoSinImagenes = -10f;
        [Tooltip("Alto del texto de las páginas que no tienen imágenes.")]
        [SerializeField] private float alturaTextoSinImagenes = 420f;

        [Header("Cierre")]
        [Tooltip("Tecla que también cierra la tarjeta (la que pide el mensaje). Ninguna = solo X y botón.")]
        [SerializeField] private Key teclaQueCierra = Key.E;
        [SerializeField] private TMP_FontAsset fuente;

        private GameObject fondo;
        private GameObject velo;
        private CanvasGroup grupoFondo;
        private Image imagenVelo;
        private TMP_Text titulo;
        private RectTransform rectTitulo;
        private Vector2 posTitulo;
        private Vector2 posTituloPrimera, posTituloSinImagenes;
        private string textoPrimeraPagina;
        private int pagina;
        private float yBotones;
        private GameObject botonSiguiente, botonAnterior;
        private TMP_Text etiquetaSiguiente;
        private float anchoTexto, alturaConImagenes;
        private readonly List<GameObject> soloPrimeraPagina = new List<GameObject>();
        private readonly List<GameObject> soloSegundaPagina = new List<GameObject>();
        private const float SeparacionBotones = 150f; // de cada botón al centro, cuando hay dos
        private Coroutine animacion;
        private bool cerrando;
        private bool construida;

        private const float AlfaVelo = 0.6f;
        private const float SubidaEntrada = 40f;

        private bool ConPapel => papel != null;
        private Color ColorTexto => ConPapel ? tinta : Color.white;

        private void Awake() => Construir();

        /// <summary>Cuántas tarjetas hay a la vista.</summary>
        public static int Visibles { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar() => Visibles = 0;

        private void OnEnable()
        {
            Construir();
            cerrando = false;
            IrAPagina(0);
            if (velo != null) velo.SetActive(true);
            if (fondo != null) fondo.SetActive(true);
            Visibles++;
            // Entra subiendo un poco y apareciendo (2026-11-17). Tiempo real: el tutorial
            // puede tener el juego congelado o en cámara lenta.
            if (animacion != null) StopCoroutine(animacion);
            animacion = StartCoroutine(Animar(0.35f, false));
        }

        private void OnDisable()
        {
            if (velo != null) velo.SetActive(false);
            if (fondo != null) fondo.SetActive(false);
            Visibles = Mathf.Max(0, Visibles - 1);
            animacion = null;
            cerrando = false;
            PonerProgreso(1f);
        }

        private void OnDestroy()
        {
            if (fondo != null) Destroy(fondo);
            if (velo != null) Destroy(velo);
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || teclaQueCierra == Key.None) return;
            if (PanelOpciones.EstaAbierto) return; // las teclas son de las opciones
            // Si el jugador cambió esa tecla en Opciones (la E de encender), vale la nueva.
            if (k[Controles.Equivalente(teclaQueCierra)].wasPressedThisFrame) Siguiente();
        }

        // Si ya lo tomó del cajón, no se le pide que lo busque.
        private string TextoDelCollar()
        {
            var collar = FindFirstObjectByType<CollarCuarzo>();
            return collar != null && collar.Puesto ? textoSegundaPagina.Replace(" Búscalo.", "") : textoSegundaPagina;
        }

        private bool HaySegundaPagina => !string.IsNullOrEmpty(textoSegundaPagina);

        // Índice de la última página (0 = una sola, 2 = las tres).
        private int UltimaPagina =>
            HaySegundaPagina && !string.IsNullOrEmpty(textoTerceraPagina) ? 2 : (HaySegundaPagina ? 1 : 0);

        /// <summary>Pasa a la página que sigue; en la última cierra la tarjeta.</summary>
        private void Siguiente()
        {
            if (cerrando) return;
            if (pagina < UltimaPagina) IrAPagina(pagina + 1);
            else Cerrar();
        }

        private void Anterior()
        {
            if (cerrando || pagina == 0) return;
            IrAPagina(pagina - 1);
        }

        // Página 0: texto del mensaje, las dos imágenes y "Siguiente". Página 1: el cuarzo (texto e imágenes),
        // con "Anterior" y "Siguiente". Página 2: solo texto, con "Anterior" y "Entendido".
        private void IrAPagina(int p)
        {
            if (titulo == null || botonSiguiente == null) return;
            pagina = Mathf.Clamp(p, 0, UltimaPagina);
            bool ultima = pagina > 0 && pagina == UltimaPagina;
            bool soloTexto = pagina == 2 || (pagina == 1 && cuarzo == null);

            titulo.text = pagina == 0 ? textoPrimeraPagina : pagina == 1 ? TextoDelCollar() : textoTerceraPagina;
            posTitulo = pagina == 0 ? posTituloPrimera : (soloTexto ? posTituloSinImagenes : posTituloPrimera);
            rectTitulo.anchoredPosition = posTitulo;
            rectTitulo.sizeDelta = new Vector2(anchoTexto, soloTexto ? alturaTextoSinImagenes : alturaConImagenes);
            foreach (var g in soloPrimeraPagina)
                if (g != null) g.SetActive(pagina == 0);
            foreach (var g in soloSegundaPagina)
                if (g != null) g.SetActive(pagina == 1);

            botonAnterior.SetActive(pagina > 0);
            if (etiquetaSiguiente != null) etiquetaSiguiente.text = ultima ? textoBotonFinal : textoBoton;
            ((RectTransform)botonSiguiente.transform).anchoredPosition = new Vector2(pagina > 0 ? SeparacionBotones : 0f, yBotones);
            ((RectTransform)botonAnterior.transform).anchoredPosition = new Vector2(-SeparacionBotones, yBotones);
        }

        /// <summary>Se cierra con una animación corta (la X, el botón o la tecla).</summary>
        public void Cerrar()
        {
            if (!isActiveAndEnabled || cerrando) return;
            cerrando = true;
            if (animacion != null) StopCoroutine(animacion);
            animacion = StartCoroutine(Animar(0.2f, true));
        }

        private System.Collections.IEnumerator Animar(float duracion, bool salir)
        {
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                float p = t / duracion;
                PonerProgreso(salir ? 1f - p * p : 1f - Mathf.Pow(1f - p, 3f));
                yield return null;
            }
            PonerProgreso(salir ? 0f : 1f);
            animacion = null;
            if (salir) gameObject.SetActive(false);
        }

        // 0 = escondida (transparente y un poco más abajo), 1 = en su lugar.
        private void PonerProgreso(float p)
        {
            if (grupoFondo == null) return;
            Vector2 baja = new Vector2(0f, -SubidaEntrada * (1f - p));
            grupoFondo.alpha = p;
            ((RectTransform)fondo.transform).anchoredPosition = posicion + baja;
            rectTitulo.anchoredPosition = posTitulo + baja;
            titulo.alpha = p;
            imagenVelo.color = new Color(0f, 0f, 0f, AlfaVelo * p);
        }

        private void Construir()
        {
            if (construida) return;
            construida = true;

            titulo = GetComponent<TMP_Text>();
            if (fuente == null) fuente = titulo.font;
            textoPrimeraPagina = titulo.text;
            float medioAlto = tamano.y * 0.5f, medioAncho = tamano.x * 0.5f;

            // Velo: oscurece todo lo de atrás (la caja, el cajón) para que la hoja se lea
            // sola. Es enorme a propósito, así tapa la pantalla sea cual sea el padre.
            var rt = (RectTransform)transform;
            velo = new GameObject(name + "_Velo", typeof(RectTransform), typeof(Image));
            var rv = (RectTransform)velo.transform;
            rv.SetParent(rt.parent, false);
            rv.SetSiblingIndex(rt.GetSiblingIndex());
            rv.anchorMin = rv.anchorMax = rv.pivot = new Vector2(0.5f, 0.5f);
            rv.anchoredPosition = Vector2.zero;
            rv.sizeDelta = new Vector2(8000f, 8000f);
            imagenVelo = velo.GetComponent<Image>();
            imagenVelo.color = new Color(0f, 0f, 0f, AlfaVelo);
            imagenVelo.raycastTarget = true; // los clics no pasan al cajón de atrás
            velo.SetActive(gameObject.activeSelf);

            // El fondo va detrás del título: es un hermano anterior (un hijo se dibujaría
            // encima). Las imágenes y los botones van dentro del fondo.
            fondo = new GameObject(name + "_Tarjeta", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            grupoFondo = fondo.GetComponent<CanvasGroup>();
            var rf = (RectTransform)fondo.transform;
            rf.SetParent(rt.parent, false);
            rf.SetSiblingIndex(rt.GetSiblingIndex());
            rf.anchorMin = rf.anchorMax = rf.pivot = new Vector2(0.5f, 0.5f);
            rf.anchoredPosition = posicion;
            rf.sizeDelta = tamano;
            var imgFondo = fondo.GetComponent<Image>();
            if (ConPapel)
            {
                imgFondo.sprite = papel;
                imgFondo.color = Color.white;
            }
            else
            {
                imgFondo.color = colorFondo;
                var borde = NuevaImagen("Borde", rf, Vector2.zero, tamano + new Vector2(16f, 16f), MarcoDibujado.Obtener(128, 7f, 6f, 1f));
                borde.type = Image.Type.Sliced;
                borde.raycastTarget = false;
            }
            fondo.SetActive(gameObject.activeSelf);

            // Encabezado de la hoja.
            float yTitulo = medioAlto - 115f;
            if (ConPapel && !string.IsNullOrEmpty(encabezado))
            {
                var enc = NuevoTexto("Encabezado", rf, new Vector2(0f, medioAlto - 128f), new Vector2(tamano.x - 260f, 50f), 34f, FontStyles.Normal, fuente);
                enc.text = encabezado;
                enc.characterSpacing = 18f;
                enc.color = new Color(tinta.r, tinta.g, tinta.b, 0.85f);
                var linea = NuevaImagen("Linea", rf, new Vector2(0f, medioAlto - 158f), new Vector2(260f, 3f), null);
                linea.color = new Color(tinta.r, tinta.g, tinta.b, 0.6f);
                linea.raycastTarget = false;
                yTitulo = medioAlto - 226f;
            }

            // El texto del mensaje queda como título: centrado, con ajuste de línea, sin
            // márgenes heredados (en la escena traía un margen negativo y se salía) y
            // achicándose si no entra.
            // El borde de arriba del texto queda donde estaba; solo crece hacia abajo.
            float altoTexto = ConPapel ? alturaTexto : 120f;
            yTitulo += 60f - altoTexto * 0.5f;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = posicion + new Vector2(0f, yTitulo);
            rectTitulo = rt;
            posTitulo = rt.anchoredPosition;
            posTituloPrimera = posTitulo;
            posTituloSinImagenes = posicion + new Vector2(0f, yTextoSinImagenes);
            anchoTexto = tamano.x - 220f;
            alturaConImagenes = altoTexto;
            rt.sizeDelta = new Vector2(anchoTexto, altoTexto);
            titulo.margin = Vector4.zero;
            titulo.textWrappingMode = TextWrappingModes.Normal;
            titulo.overflowMode = TextOverflowModes.Overflow;
            titulo.alignment = TextAlignmentOptions.Center;
            titulo.enableAutoSizing = true;
            titulo.fontSizeMin = 32f; // mínimo en pantalla de la guía de estilo
            titulo.fontSizeMax = 44f;
            titulo.lineSpacing = 12f;
            titulo.color = ColorTexto;
            var teclas = GetComponent<MarcoTeclas>();
            if (teclas != null && ConPapel) teclas.ColorMarco = new Color(tinta.r, tinta.g, tinta.b, 0.9f);

            // Las dos imágenes con la flecha.
            float yImg = ConPapel ? yImagenes : -(medioAlto - 110f) + 10f + yTitulo;
            Vector2 tamImg = new Vector2(tamano.x * anchoImagen, tamano.x * anchoImagen * 270f / 440f);
            float xImg = tamano.x * 0.24f;
            Cuadro("Antes", rf, new Vector2(-xImg, yImg), tamImg, imagenAntes, textoAntes);
            Cuadro("Despues", rf, new Vector2(xImg, yImg), tamImg, imagenDespues, textoDespues);
            var flecha = NuevoTexto("Flecha", rf, new Vector2(0f, yImg), new Vector2(140f, 120f), 90f, FontStyles.Normal, fuente);
            flecha.text = "→";
            if (!fuente || !fuente.HasCharacter('→')) flecha.text = ">";
            flecha.color = ColorTexto;
            soloPrimeraPagina.Add(flecha.gameObject);

            // Segunda página: el cuarzo gris y el cuarzo rojo, en el mismo lugar que las imágenes de la primera.
            if (cuarzo != null)
            {
                CuadroCuarzo("CuarzoGris", rf, new Vector2(-xImg, yImg), tamImg, CuarzoColor.Gris, textoCuarzoGris);
                CuadroCuarzo("CuarzoRojo", rf, new Vector2(xImg, yImg), tamImg, CuarzoColor.Rojo, textoCuarzoRojo);
                var flecha2 = NuevoTexto("Flecha2", rf, new Vector2(0f, yImg), new Vector2(140f, 120f), 90f, FontStyles.Normal, fuente);
                flecha2.text = flecha.text;
                flecha2.color = ColorTexto;
                soloSegundaPagina.Add(flecha2.gameObject);
            }

            // X arriba a la derecha, dentro del marco del papel.
            Sprite iconoCerrar = ArteUI.Recurso(ArteUI.IconoCerrar);
            if (iconoCerrar != null)
            {
                // Ícono Cerrar de la hoja de diseño (reemplaza la X de texto).
                var x = NuevaImagen("Cerrar", rf, new Vector2(medioAncho - 100f, medioAlto - 126f), new Vector2(60f, 62f), iconoCerrar);
                x.preserveAspect = true;
                BotonPlano(x.gameObject, Cerrar);
            }
            else
            {
                var x = NuevoTexto("Cerrar", rf, new Vector2(medioAncho - 100f, medioAlto - 126f), new Vector2(80f, 80f), 54f, FontStyles.Normal, fuente);
                x.text = "X";
                x.color = ColorTexto;
                x.raycastTarget = true;
                BotonPlano(x.gameObject, Cerrar);
            }

            // Botón de abajo.
            yBotones = -medioAlto + 140f;
            botonSiguiente = CrearBoton("Boton", rf, textoBoton, Siguiente);
            botonAnterior = CrearBoton("BotonAnterior", rf, textoBotonAnterior, Anterior);
            botonAnterior.SetActive(false);
            etiquetaSiguiente = botonSiguiente.GetComponentInChildren<TMP_Text>();
        }

        private GameObject CrearBoton(string nombre, Transform padre, string texto, System.Action alClic)
        {
            var boton = NuevaImagen(nombre, padre, Vector2.zero, new Vector2(220f, 99f), null);
            ArteUI.PonerPapel(boton); // botón de papel: hover y presionado vienen del arte
            BotonPlano(boton.gameObject, alClic);
            var tb = NuevoTexto("Texto", boton.transform, Vector2.zero, new Vector2(220f, 99f), 36f, FontStyles.Normal, fuente);
            tb.text = texto;
            return boton.gameObject;
        }

        // Un cuadro con el cuarzo teñido de 'color' sobre fondo oscuro (así se ve en el juego), con su marco y leyenda.
        private void CuadroCuarzo(string nombre, Transform padre, Vector2 pos, Vector2 tam, Color color, string leyenda)
        {
            var fondoCuadro = NuevaImagen(nombre, padre, pos, tam, null);
            fondoCuadro.color = new Color(0.07f, 0.07f, 0.08f, 1f);
            fondoCuadro.raycastTarget = false;
            soloSegundaPagina.Add(fondoCuadro.gameObject);

            var piedra = NuevaImagen("Cuarzo", fondoCuadro.transform, Vector2.zero, new Vector2(tam.y, tam.y) * 0.9f, cuarzo);
            piedra.preserveAspect = true;
            piedra.raycastTarget = false;
            piedra.color = color;

            var marco = NuevaImagen("Marco", fondoCuadro.transform, Vector2.zero, tam + new Vector2(12f, 12f), MarcoDibujado.Obtener(64, 4f, 3f, 1f));
            marco.type = Image.Type.Sliced;
            marco.raycastTarget = false;
            marco.color = ColorTexto;
            var t = NuevoTexto("Leyenda", fondoCuadro.transform, new Vector2(0f, -tam.y * 0.5f - 34f), new Vector2(tam.x + 40f, 50f), 32f, FontStyles.Italic, fuente);
            t.text = leyenda;
            t.color = ConPapel ? tinta : new Color(1f, 1f, 1f, 0.8f);
        }

        private void Cuadro(string nombre, Transform padre, Vector2 pos, Vector2 tam, Sprite sprite, string leyenda)
        {
            var img = NuevaImagen(nombre, padre, pos, tam, sprite);
            soloPrimeraPagina.Add(img.gameObject);
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (sprite == null) img.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            var marco = NuevaImagen("Marco", img.transform, Vector2.zero, tam + new Vector2(12f, 12f), MarcoDibujado.Obtener(64, 4f, 3f, 1f));
            marco.type = Image.Type.Sliced;
            marco.raycastTarget = false;
            marco.color = ColorTexto;
            var t = NuevoTexto("Leyenda", img.transform, new Vector2(0f, -tam.y * 0.5f - 34f), new Vector2(tam.x + 40f, 50f), 32f, FontStyles.Italic, fuente);
            t.text = leyenda;
            t.color = ConPapel ? tinta : new Color(1f, 1f, 1f, 0.8f);
        }
    }
}
