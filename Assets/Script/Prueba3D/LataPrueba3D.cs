using Terror.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Terror.Prueba3D
{
    /// <summary>
    /// La lata dentro del cajón. Con el cajón cerrado queda agachada detrás del frente y no se toca: antes
    /// asomaba en el estante y se podía ganar sin la llave (video del 24/12). Al tocarla
    /// aparece en pantalla la lata del juego 2D (Cerradura + SecuenciaAperturaLata), con su
    /// temblor, el chiste y la victoria.
    /// </summary>
    public class LataPrueba3D : MonoBehaviour
    {
        [SerializeField] private Cerradura lataEnPantalla;
        [Tooltip("La frase del final: va por delante del velo.")]
        [SerializeField] private Transform chiste;
        [Tooltip("Metros que sobresale del cajón. Cerrado, la lata mide eso menos: hundirla asomaba por debajo.")]
        [SerializeField] private float sobresale = 0.24f;

        private bool abierta;
        private PiezaQueAbre3D cajon;
        private Collider zona;
        private Renderer dibujo;
        private Vector3 lugar;
        private float piso, alto; // borde de abajo y altura del dibujo, en su propio espacio

        private void Awake()
        {
            cajon = GetComponentInParent<PiezaQueAbre3D>();
            zona = GetComponent<Collider>();
            dibujo = GetComponent<Renderer>();
            lugar = transform.localPosition;
            var forma = GetComponent<MeshFilter>().sharedMesh.bounds;
            piso = forma.min.y;
            alto = forma.size.y;
            Acomodar();
        }

        private void Update() => Acomodar();

        // Sube a medida que el cajón sale, cuando ya pasó el estante de arriba.
        private void Acomodar()
        {
            float sale = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, cajon.Avance));
            float escala = Mathf.Lerp(1f - sobresale / alto, 1f, sale);
            transform.localScale = new Vector3(1f, escala, 1f);
            transform.localPosition = lugar + Vector3.up * (piso * (1f - escala)); // el piso no se mueve
            dibujo.enabled = cajon.Avance > 0.3f;
            zona.enabled = cajon.Abierta && cajon.Avance > 0.7f;
        }

        public void Abrir(ArmarioPrueba3D armario)
        {
            if (abierta || lataEnPantalla == null || !cajon.Abierta) return;
            var fm = FosforoManager.Instance;
            if (fm != null && !fm.PuedeInteractuar()) return;
            abierta = true;
            armario.Salir();
            fm?.PausarQuemado(this); // ya está: que no se apague mientras se abre
            CartelNarrativa.Instancia.Callar();
            PonerVelo();
            lataEnPantalla.gameObject.SetActive(true);
            lataEnPantalla.Intentar();
            gameObject.SetActive(false);
        }

        // El cuarto se oscurece detrás de la lata, así no parece flotar sobre la pared.
        private void PonerVelo()
        {
            var velo = UIRuntime.NuevaImagen("Velo_Lata", lataEnPantalla.transform.parent, Vector2.zero, new Vector2(8000f, 8000f), null);
            velo.color = new Color(0f, 0f, 0f, 0.8f);
            if (chiste != null) chiste.SetAsLastSibling();
            lataEnPantalla.transform.SetAsLastSibling();
            velo.CrossFadeAlpha(0f, 0f, true);
            velo.CrossFadeAlpha(1f, 0.5f, true);
        }
    }
}
