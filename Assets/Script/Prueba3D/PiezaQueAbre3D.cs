using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>PRUEBA 3D (2026-12-21). Una puerta que gira o un cajón que sale. Lo mueve ArmarioPrueba3D.</summary>
    public class PiezaQueAbre3D : MonoBehaviour
    {
        [SerializeField] private Vector3 giroAbierta;
        [SerializeField] private Vector3 corridaAbierta;
        [SerializeField] private float segundos = 0.8f;

        private Vector3 lugar;
        private float t;

        public bool Abierta { get; set; }

        /// <summary>Con cerradura, el primer clic la prueba (ArmarioPrueba3D).</summary>
        public Cerradura Cerradura => GetComponent<Cerradura>();

        /// <summary>0 = cerrada, 1 = abierta del todo.</summary>
        public float Avance => t;

        public void Abrir() => Abierta = true;

        /// <summary>Cuánto queda abierta aunque esté "cerrada" (0 a 1): el Cuco.</summary>
        public float Entornada { get; set; }

        private void Awake() => lugar = transform.localPosition;

        private void Update()
        {
            float destino = Abierta ? 1f : Entornada;
            if (Mathf.Approximately(t, destino)) return;
            t = Mathf.MoveTowards(t, destino, Time.deltaTime / segundos);
            float e = Mathf.SmoothStep(0f, 1f, t);
            transform.localRotation = Quaternion.Euler(giroAbierta * e);
            transform.localPosition = lugar + corridaAbierta * e;
        }
    }
}
