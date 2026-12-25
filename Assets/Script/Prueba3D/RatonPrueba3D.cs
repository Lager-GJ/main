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
        }

        // El objeto ya se ilumina solo; debajo va su nombre.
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
            etiqueta.rectTransform.position = new Vector2((min.x + max.x) * 0.5f, Mathf.Max(min.y - Separacion * k, 30f * k));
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
