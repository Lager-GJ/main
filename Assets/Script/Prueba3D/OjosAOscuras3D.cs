using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// A oscuras el cuarzo se calma, pero algo mira (2026-12-30): cada tanto se abren unos ojos y
    /// cada vez están más cerca de Luis. Encender un fósforo los borra en el acto. Solo asustan:
    /// no suben la Presencia ni hacen perder.
    /// </summary>
    public class OjosAOscuras3D : MonoBehaviour
    {
        [SerializeField] private VistaCuco3D vista;
        [SerializeField] private Transform luis;

        // Píxeles del dibujo de la pared: distancia a Luis, ancho y altura. El último, sobre su cabeza.
        private static readonly Vector3[] Pasos =
        {
            new Vector3(430f, 30f, 200f), new Vector3(330f, 46f, 195f), new Vector3(230f, 68f, 195f),
            new Vector3(140f, 100f, 200f), new Vector3(0f, 150f, 205f),
        };
        private const float PrimeraEspera = 6f, Abrir = 0.5f, Mirar = 2.4f;

        private int paso;
        private float aOscuras, falta = PrimeraEspera;
        private SpriteRenderer ojos;
        private float mirando;
        private int pared;

        private void Update()
        {
            var fm = FosforoManager.Instance;
            bool oscuro = fm != null && !fm.Encendido && !fm.PausadoPorInspeccion && !vista.Ocupada && !PartidaPrueba3D.Ocupado
                && PresenciaManager.Instance != null && PresenciaManager.Instance.Nivel >= 1;

            if (ojos != null)
            {
                mirando += Time.deltaTime;
                if (!oscuro || vista.ParedActual != pared || mirando > Abrir + Mirar) { Cerrar(); return; }
                float a = Mathf.Clamp01(mirando / Abrir);
                bool parpadeo = mirando > 1.7f && mirando < 1.82f;
                ojos.color = new Color(1f, 1f, 1f, parpadeo ? 0f : a);
                return;
            }

            if (!oscuro) { aOscuras = 0f; return; }
            aOscuras += Time.deltaTime;
            // Los más cercanos llegan en silencio.
            if (paso >= 3 && falta - aOscuras < 1.2f) AudioManager.Callar(1.8f);
            if (aOscuras >= falta) Mostrar();
        }

        private void Mostrar()
        {
            Vector3 p = Pasos[paso];
            float z = luis.position.z + 0.06f; // apenas detrás de Luis, delante de los muebles
            float x = CamaraPared3D.FugaX + luis.position.x * CamaraPared3D.Focal / luis.position.z;
            float lado = x > 500f ? -1f : 1f;
            pared = vista.ParedActual;
            mirando = 0f;
            ojos = vista.Nuevo("ojos", CamaraPared3D.Punto(LugarLibre(x + lado * p.x, lado), p.z, z), p.y);
            ojos.color = Color.clear;
            // Después del último vuelven a cierta distancia: siempre sobre la cabeza dejaría de asustar.
            paso = paso < Pasos.Length - 1 ? paso + 1 : 2;
        }

        // Lejos de las sombras con cara: unos ojos encima de otra cara se leían como un error.
        private static float LugarLibre(float x, float lado)
        {
            foreach (float corrida in new[] { 0f, -80f, 80f, -150f, 150f, -220f, 220f })
            {
                float px = Mathf.Clamp(x + lado * corrida, 70f, 930f);
                if (!SombraConCara3D.HayCerca((px - CamaraPared3D.FugaX) * CamaraPared3D.Fondo / CamaraPared3D.Focal, 0.6f)) return px;
            }
            return Mathf.Clamp(x, 70f, 930f);
        }

        private void Cerrar()
        {
            Destroy(ojos.gameObject);
            ojos = null;
            aOscuras = 0f;
            falta = Random.Range(6f, 10f);
        }
    }
}
