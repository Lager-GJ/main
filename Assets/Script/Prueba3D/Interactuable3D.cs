using TMPro;
using Terror.UI;
using UnityEngine;
using UnityEngine.Events;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21, pedido de David). Un objeto del cuarto que se puede revisar.
    /// Se marca (se ilumina y titila) cuando el mouse pasa por encima, Luis está cerca y hay
    /// un fósforo encendido. Con un clic, Luis camina hasta 'llegada' y recién ahí se revisa:
    /// dice uno de sus 'textos' y dispara 'alRevisar' (por ejemplo, acercar la cámara al armario).
    /// Necesita un collider (en él o en un hijo) para recibir el mouse.
    /// </summary>
    public class Interactuable3D : MonoBehaviour
    {
        [Tooltip("Lo que aparece junto al mouse, ej. \"Revisar el armario\".")]
        [SerializeField] private string etiqueta = "Revisar";
        [Tooltip("Dónde se para Luis para revisarlo (x de lado, y = distancia a la cámara).")]
        [SerializeField] private Vector2 llegada;
        [Tooltip("Desde qué distancia de 'llegada' (metros, en el piso) se marca.")]
        [SerializeField] private float distanciaParaMarcar = 1.6f;
        [TextArea(1, 3)]
        [SerializeField] private string[] textos;
        [SerializeField] private TMP_FontAsset fuente;
        [SerializeField] private UnityEvent alRevisar;
        [Tooltip("Color del objeto marcado (se multiplica por el dibujo).")]
        [SerializeField] private Color colorMarcado = new Color(1.3f, 1.22f, 1.08f, 1f);

        [Tooltip("Se puede tocar sin fósforo (el velador antes de tener la caja).")]
        [SerializeField] private bool sinLuz;

        [Tooltip("Opcional: con este objeto en la bolsa dice otra cosa (la llave del armario en el tocador).")]
        [SerializeField] private string idConObjeto;
        [SerializeField] private string textoConObjeto;

        private static readonly int Tinte = Shader.PropertyToID("_BaseColor");
        private Renderer[] renderers;
        private Color[] tintes; // el color propio de cada material (la madera lisa del armario es oscura)
        private MaterialPropertyBlock bloque;
        private bool marcado;
        private float brillo;
        private int siguienteTexto;

        public string Etiqueta { get => etiqueta; set => etiqueta = value; }
        public bool SinLuz { get => sinLuz; set => sinLuz = value; }

        /// <summary>La caja que ocupa el objeto en el mundo (para enmarcarlo en pantalla).</summary>
        public Bounds Limites
        {
            get
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                return b;
            }
        }
        public Vector2 Llegada => llegada;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            bloque = new MaterialPropertyBlock();
            tintes = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var m = renderers[i].sharedMaterial;
                tintes[i] = m != null && m.HasProperty(Tinte) ? m.GetColor(Tinte) : Color.white;
            }
        }

        public bool SePuedeMarcar(MovimientoLuis3D luis)
        {
            var fm = FosforoManager.Instance;
            if (!sinLuz && fm != null && !fm.PuedeInteractuar()) return false; // a oscuras no se ve nada
            return luis != null && Vector2.Distance(luis.Posicion, llegada) <= distanciaParaMarcar;
        }

        public void Marcar(bool si) => marcado = si;

        /// <summary>Lo que dice desde ahora (la tele encendida). Devuelve lo que decía antes.</summary>
        public string[] CambiarTextos(params string[] nuevos)
        {
            var antes = textos;
            textos = nuevos;
            siguienteTexto = 0;
            return antes;
        }

        // Al cambiar de pared la frase no se queda en pantalla.
        private void OnDisable() => CartelNarrativa.Soltar(this);

        public void Revisar(MovimientoLuis3D luis)
        {
            luis?.MirarHacia(transform.TransformPoint(CentroLocal()).x);
            var inventario = Inventario.Instance;
            if (inventario != null && inventario.Tiene(idConObjeto))
                CartelNarrativa.Instancia.Decir(this, textoConObjeto, fuente);
            else if (textos != null && textos.Length > 0)
                CartelNarrativa.Instancia.Decir(this, textos[siguienteTexto++ % textos.Length], fuente);
            alRevisar?.Invoke();
        }

        private Vector3 CentroLocal()
        {
            if (renderers == null || renderers.Length == 0) return Vector3.zero;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return transform.InverseTransformPoint(b.center);
        }

        private void LateUpdate()
        {
            float destino = marcado ? 1f : 0f;
            if (Mathf.Approximately(brillo, destino) && destino == 0f) return;
            brillo = Mathf.MoveTowards(brillo, destino, Time.unscaledDeltaTime / 0.15f);
            float titila = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f);
            Color c = Color.Lerp(Color.white, colorMarcado, brillo * titila);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                Color t = tintes[i] * c;
                t.a = tintes[i].a;
                r.GetPropertyBlock(bloque);
                bloque.SetColor(Tinte, t);
                r.SetPropertyBlock(bloque);
            }
        }
    }
}
