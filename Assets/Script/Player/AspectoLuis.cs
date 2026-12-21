using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El dibujo de Luis según lo que lleva en las manos y hacia dónde mira (2026-12-05).
    /// Reemplaza al Animator: elige el cuadro del SpriteRenderer a mano.
    ///
    /// Tres juegos de dibujos, cada uno con reposo y caminata, mirando a la derecha y a la izquierda
    /// (los de la izquierda son dibujos propios, ya no se voltea el sprite):
    ///  - sinNada:    manos vacías, antes de recoger la caja de fósforos.
    ///  - conCaja:    con la caja de fósforos en la mano y sin fósforo encendido.
    ///  - conFosforo: con un fósforo encendido (FosforoManager.Encendido).
    ///
    /// La caminata tiene 4 cuadros que se repiten: rodilla derecha, paso abierto, rodilla izquierda,
    /// paso abierto. En el reposo se ve el dibujo estático.
    ///
    /// También mueve con cada cuadro lo que va pegado al dibujo:
    ///  - el collar de cuarzo (CollarCuarzo): la cabeza cambia de lugar entre mirar a la derecha y a
    ///    la izquierda, y al caminar el cuerpo baja un poco en los pasos abiertos;
    ///  - la luz y el círculo del fósforo (hijos de Luis), que van en la punta de la llama dibujada.
    /// Las medidas salen de los dibujos de 4000 x 4000 (100 píxeles = 1 unidad, origen en el centro).
    /// </summary>
    public class AspectoLuis : MonoBehaviour
    {
        [System.Serializable]
        public class Juego
        {
            [Tooltip("Reposo mirando a la derecha.")]
            public Sprite reposoDerecha;
            [Tooltip("4 cuadros: rodilla derecha, abierto derecho, rodilla izquierda, abierto izquierdo.")]
            public Sprite[] caminarDerecha = new Sprite[4];
            [Tooltip("Reposo mirando a la izquierda.")]
            public Sprite reposoIzquierda;
            [Tooltip("4 cuadros: rodilla derecha, abierto derecho, rodilla izquierda, abierto izquierdo.")]
            public Sprite[] caminarIzquierda = new Sprite[4];
        }

        [Header("Dibujos")]
        [SerializeField] private Juego sinNada = new Juego();
        [SerializeField] private Juego conCaja = new Juego();
        [SerializeField] private Juego conFosforo = new Juego();

        [Tooltip("Marcar si Luis ya trae la caja de fósforos al empezar (por ejemplo, en el cuarto 2). " +
                 "Si no, la toma al recoger el primer objeto del cuarto, que es la caja.")]
        [SerializeField] private bool empiezaConCaja;
        [Tooltip("Cuadros por segundo de la caminata.")]
        [SerializeField] private float cuadrosPorSegundo = 10f;

        [Header("Collar (unidades del dibujo; 100 px = 1)")]
        [Tooltip("Dónde cuelga la argolla con Luis quieto mirando a la derecha.")]
        [SerializeField] private Vector2 collarDerecha = new Vector2(-0.45f, 10f);
        [Tooltip("Dónde cuelga la argolla con Luis quieto mirando a la izquierda.")]
        [SerializeField] private Vector2 collarIzquierda = new Vector2(0f, 10f);
        [Tooltip("Cuánto se corre el collar al caminar mirando a la izquierda (el cuerpo queda más a la derecha en esos dibujos).")]
        [SerializeField] private Vector2 collarCaminandoIzquierda = new Vector2(1.4f, 0f);
        [Tooltip("Cuánto se corre el collar en los pasos abiertos (el cuerpo baja un poco).")]
        [SerializeField] private Vector2 collarPasoAbierto = new Vector2(0f, -0.16f);

        [Header("Punta del fósforo (solo con fósforo encendido)")]
        [Tooltip("Hijos de Luis que siguen la llama: la luz del fósforo y su círculo.")]
        [SerializeField] private Transform[] seguirPunta;
        [Tooltip("Centro de la llama mirando a la derecha: 4 cuadros de caminata y el reposo (el último).")]
        [SerializeField] private Vector2[] puntaDerecha =
        {
            new Vector2(4.83f, 11.92f), new Vector2(4.58f, 11.61f), new Vector2(4.58f, 11.57f),
            new Vector2(4.65f, 11.54f), new Vector2(4.79f, 12.26f),
        };
        [Tooltip("Centro de la llama mirando a la izquierda: 4 cuadros de caminata y el reposo (el último).")]
        [SerializeField] private Vector2[] puntaIzquierda =
        {
            new Vector2(-9.75f, 12.42f), new Vector2(-9.64f, 12.24f), new Vector2(-9.78f, 12.49f),
            new Vector2(-9.53f, 12.56f), new Vector2(-10.79f, 12.95f),
        };

        private SpriteRenderer dibujo;
        private NinoController nino;
        private CollarCuarzo collar;
        private bool tieneCaja;
        private float reloj;

        private void Awake()
        {
            dibujo = GetComponent<SpriteRenderer>();
            nino = GetComponent<NinoController>();
            collar = GetComponent<CollarCuarzo>();
            tieneCaja = empiezaConCaja;

            // Este componente elige los cuadros: si hubiera un Animator con clips, los pisaría.
            var animator = GetComponent<Animator>();
            if (animator != null) animator.enabled = false;

            // Ya no se voltea con escala negativa: la izquierda tiene sus propios dibujos.
            Vector3 escala = transform.localScale;
            escala.x = Mathf.Abs(escala.x);
            transform.localScale = escala;
        }

        private void OnEnable()
        {
            ObjetoRecogible.OnRecogido += AlRecoger;
        }

        private void OnDisable()
        {
            ObjetoRecogible.OnRecogido -= AlRecoger;
        }

        // El primer objeto que se recoge es la caja de fósforos de la mesita de noche.
        private void AlRecoger(ObjetoRecogible _)
        {
            tieneCaja = true;
        }

        private Juego ElegirJuego()
        {
            var fosforo = FosforoManager.Instance;
            if (fosforo != null && fosforo.Encendido) return conFosforo;
            // Si ya gastó un fósforo es porque tiene la caja, aunque no se haya avisado el recogido.
            bool gastado = fosforo != null && fosforo.FosforosRestantes < fosforo.FosforosIniciales;
            return tieneCaja || gastado ? conCaja : sinNada;
        }

        private void Update()
        {
            if (dibujo == null) return;

            bool camina = nino != null && nino.Caminando;
            bool derecha = nino == null || nino.Mirando >= 0;

            if (camina) reloj += Time.deltaTime * Mathf.Max(0.1f, cuadrosPorSegundo);
            else reloj = 0f;
            int cuadro = camina ? (int)reloj % 4 : 4; // 0..3 caminata, 4 = reposo

            Juego juego = ElegirJuego();
            Sprite elegido = derecha
                ? (camina ? Cuadro(juego.caminarDerecha, cuadro) : juego.reposoDerecha)
                : (camina ? Cuadro(juego.caminarIzquierda, cuadro) : juego.reposoIzquierda);
            if (elegido != null) dibujo.sprite = elegido;

            MoverCollar(derecha, camina, cuadro);
            MoverPunta(juego, derecha, cuadro);
        }

        private static Sprite Cuadro(Sprite[] cuadros, int i)
        {
            return cuadros != null && i >= 0 && i < cuadros.Length ? cuadros[i] : null;
        }

        private void MoverCollar(bool derecha, bool camina, int cuadro)
        {
            if (collar == null) return;
            Vector2 p = derecha ? collarDerecha : collarIzquierda;
            if (camina)
            {
                if (!derecha) p += collarCaminandoIzquierda;
                if (cuadro == 1 || cuadro == 3) p += collarPasoAbierto;
            }
            collar.MoverA(p);
        }

        private void MoverPunta(Juego juego, bool derecha, int cuadro)
        {
            if (seguirPunta == null || juego != conFosforo) return;
            Vector2[] puntas = derecha ? puntaDerecha : puntaIzquierda;
            if (puntas == null || cuadro >= puntas.Length) return;

            Vector2 p = puntas[cuadro];
            foreach (var t in seguirPunta)
            {
                if (t == null) continue;
                t.localPosition = new Vector3(p.x, p.y, t.localPosition.z);
            }
        }
    }
}
