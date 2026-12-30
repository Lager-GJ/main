using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21). Luis sigue siendo un dibujo: AspectoLuis elige el cuadro como
    /// siempre y este componente lo copia a dos planos. Uno se ve y no recibe la luz (los
    /// dibujos con fósforo ya traen su luz pintada); el otro solo proyecta la sombra.
    /// </summary>
    public class LuisEnPlano3D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer origen;
        [SerializeField] private MeshRenderer dibujo;
        [SerializeField] private MeshRenderer sombra;
        [SerializeField] private CamaraPared3D camara;
        [SerializeField, Range(0f, 1f)] private float brilloAOscuras = 0.2f;
        [SerializeField, Range(0f, 2f)] private float brilloConLuz = 1f;
        [Tooltip("Tono de Luis con el fósforo encendido: cálido, como el cuarto.")]
        [SerializeField] private Color tonoConLuz = new Color(1f, 0.8f, 0.58f);
        [Tooltip("Tono de Luis cuando la llama se muere: rojizo, como el cuarto.")]
        [SerializeField] private Color tonoAlMorir = new Color(1f, 0.55f, 0.36f);
        [Tooltip("Tono de Luis a oscuras.")]
        [SerializeField] private Color tonoAOscuras = new Color(0.85f, 0.9f, 1f);

        private static readonly int Mapa = Shader.PropertyToID("_BaseMap"), Tinte = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock bloque;
        private float brillo, calor;
        private CollarCuarzo collar;
        private SpriteRenderer dibujoCollar;

        /// <summary>Fuerza de la llama cuando no hay FosforoManager (el menú de inicio).</summary>
        public float FuerzaFija { get; set; }

        /// <summary>La sombra crece hacia arriba este tanto (0 = como Luis). La usa SombraDeLuis3D.</summary>
        public float Estirar { get; set; }
        public MeshRenderer Sombra => sombra;

        private void Awake()
        {
            bloque = new MaterialPropertyBlock();
            brillo = brilloAOscuras;
        }

        // El collar es un sprite hijo que mueve CollarCuarzo: va apenas delante del plano de Luis.
        private void PonerCollar(bool visible)
        {
            if (collar == null) { collar = GetComponent<CollarCuarzo>(); return; }
            if (dibujoCollar == null)
            {
                var hijo = transform.Find("CollarCuarzo");
                if (hijo == null) return;
                dibujoCollar = hijo.GetComponent<SpriteRenderer>();
            }
            dibujoCollar.enabled = visible && collar.Puesto;
            Vector3 p = dibujoCollar.transform.position;
            p.z = transform.position.z - 0.01f;
            dibujoCollar.transform.position = p;
        }

        private void LateUpdate()
        {
            origen.enabled = false; // en 3D el SpriteRenderer solo sirve para saber qué cuadro toca
            bool visible = camara == null || !camara.Enfocada;
            dibujo.enabled = sombra.enabled = visible && origen.sprite != null;
            PonerCollar(visible);
            if (!dibujo.enabled) return;

            var fm = FosforoManager.Instance;
            float fuerza = fm != null ? fm.FuerzaLlama : FuerzaFija;
            float destino = Mathf.Lerp(brilloAOscuras, brilloConLuz, fuerza);
            brillo = Mathf.MoveTowards(brillo, destino, Time.deltaTime * 6f);

            Bounds b = origen.sprite.bounds;
            dibujo.transform.localPosition = sombra.transform.localPosition = b.center;
            dibujo.transform.localScale = sombra.transform.localScale = new Vector3(b.size.x, b.size.y, 1f);
            sombra.transform.localPosition += Vector3.up * (b.size.y * Estirar * 0.5f);
            sombra.transform.localScale = new Vector3(b.size.x, b.size.y * (1f + Estirar), 1f);
            bloque.SetTexture(Mapa, origen.sprite.texture);
            // Mientras haya llama, Luis toma su color; el tono frío es solo para la oscuridad.
            Color llama = Color.Lerp(tonoConLuz, tonoAlMorir, fm != null ? fm.RojezLlama : 0f);
            calor = Mathf.MoveTowards(calor, Mathf.Clamp01(fuerza / 0.15f), Time.deltaTime * 6f);
            Color tono = Color.Lerp(tonoAOscuras, llama, calor) * brillo;
            tono.a = 1f;
            bloque.SetColor(Tinte, tono);
            dibujo.SetPropertyBlock(bloque);
            sombra.SetPropertyBlock(bloque);
        }
    }
}
