using Terror.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Terror.Prueba3D
{
    /// <summary>
    /// Ayuda cuando Luis se traba (2026-12-29, pedido de David): si se mantiene una tecla y un
    /// mueble no lo deja avanzar, sale sobre su cabeza una flecha con la tecla que hay que
    /// apretar para rodearlo. Se va cuando el paso queda libre.
    /// La agrega MovimientoLuis3D, que es quien sabe por dónde se sale.
    /// </summary>
    public class FlechaDeSalida3D : MonoBehaviour
    {
        private const float Espera = 0.35f;   // trabado este tiempo antes de que salga
        private const float SinTeclas = 2.5f; // dura esto si se suelta todo
        private const float Vaiven = 7f;      // píxeles del diseño
        private static readonly Vector2 LugarFlecha = new Vector2(-42f, 0f); // la letra va a la derecha

        private MovimientoLuis3D luis;
        private CamaraPared3D camara;
        private Renderer dibujo;
        private Camera cam;
        private RectTransform raiz, flecha;
        private CanvasGroup grupo;
        private Canvas lienzo;
        private TextMeshProUGUI tecla;

        private Vector2 quiere, salida; // hacia dónde quería ir y hacia dónde se sale
        private float trabado, sinTeclas;

        /// <summary>Hacia dónde apunta (x de lado, y = hacia el fondo), o cero si no se ve.</summary>
        public Vector2 Apunta => salida;

        public void Configurar(MovimientoLuis3D movimiento, CamaraPared3D camaraPared)
        {
            luis = movimiento;
            camara = camaraPared;
            cam = camara.GetComponent<Camera>();
            var hijo = transform.Find("Luis_Dibujo");
            dibujo = hijo != null ? hijo.GetComponent<Renderer>() : null;
        }

        private void LateUpdate()
        {
            if (luis == null) return;
            if (raiz == null) Construir();
            Decidir();

            bool ver = salida != Vector2.zero;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, ver ? 1f : 0f, Time.unscaledDeltaTime / 0.15f);
            if (grupo.alpha > 0f) Ubicar();
        }

        private void Decidir()
        {
            if (luis.Quieto) { Olvidar(); return; }

            Vector2 teclas = luis.TeclasTrabadas;
            if (teclas != Vector2.zero)
            {
                trabado += Time.deltaTime;
                sinTeclas = 0f;
                if (trabado >= Espera)
                {
                    // De lado primero: es como se cambia de pared.
                    if (teclas.x != 0f && luis.BuscarSalida(new Vector2(Mathf.Sign(teclas.x), 0f), out _)) quiere = new Vector2(Mathf.Sign(teclas.x), 0f);
                    else if (teclas.y != 0f) quiere = new Vector2(0f, Mathf.Sign(teclas.y));
                }
            }
            else
            {
                trabado = 0f;
                sinTeclas = luis.ConTeclas ? 0f : sinTeclas + Time.deltaTime;
            }

            if (quiere == Vector2.zero) return;
            // Sigue mientras el mueble cierre el paso, aunque ya se esté caminando hacia la salida.
            if (sinTeclas > SinTeclas || !luis.BuscarSalida(quiere, out Vector2 nueva)) { Olvidar(); return; }
            if (nueva != salida) Apuntar(nueva);
        }

        private void Olvidar()
        {
            quiere = salida = Vector2.zero;
            trabado = sinTeclas = 0f;
        }

        private void Apuntar(Vector2 hacia)
        {
            salida = hacia;
            flecha.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(hacia.y, hacia.x) * Mathf.Rad2Deg);
            // La flecha también es la tecla; al lado va la letra, con la que se haya elegido en Opciones.
            string letra = hacia.x < 0f ? "A" : hacia.x > 0f ? "D" : hacia.y > 0f ? "W" : "S";
            tecla.text = "<link=tecla>" + letra + "</link>";
        }

        private void Ubicar()
        {
            Vector3 cabeza = transform.position + Vector3.up;
            if (dibujo != null)
            {
                Bounds b = dibujo.bounds;
                cabeza = new Vector3(b.center.x, b.max.y, b.center.z);
            }
            Vector2 p = cam.WorldToScreenPoint(cabeza);
            float k = lienzo.scaleFactor;
            Rect vista = cam.pixelRect;
            p.x = Mathf.Clamp(p.x, vista.xMin + 115f * k, vista.xMax - 115f * k);
            p.y = Mathf.Clamp(p.y + 80f * k, vista.yMin + 130f * k, vista.yMax - 90f * k);
            raiz.position = p;
            float paso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            flecha.anchoredPosition = LugarFlecha + salida * (Vaiven * paso);
        }

        private void Construir()
        {
            var go = new GameObject("FlechaDeSalida");
            UIRuntime.Lienzo(go, 29); // debajo de los nombres de los objetos
            lienzo = go.GetComponent<Canvas>();
            raiz = UIRuntime.NuevoRect("Flecha", go.transform, Vector2.zero, Vector2.zero);
            grupo = raiz.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            // El mismo papel oscuro de la bolsa, con la flecha de los botones de la historia.
            UIRuntime.NuevaImagen("Papel", raiz, Vector2.zero, new Vector2(210f, 122f), ArteUI.Recurso(ArteUI.PestanaMochila));
            flecha = UIRuntime.NuevaImagen("Dibujo", raiz, LugarFlecha, new Vector2(80f, 80f), ArteUI.Recurso(ArteUI.FlechaSalida)).rectTransform;

            var raton = camara.GetComponent<RatonPrueba3D>();
            tecla = UIRuntime.NuevoTexto("Tecla", raiz, new Vector2(50f, 0f), new Vector2(100f, 60f), 38f, FontStyles.Bold,
                raton != null ? raton.Fuente : null);
            tecla.gameObject.AddComponent<MarcoTeclas>();
        }
    }
}
