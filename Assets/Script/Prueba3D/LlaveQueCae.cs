using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// La llave del neceser (pedido de David, 25/12): al abrirse el candado cae del tocador al
    /// piso, rebota y ahí queda hasta que Luis la recoge con un clic (TomarPrueba3D). En la
    /// escena está puesta donde termina; este componente la trae desde 'salida'.
    /// </summary>
    public class LlaveQueCae : MonoBehaviour
    {
        [Tooltip("De dónde sale, en el mundo (el frente del neceser).")]
        [SerializeField] private Vector3 salida;
        [SerializeField] private float segundosCaida = 0.45f;
        [SerializeField] private float segundosRebote = 0.28f;
        [SerializeField] private float altoRebote = 0.14f;

        private Vector3 lugar;
        private Quaternion acostada;
        private Collider zona;
        private float t;

        private void Awake()
        {
            lugar = transform.position;
            acostada = transform.rotation;
            zona = GetComponent<Collider>();
            zona.enabled = false; // se recoge del piso, no en el aire
            Mover();
        }

        /// <summary>Lo llama el candado al acertar. Si Luis ya se fue de la pared, cae cuando vuelva.</summary>
        public void Caer() => gameObject.SetActive(true);

        private void Update()
        {
            t += Time.deltaTime;
            Mover();
            if (t < segundosCaida + segundosRebote) return;
            zona.enabled = true;
            enabled = false;
        }

        private void Mover()
        {
            // Recorre el 85 % de la distancia cayendo y el resto en el rebote.
            float cae = Mathf.Clamp01(t / segundosCaida), rebota = Mathf.Clamp01((t - segundosCaida) / segundosRebote);
            Vector3 p = Vector3.Lerp(salida, lugar, cae * 0.85f + rebota * 0.15f);
            p.y = Mathf.Lerp(salida.y, lugar.y, cae * cae) + Mathf.Sin(rebota * Mathf.PI) * altoRebote;
            // Sale de pie, gira de frente a la cámara (de espaldas el dibujo no se ve) y queda acostada.
            float parada = cae < 1f ? -90f * (1f - cae * cae * cae) : -25f * Mathf.Sin(rebota * Mathf.PI);
            float vuelta = -270f * (1f - cae) + 20f * Mathf.Sin(rebota * Mathf.PI);
            transform.SetPositionAndRotation(p, Quaternion.Euler(parada, 0f, 0f) * Quaternion.Euler(0f, vuelta, 0f) * acostada);
        }
    }
}
