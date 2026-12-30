using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21). La luz 3D del fósforo: sigue a FosforoManager (misma curva
    /// 70/20/10, mismo enrojecimiento) y tiembla un poco, así las sombras se mueven.
    /// FosforoManager no se toca: ya publica FuerzaLlama y RojezLlama.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LuzFosforo3D : MonoBehaviour
    {
        [Tooltip("La punta del fósforo dibujado (AspectoLuis la mueve con cada cuadro).")]
        [SerializeField] private Transform punta;
        [Tooltip("Desde la punta: hacia la cámara y un poco arriba. Más cerca de Luis = su sombra y las de los objetos más grandes.")]
        [SerializeField] private Vector3 desdeLaPunta = new Vector3(0f, 0.25f, -0.5f);
        [SerializeField] private float intensidad = 11f;
        [SerializeField] private Color color = new Color(1f, 0.72f, 0.42f);
        [SerializeField] private Color colorAlMorir = new Color(1f, 0.55f, 0.3f);
        [SerializeField, Range(0f, 0.5f)] private float temblorLuz = 0.12f;
        [Tooltip("Cuánto se mueve la llama (metros).")]
        [SerializeField] private float temblorLugar = 0.04f;

        private Light luz;
        private Vector3 lugar;
        private bool prendida;

        // Con la llama delante, lo que queda fuera de su luz se ve casi negro; al apagarse, los
        // ojos se acostumbran de a poco a la oscuridad (2026-12-30).
        private const float FondoConLlama = 0.22f, SegundosEnAcostumbrarse = 5f;
        private Color fondo;
        private float vista = 1f;

        public static LuzFosforo3D Instancia { get; private set; }

        /// <summary>1 = la vista ya se acostumbró a la oscuridad; baja con la llama encendida.</summary>
        public float Vista => vista;

        /// <summary>Fuerza de la llama cuando no hay FosforoManager (el menú de inicio).</summary>
        public float FuerzaFija { get; set; }

        private void Awake()
        {
            luz = GetComponent<Light>();
            Instancia = this;
        }

        private void Start() => fondo = RenderSettings.ambientLight; // en Awake todavía puede ser la de la escena anterior

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        /// <summary>Cuánta luz del fósforo llega a ese punto: 1 = a un metro de la llama entera, 0 = nada.</summary>
        public float Alumbra(Vector3 punto)
        {
            if (!luz.enabled) return 0f;
            float d2 = Mathf.Max(0.01f, (punto - transform.position).sqrMagnitude), r = d2 / (luz.range * luz.range);
            float borde = Mathf.Clamp01(1f - r * r); // la misma caída que usa URP
            return luz.intensity / intensidad * borde * borde / d2;
        }

        private void AcostumbrarLaVista(float fuerza)
        {
            bool llama = fuerza > 0.25f;
            vista = Mathf.MoveTowards(vista, llama ? FondoConLlama : 1f, Time.deltaTime / (llama ? 0.4f : SegundosEnAcostumbrarse));
            RenderSettings.ambientLight = fondo * vista;
        }

        private void LateUpdate()
        {
            var fm = FosforoManager.Instance;
            float fuerza = fm != null ? fm.FuerzaLlama : FuerzaFija;
            AcostumbrarLaVista(fuerza);
            luz.enabled = fuerza > 0.001f;
            if (!luz.enabled) { prendida = false; return; }

            Vector3 destino = punta.position + desdeLaPunta;
            lugar = prendida ? Vector3.Lerp(lugar, destino, 1f - Mathf.Exp(-10f * Time.deltaTime)) : destino;
            prendida = true;

            float t = Time.time * 7f;
            float suave = Preferencias.ReducirDestellos ? 0.25f : 1f;
            Vector3 ruido = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f);
            transform.position = lugar + ruido * (2f * temblorLugar * suave);
            float presencia = fm == null ? 0f : fm.FuerzaParpadeo * Mathf.PerlinNoise(Time.time * 12f, 0.37f); // como en el 2D
            luz.intensity = intensidad * fuerza * (1f - temblorLuz * suave * Mathf.PerlinNoise(t, 9.1f)) * (1f - presencia);
            luz.color = Color.Lerp(color, colorAlMorir, fm != null ? fm.RojezLlama : 0f);
        }
    }
}
