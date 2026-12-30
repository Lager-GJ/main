using System.Collections.Generic;
using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// Una sombra de la pared (hierbas, un florero, ropa) que en la oscuridad se deforma de a poco
    /// en una cara. Con luz encima vuelve a ser lo que era y se deshace: al encender un fósforo
    /// cerca, o al acercarse con uno encendido (2026-12-30, pedido de David). Solo asusta: no
    /// cambia el cuarzo ni la Presencia.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class SombraConCara3D : MonoBehaviour
    {
        [Tooltip("Desde cuántos fósforos gastados aparece (0 = desde el principio).")]
        [SerializeField] private int desdeNivel;
        [Tooltip("Segundos a oscuras antes de empezar a cambiar.")]
        [SerializeField] private float espera = 4f;

        private const float LuzQueLaDeshace = 0.02f; // ver LuzFosforo3D.Alumbra
        private const float SegundosCambio = 3.2f, SegundosVuelta = 0.45f, SegundosCara = 9f;

        private static readonly int Cambio = Shader.PropertyToID("_Cambio"), Fuerza = Shader.PropertyToID("_Fuerza"),
            Semilla = Shader.PropertyToID("_Semilla"), Brillo = Shader.PropertyToID("_Brillo");
        private static readonly List<SombraConCara3D> activas = new List<SombraConCara3D>();

        private MeshRenderer dibujo;
        private MaterialPropertyBlock bloque;
        private PartidaPrueba3D partida;
        private float aOscuras, cambio, fuerza;

        /// <summary>0 = la sombra de siempre, 1 = la cara entera.</summary>
        public float Cara => cambio;

        private void Awake()
        {
            dibujo = GetComponent<MeshRenderer>();
            bloque = new MaterialPropertyBlock();
            partida = FindFirstObjectByType<PartidaPrueba3D>();
            dibujo.enabled = false;
        }

        // Al volver a entrar a la pared empieza otra vez como una sombra cualquiera.
        private void OnEnable()
        {
            aOscuras = cambio = fuerza = 0f;
            activas.Add(this);
        }

        private void OnDisable() => activas.Remove(this);

        /// <summary>Hay una sombra a la vista a menos de esa distancia (en metros, de lado).</summary>
        public static bool HayCerca(float x, float distancia)
        {
            foreach (var s in activas)
                if (s.fuerza > 0.05f && Mathf.Abs(s.transform.position.x - x) < distancia) return true;
            return false;
        }

        private void Update()
        {
            int nivel = PresenciaManager.Instance != null ? PresenciaManager.Instance.Nivel : 0;
            bool puede = partida != null && partida.YaTieneFosforos && nivel >= desdeNivel;
            float luz = LuzFosforo3D.Instancia != null ? LuzFosforo3D.Instancia.Alumbra(transform.position) : 0f;
            bool alumbrada = luz > LuzQueLaDeshace;

            aOscuras = alumbrada || !puede ? 0f : aOscuras + Time.deltaTime * (1f + 0.35f * nivel);
            // La cara mira un rato, vuelve a ser sombra y empieza de nuevo.
            if (aOscuras > espera + SegundosCambio + SegundosCara) aOscuras = 0f;
            bool cara = aOscuras > espera;
            cambio = Mathf.MoveTowards(cambio, cara ? 1f : 0f, Time.deltaTime / (cara ? SegundosCambio : SegundosVuelta));

            // Primero vuelve a su forma y recién después se deshace: así se ve que era una sombra.
            float destino = !puede ? 0f : alumbrada && cambio <= 0.02f ? 0f : 1f;
            fuerza = Mathf.MoveTowards(fuerza, destino, Time.deltaTime / (destino > fuerza ? 2.5f : 0.8f));

            dibujo.enabled = fuerza > 0.001f;
            if (!dibujo.enabled) return;
            bloque.SetFloat(Cambio, Mathf.SmoothStep(0f, 1f, cambio));
            bloque.SetFloat(Fuerza, fuerza);
            // Con un fósforo encendido, las de los rincones oscuros se adivinan apenas.
            bloque.SetFloat(Brillo, LuzFosforo3D.Instancia != null ? Mathf.Lerp(0.55f, 1f, LuzFosforo3D.Instancia.Vista) : 1f);
            bloque.SetFloat(Semilla, espera * 3.7f + transform.position.x * 5f);
            dibujo.SetPropertyBlock(bloque);
        }
    }
}
