using System;
using System.Collections;
using Terror.Prueba3D;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// Menú de inicio (Intro.unity, 2026-12-26): el cuarto 1 en 3D de fondo, con Luis y su
    /// fósforo, y los botones de papel en columna a la izquierda. Cada tanto la llama casi se
    /// apaga y en lo oscuro se ven los ojos del Cuco.
    ///
    /// La escena la arma el constructor (Lumbre → Prueba 3D → Construir el cuarto); los botones
    /// se crean acá al empezar.
    /// </summary>
    public class MenuInicio : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset fuente;
        [SerializeField] private Sprite logo, candado;
        [SerializeField] private CatalogoLeyendas catalogo;
        [SerializeField] private LuzFosforo3D luz;
        [SerializeField] private LuisEnPlano3D luis;
        [Tooltip("Lo que sigue la cámara: se mueve despacio y un poco con el mouse, para que se note la profundidad.")]
        [SerializeField] private Transform vaiven;
        [SerializeField] private SpriteRenderer ojos;
        [Tooltip("Segundos entre una aparición de los ojos y la siguiente (mínimo y máximo).")]
        [SerializeField] private Vector2 cadaCuanto = new Vector2(7f, 13f);

        private const float LlamaBaja = 0.06f;

        private float llama = 1f;
        private CanvasGroup botones;
        private Image negro;
        private Button primero;
        private bool saliendo;

        private void Awake()
        {
            Time.timeScale = 1f; // se puede llegar desde la pausa
            Construir();
            ojos.color = Color.clear;
            AplicarLlama();
        }

        private void Start()
        {
            StartCoroutine(UIRuntime.Animar(1.2f, p => PonerNegro(1f - p)));
            StartCoroutine(Ojos());
        }

        private void Update()
        {
            float raton = Mouse.current != null && Screen.width > 0
                ? Mathf.Clamp(Mouse.current.position.ReadValue().x / Screen.width * 2f - 1f, -1f, 1f) : 0f;
            vaiven.position = new Vector3(Mathf.Sin(Time.time * 0.3f) * 0.6f + raton * 0.9f, 0f, 0f);
            AplicarLlama();

            // La primera flecha elige un botón, para usar el menú sin mouse.
            var k = Keyboard.current;
            var es = EventSystem.current;
            if (k == null || es == null || !botones.interactable || es.currentSelectedGameObject != null) return;
            if (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
                es.SetSelectedGameObject(primero.gameObject);
        }

        private void AplicarLlama() => luz.FuerzaFija = luis.FuerzaFija = llama;

        // ---------- Los ojos ----------

        private IEnumerator Ojos()
        {
            // Con «Reducir destellos» la llama baja y sube despacio.
            float Ritmo() => Preferencias.ReducirDestellos ? 2.5f : 1f;
            Vector3 lugar = ojos.transform.position;
            while (true)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(cadaCuanto.x, cadaCuanto.y));
                yield return Llama(LlamaBaja, 0.7f * Ritmo());
                yield return new WaitForSeconds(0.5f);
                ojos.transform.position = lugar + new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), UnityEngine.Random.Range(-0.06f, 0.06f), 0f);
                yield return UIRuntime.Animar(0.3f, p => ojos.color = new Color(1f, 1f, 1f, p));
                yield return new WaitForSeconds(0.9f);
                ojos.enabled = false; // parpadean
                yield return new WaitForSeconds(0.12f);
                ojos.enabled = true;
                yield return new WaitForSeconds(0.6f);
                yield return UIRuntime.Animar(0.15f, p => ojos.color = new Color(1f, 1f, 1f, 1f - p));
                yield return Llama(1f, 0.5f * Ritmo());
            }
        }

        private IEnumerator Llama(float hasta, float segundos)
        {
            float desde = llama;
            return UIRuntime.Animar(segundos, p => llama = Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, p)));
        }

        // ---------- Botones ----------

        private void Construir()
        {
            // Oscurece el lado de los botones y se deshace hacia el cuarto.
            var sombra = UIRuntime.NuevaImagen("Sombra", transform, Vector2.zero, new Vector2(2600f, 1150f), ArteUI.Degradado());
            sombra.raycastTarget = false;
            ALaIzquierda(sombra.rectTransform, new Vector2(575f, 0f));
            sombra.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f); // lo negro queda a la izquierda

            var titulo = UIRuntime.NuevaImagen("Lumbre", transform, Vector2.zero, new Vector2(680f, 272f), logo);
            titulo.preserveAspect = true;
            titulo.raycastTarget = false;
            ALaIzquierda(titulo.rectTransform, new Vector2(445f, 340f));

            var columna = UIRuntime.NuevoRect("Botones", transform, Vector2.zero, Vector2.zero);
            ALaIzquierda(columna, new Vector2(400f, 0f));
            botones = columna.gameObject.AddComponent<CanvasGroup>();

            float y = 110f;
            primero = Boton(columna, ref y, "Jugar", () => StartCoroutine(Jugar("Historia")));
            Boton(columna, ref y, "Cuartos", AbrirCuartos);
            Boton(columna, ref y, "Opciones", AbrirOpciones);
            Boton(columna, ref y, "Créditos", () => StartCoroutine(Ir("CreditosPan", 0.3f)));
#if !UNITY_WEBGL || UNITY_EDITOR
            Boton(columna, ref y, "Salir", Application.Quit); // en el navegador no hay nada que cerrar
#endif

            negro = UIRuntime.NuevaImagen("Negro", transform, Vector2.zero, Vector2.zero, null);
            UIRuntime.Estirar(negro.rectTransform);
            PonerNegro(1f);
        }

        private static void ALaIzquierda(RectTransform rt, Vector2 posicion)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = posicion;
        }

        private Button Boton(Transform padre, ref float y, string texto, Action alTocar)
        {
            var img = UIRuntime.NuevaImagen(texto, padre, new Vector2(0f, y), new Vector2(330f, 124f), null);
            ArteUI.PonerPapel(img);
            var b = UIRuntime.BotonPlano(img.gameObject, alTocar);
            var t = UIRuntime.NuevoTexto("Texto", img.transform, Vector2.zero, new Vector2(300f, 100f), 46f, FontStyles.Normal, fuente);
            t.text = texto;
            y -= 128f;
            return b;
        }

        private void AbrirOpciones()
        {
            // Sin esto las flechas del teclado llegarían a los botones de atrás.
            botones.interactable = false;
            PanelOpciones.Abrir(() => { if (!saliendo) botones.interactable = true; });
        }

        private void AbrirCuartos()
        {
            botones.interactable = false;
            HojaCuartos.Abrir(catalogo, fuente, candado, escena => StartCoroutine(Jugar(escena)),
                () => { if (!saliendo) botones.interactable = true; });
        }

        // ---------- Salir del menú ----------

        // Se apaga el fósforo y empieza la historia.
        private IEnumerator Jugar(string escena)
        {
            if (saliendo) yield break;
            StartCoroutine(Ir(escena, 1f));
            for (; ; ) { llama = Mathf.MoveTowards(llama, 0f, Time.deltaTime * 2.5f); yield return null; }
        }

        private IEnumerator Ir(string escena, float segundos)
        {
            if (saliendo) yield break;
            saliendo = true;
            botones.interactable = false;
            negro.raycastTarget = true;
            yield return UIRuntime.Animar(segundos, PonerNegro);
            SceneManager.LoadScene(escena);
        }

        private void PonerNegro(float alfa)
        {
            negro.color = new Color(0f, 0f, 0f, alfa);
            negro.raycastTarget = saliendo;
        }
    }
}
