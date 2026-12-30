using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Terror.Prueba3D
{
    /// <summary>
    /// Lo que hace la sombra de Luis con el fósforo encendido (2026-12-30): a veces le crecen
    /// cuernos y se estira, y desde el segundo fósforo gastado aparece al lado la sombra de alguien
    /// que no está. Son figuras invisibles que tapan la luz de verdad, así que la sombra cae sobre
    /// la pared y los muebles y tiembla con la llama. No avisa ni lo comenta nadie.
    /// </summary>
    public class SombraDeLuis3D : MonoBehaviour
    {
        [SerializeField] private LuisEnPlano3D luis;
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private CambioPared3D cambio;
        [SerializeField] private Material cuernos, figura;

        // En el dibujo de Luis la cabeza llega siempre arriba, casi al centro.
        private const float CabezaX = 0.005f, AnchoCuernos = 0.34f, AltoCuernos = 0.13f, Estiron = 0.1f;
        private const float AltoFigura = 1.3f;

        private MeshRenderer planoCuernos, planoFigura;
        private bool tocaCuernos;

        private void Start()
        {
            planoCuernos = Plano("Sombra_Cuernos", luis.Sombra.transform, cuernos);
            planoFigura = Plano("Sombra_Cuco", null, figura);
            StartCoroutine(Vigilar());
        }

        private static MeshRenderer Plano(string nombre, Transform padre, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = nombre;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            r.enabled = false;
            return r;
        }

        private static int Nivel => PresenciaManager.Instance != null ? PresenciaManager.Instance.Nivel : 0;

        private bool SeVe()
        {
            var fm = FosforoManager.Instance;
            return fm != null && fm.FuerzaLlama > 0.45f && !fm.PausadoPorInspeccion && !camara.Enfocada
                && !cambio.Cambiando && !PartidaPrueba3D.Ocupado;
        }

        // Cada vez más seguido: el primer fósforo da una sola oportunidad de notarlo.
        private static float Espera()
        {
            int n = Nivel;
            float s = n == 0 ? Random.Range(13f, 17f) : n == 1 ? Random.Range(8f, 12f) : Random.Range(5f, 9f);
            var cuarzo = PeligroCuarzo.Instance;
            return cuarzo != null && cuarzo.Valor > 0.7f ? s * 0.6f : s;
        }

        private IEnumerator Vigilar()
        {
            while (true)
            {
                float falta = Espera();
                while (falta > 0f)
                {
                    if (SeVe()) falta -= Time.deltaTime;
                    yield return null;
                }
                if (Nivel >= 2 && !tocaCuernos) yield return AlguienAlLado();
                else yield return Cuernos();
                tocaCuernos = !tocaCuernos;
            }
        }

        private IEnumerator Cuernos()
        {
            float dura = 1.4f + 0.5f * Nivel;
            yield return Mover(0.9f, dura, 0.35f, p =>
            {
                luis.Estirar = Estiron * p;
                planoCuernos.enabled = p > 0.01f && luis.Sombra.enabled;
                planoCuernos.transform.localPosition = new Vector3(CabezaX, 0.46f + AltoCuernos * 0.5f * p, 0f);
                planoCuernos.transform.localScale = new Vector3(AnchoCuernos, Mathf.Max(0.001f, AltoCuernos * p), 1f);
            });
        }

        // Sube desde el piso, del lado con más pared, y se queda junto a la de Luis.
        private IEnumerator AlguienAlLado()
        {
            float lado = transform.position.x > 0f ? -1f : 1f;
            yield return Mover(1.3f, 1.8f, 0.5f, p =>
            {
                planoFigura.enabled = p > 0.01f && luis.Sombra.enabled;
                float x = transform.position.x + lado * Mathf.Lerp(0.25f, 0.42f, p);
                planoFigura.transform.position = new Vector3(x, AltoFigura * (p - 0.5f), transform.position.z + 0.12f);
                planoFigura.transform.localScale = new Vector3(AltoFigura * 0.5f, AltoFigura, 1f);
            });
        }

        // Va de 0 a 1, se queda y vuelve. Si la luz se va antes, termina ahí mismo.
        private IEnumerator Mover(float subir, float quedarse, float bajar, System.Action<float> poner)
        {
            float p = 0f, quieto = 0f;
            while (SeVe() && quieto < quedarse)
            {
                p = Mathf.MoveTowards(p, 1f, Time.deltaTime / subir);
                if (p >= 1f) quieto += Time.deltaTime;
                poner(Mathf.SmoothStep(0f, 1f, p));
                yield return null;
            }
            while (p > 0f && SeVe())
            {
                p = Mathf.MoveTowards(p, 0f, Time.deltaTime / bajar);
                poner(Mathf.SmoothStep(0f, 1f, p));
                yield return null;
            }
            poner(0f);
        }
    }
}
