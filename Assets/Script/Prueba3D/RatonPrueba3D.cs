using TMPro;
using Terror.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21, pedido de David). El mouse en el cuarto:
    ///  - Pasa sobre un objeto que se puede revisar y Luis está cerca: el objeto se marca y su
    ///    nombre aparece junto al mouse. Clic: Luis camina hasta él y lo revisa.
    ///  - Clic en un objeto lejano: Luis camina hasta él (al llegar ya se marca).
    ///  - Clic en el piso: Luis camina hasta ahí.
    /// Con la cámara acercada (el armario) no hace nada: los clics son de esa vista.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RatonPrueba3D : MonoBehaviour
    {
        [SerializeField] private MovimientoLuis3D luis;
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private TMP_FontAsset fuente;

        private Camera cam;
        private Interactuable3D marcado;
        private TextMeshProUGUI etiqueta;
        private Canvas lienzo;
        private const float Separacion = 30f;
        private const float AltoHud = 130f; // la bolsa, los fósforos y el objetivo
        private Renderer dibujoLuis;
        private int lugarEtiqueta; // el último lugar elegido, para que el nombre no salte

        public TMP_FontAsset Fuente => fuente;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            CrearEtiqueta();
        }

        private void Update()
        {
            var raton = Mouse.current;
            if (raton == null || PartidaPrueba3D.Ocupado || PartidaPrueba3D.SobreLaInterfaz || (camara != null && camara.Enfocada))
            {
                Marcar(null);
                return;
            }

            Vector2 pos = raton.position.ReadValue();
            Ray rayo = cam.ScreenPointToRay(pos);
            Interactuable3D bajo = null;
            if (Physics.Raycast(rayo, out RaycastHit golpe, 20f)) // los obstáculos invisibles están en Ignore Raycast
                bajo = golpe.collider.GetComponentInParent<Interactuable3D>();

            bool sePuede = bajo != null && bajo.SePuedeMarcar(luis);
            Marcar(sePuede ? bajo : null);
            if (sePuede) Rotular(bajo);
            // Mientras Luis habla, el nombre no se escribe encima de la frase.
            etiqueta.enabled = marcado != null && !CartelNarrativa.Instancia.Hablando;

            if (!raton.leftButton.wasPressedThisFrame) return;
            if (bajo != null)
            {
                var objeto = bajo;
                if (sePuede) luis.IrA(objeto.Llegada, () => objeto.Revisar(luis));
                else luis.IrA(objeto.Llegada);
            }
            else if (new Plane(Vector3.up, Vector3.zero).Raycast(rayo, out float d))
            {
                Vector3 p = rayo.GetPoint(d);
                luis.IrA(new Vector2(p.x, p.z));
            }
        }

        private void Marcar(Interactuable3D nuevo)
        {
            if (nuevo == marcado) return;
            if (marcado != null) marcado.Marcar(false);
            marcado = nuevo;
            if (marcado != null) marcado.Marcar(true);
            etiqueta.text = marcado != null ? marcado.Etiqueta : "";
            etiqueta.enabled = marcado != null;
            lugarEtiqueta = 0;
        }

        // El objeto ya se ilumina solo; debajo va su nombre. Si ahí está Luis, va arriba del
        // objeto o al costado de Luis: escrito sobre él no se leía (video del 29/12).
        private void Rotular(Interactuable3D objeto)
        {
            Bounds b = objeto.Limites;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 esquina = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = cam.WorldToScreenPoint(esquina);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Rect vista = cam.pixelRect;
            min = Vector2.Max(min, vista.min);
            max = Vector2.Min(max, vista.max);
            float k = lienzo.scaleFactor;
            if (etiqueta.text != objeto.Etiqueta) etiqueta.text = objeto.Etiqueta;

            Vector2 tamano = new Vector2(etiqueta.preferredWidth + 16f, 44f) * k;
            Rect zonaLuis = EnPantalla(tamano);
            float centro = Mathf.Clamp((min.x + max.x) * 0.5f, vista.xMin + tamano.x * 0.5f, vista.xMax - tamano.x * 0.5f);
            float abajo = Mathf.Max(min.y - Separacion * k, 30f * k);
            bool izquierda = centro < zonaLuis.center.x;
            var lugares = new[]
            {
                new Vector2(centro, abajo),
                new Vector2(centro, max.y + Separacion * k),
                new Vector2(izquierda ? zonaLuis.xMin : zonaLuis.xMax, abajo),
                new Vector2(izquierda ? zonaLuis.xMax : zonaLuis.xMin, abajo),
            };
            // Para volver a un lugar mejor pide un poco más de espacio: así no va y viene.
            bool Sirve(Vector2 p, float extra) => (p.x <= zonaLuis.xMin - extra || p.x >= zonaLuis.xMax + extra || p.y <= zonaLuis.yMin - extra || p.y >= zonaLuis.yMax + extra)
                && p.x - tamano.x * 0.5f >= vista.xMin - 1f && p.x + tamano.x * 0.5f <= vista.xMax + 1f && p.y <= vista.yMax - AltoHud * k;
            int mejor = System.Array.FindIndex(lugares, p => Sirve(p, 0f));
            if (!Sirve(lugares[lugarEtiqueta], 0f)) lugarEtiqueta = Mathf.Max(0, mejor);
            else if (mejor < lugarEtiqueta && Sirve(lugares[mejor], 25f * k)) lugarEtiqueta = mejor;
            etiqueta.rectTransform.position = lugares[lugarEtiqueta];
        }

        // Dónde no puede caer el centro del nombre: el dibujo de Luis más medio nombre por lado.
        private Rect EnPantalla(Vector2 nombre)
        {
            if (dibujoLuis == null) dibujoLuis = luis.transform.Find("Luis_Dibujo").GetComponent<Renderer>();
            Bounds b = dibujoLuis.bounds;
            Vector2 abajo = cam.WorldToScreenPoint(new Vector3(b.center.x, b.min.y, b.center.z));
            Vector2 arriba = cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.center.z));
            float alto = arriba.y - abajo.y, medio = alto * 0.29f; // hasta la mano que lleva el fósforo
            return Rect.MinMaxRect(abajo.x - medio - nombre.x * 0.5f, abajo.y - nombre.y * 0.5f,
                abajo.x + medio + nombre.x * 0.5f, arriba.y + nombre.y * 0.5f);
        }

        private void CrearEtiqueta()
        {
            var go = new GameObject("EtiquetaMouse", typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            lienzo = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var esc = go.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1920f, 1080f);
            esc.matchWidthOrHeight = 0.5f;

            var t = new GameObject("Texto", typeof(RectTransform));
            t.transform.SetParent(go.transform, false);
            etiqueta = t.AddComponent<TextMeshProUGUI>();
            if (fuente != null) etiqueta.font = fuente;
            etiqueta.fontSize = 34f;
            etiqueta.alignment = TextAlignmentOptions.Center;
            etiqueta.color = ArteUI.TextoClaro;
            etiqueta.raycastTarget = false;
            etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
            etiqueta.rectTransform.sizeDelta = new Vector2(600f, 60f);
            ArteUI.Sombra(etiqueta);
            etiqueta.enabled = false;
        }
    }
}
