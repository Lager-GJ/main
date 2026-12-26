using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// El menú dentro del juego: una hoja de papel como la de la bolsa y el candado
    /// (2026-12-26). La abre y la cierra PauseManager; se arma en código, así es la misma en
    /// todos los cuartos. Reiniciar y volver al menú preguntan antes, porque se pierde lo
    /// hecho en el cuarto (el juego solo guarda los cuartos terminados).
    /// </summary>
    public class HojaPausa : MonoBehaviour
    {
        private PauseManager pausa;
        private TMP_FontAsset fuente;
        private RectTransform opciones, pregunta;
        private TextMeshProUGUI objetivo, textoPregunta;
        private Button continuar, no;
        private Action siAcepta;

        public static HojaPausa Crear(PauseManager pausa)
        {
            var hoja = new GameObject("[HojaPausa]").AddComponent<HojaPausa>();
            hoja.pausa = pausa;
            hoja.Construir();
            hoja.gameObject.SetActive(false);
            return hoja;
        }

        public void Mostrar()
        {
            CerrarPregunta();
            var actual = FindFirstObjectByType<ObjetivoProgresivo>(); // solo si ya se ve en la esquina
            objetivo.text = actual != null ? actual.GetComponent<TMP_Text>().text : "";
            gameObject.SetActive(true);
        }

        public void Ocultar()
        {
            gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Vuelve de la pregunta a los botones. False si no había pregunta abierta.</summary>
        public bool CerrarPregunta()
        {
            bool habia = pregunta.gameObject.activeSelf;
            pregunta.gameObject.SetActive(false);
            opciones.gameObject.SetActive(true);
            if (habia && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            return habia;
        }

        private void Preguntar(string texto, Action aceptar)
        {
            textoPregunta.text = texto;
            siAcepta = aceptar;
            opciones.gameObject.SetActive(false);
            pregunta.gameObject.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // La primera flecha elige un botón, para usarla sin mouse.
        private void Update()
        {
            var k = Keyboard.current;
            var es = EventSystem.current;
            if (k == null || es == null || es.currentSelectedGameObject != null) return;
            if (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)
                es.SetSelectedGameObject((pregunta.gameObject.activeSelf ? no : continuar).gameObject);
        }

        // ---------- Construcción ----------

        private void Construir()
        {
            fuente = PanelOpciones.BuscarFuente();
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850; // encima del juego y debajo de Opciones
            var escalador = gameObject.AddComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            var fondo = UIRuntime.NuevaImagen("Fondo", transform, Vector2.zero, Vector2.zero, null);
            UIRuntime.Estirar(fondo.rectTransform);
            fondo.color = new Color(0f, 0f, 0f, 0.7f);

            var papel = UIRuntime.NuevaImagen("Hoja", transform, Vector2.zero, new Vector2(760f, 900f), ArteUI.Papel());
            papel.type = Image.Type.Sliced;
            Transform hoja = papel.transform;

            Texto(hoja, new Vector2(0f, 308f), new Vector2(560f, 90f), 64f, FontStyles.Normal).text = "Pausa";
            objetivo = Texto(hoja, new Vector2(0f, 243f), new Vector2(570f, 60f), 30f, FontStyles.Italic);
            objetivo.enableAutoSizing = true;
            objetivo.fontSizeMin = 22f;
            objetivo.fontSizeMax = 30f;

            opciones = UIRuntime.NuevoRect("Opciones", hoja, Vector2.zero, Vector2.zero);
            continuar = Boton(opciones, new Vector2(0f, 145f), "Continuar", () => pausa.Reanudar());
            Boton(opciones, new Vector2(0f, 5f), "Opciones", () => pausa.AbrirConfiguracion());
            Boton(opciones, new Vector2(0f, -135f), "Empezar de nuevo", () =>
                Preguntar("¿Empezar el cuarto de nuevo?\nPierdes lo que hiciste en él.", pausa.Reiniciar));
            Boton(opciones, new Vector2(0f, -275f), "Menú principal", () =>
                Preguntar("¿Volver al menú principal?\nPierdes lo que hiciste en este cuarto.", pausa.IrAlMenuPrincipal));

            pregunta = UIRuntime.NuevoRect("Pregunta", hoja, Vector2.zero, Vector2.zero);
            textoPregunta = Texto(pregunta, new Vector2(0f, 90f), new Vector2(560f, 220f), 40f, FontStyles.Normal);
            Boton(pregunta, new Vector2(0f, -100f), "Sí", () => siAcepta?.Invoke());
            no = Boton(pregunta, new Vector2(0f, -240f), "No", () => CerrarPregunta());
            pregunta.gameObject.SetActive(false);
        }

        private TextMeshProUGUI Texto(Transform padre, Vector2 posicion, Vector2 tamano, float letra, FontStyles estilo)
        {
            var t = UIRuntime.NuevoTexto("Texto", padre, posicion, tamano, letra, estilo, fuente);
            t.color = ArteUI.Tinta;
            return t;
        }

        private Button Boton(Transform padre, Vector2 posicion, string texto, Action alTocar)
        {
            var img = UIRuntime.NuevaImagen(texto, padre, posicion, new Vector2(400f, 132f), null);
            ArteUI.PonerPapel(img);
            var b = UIRuntime.BotonPlano(img.gameObject, alTocar);
            Texto(img.transform, Vector2.zero, new Vector2(360f, 100f), 42f, FontStyles.Normal).text = texto;
            return b;
        }
    }
}
