using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento del niño solo en el eje horizontal (izquierda/derecha), como en los
/// point & click clásicos de una sola habitación: el personaje camina por el piso
/// del cuarto de un lado a otro, no se mueve verticalmente en el mundo.
/// </summary>
public class NinoController : MonoBehaviour
{
    [Tooltip("Velocidad de caminata en unidades por segundo.")]
    [SerializeField] private float velocidad = 3f;

    [Header("Límites del cuarto (eje X)")]
    [Tooltip("Posición X más a la izquierda a la que puede llegar el niño. Ajústalo al borde izquierdo del fondo/room cuando llegue el arte final.")]
    [SerializeField] private float limiteIzquierdo = -4f;

    [Tooltip("Posición X más a la derecha a la que puede llegar el niño. Ajústalo al borde derecho del fondo/room cuando llegue el arte final.")]
    [SerializeField] private float limiteDerecho = 4f;

    [Tooltip("Opcional: Animator del niño. Puede quedar vacío mientras no haya animaciones listas.")]
    [SerializeField] private Animator animator;

    /// <summary>
    /// Se dispara cuando Luis camina contra un límite: -1 = izquierdo, 1 = derecho.
    /// Lo usa ParedesCuarto para pasar a la pared siguiente.
    /// </summary>
    public event System.Action<int> OnEmpujaBorde;

    /// <summary>Mientras es true Luis no camina (por ejemplo, durante el fundido entre paredes).</summary>
    public bool Bloqueado { get; set; }

    /// <summary>Hacia dónde mira Luis: 1 = derecha, -1 = izquierda. AspectoLuis elige el dibujo con esto.</summary>
    public int Mirando { get; private set; } = 1;

    /// <summary>true mientras Luis camina.</summary>
    public bool Caminando { get; private set; }

    /// <summary>
    /// Con control externo, Luis no lee el teclado acá: otro script lo mueve (la prueba 3D,
    /// que camina también hacia el fondo) y avisa con IndicarMovimiento, para que AspectoLuis
    /// siga eligiendo el dibujo. Apagado por defecto: el juego 2D no cambia.
    /// </summary>
    public bool ControlExterno { get; set; }

    /// <summary>Lo usa el control externo. mirando: 1 derecha, -1 izquierda, 0 = no cambia.</summary>
    public void IndicarMovimiento(bool caminando, int mirando)
    {
        Caminando = caminando;
        if (mirando != 0) Mirando = mirando > 0 ? 1 : -1;
        if (animator != null && animator.enabled)
            animator.SetBool("EstaCaminando", caminando);
    }

    /// <summary>Cambia los límites del cuarto (cada pared tiene los suyos).</summary>
    public void SetLimites(float izquierdo, float derecho)
    {
        limiteIzquierdo = izquierdo;
        limiteDerecho = derecho;
    }

    /// <summary>Lleva a Luis a otra X al instante, sin caminar (también mueve su Rigidbody2D).</summary>
    public void Teletransportar(float x)
    {
        Vector3 p = new Vector3(x, transform.position.y, transform.position.z);
        transform.position = p;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = p;
    }

    private void Awake()
    {
        // Se desvanece mientras se mira algo de cerca (2026-11-17).
        if (GetComponent<Terror.LuisEnPrimerPlano>() == null)
            gameObject.AddComponent<Terror.LuisEnPrimerPlano>();

        // Auto-asignamos el Animator si se nos olvidó arrastrarlo en el inspector
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            // Si el Animator está en un GameObject hijo (como un Sprite), usaríamos:
            // animator = GetComponentInChildren<Animator>();
        }
    }
    private void Update()
    {
        if (ControlExterno) return;

        // Con una ventana de objeto abierta el fósforo está pausado por inspección:
        // el niño no camina mientras el jugador lee, o tendría ventaja sobre la Presencia.
        if (Bloqueado || (FosforoManager.Instance != null && FosforoManager.Instance.PausadoPorInspeccion))
        {
            Mover(0f); // también apaga la animación de caminar
            return;
        }

        float direccionX = LeerDireccionX();
        Mover(direccionX);
    }

    private float LeerDireccionX()
    {
        if (Keyboard.current == null)
            return 0f;

        float x = 0f;

        // Teclas elegidas en Opciones → Controles (A/D por defecto) o las flechas.
        if (Terror.Controles.Mantenida(Terror.Accion.Izquierda))
            x -= 1f;
        if (Terror.Controles.Mantenida(Terror.Accion.Derecha))
            x += 1f;

        return x;
    }

    private void Mover(float direccionX)
    {
        bool caminando = direccionX != 0f;

        if (caminando)
        {
            float nuevaX = transform.position.x + direccionX * velocidad * Time.deltaTime;

            // Clamp: no dejamos que el niño camine más allá de los bordes del cuarto.
            nuevaX = Mathf.Clamp(nuevaX, limiteIzquierdo, limiteDerecho);

            // Llegó al borde y sigue empujando hacia afuera: avisamos (cambio de pared).
            if ((direccionX < 0f && nuevaX <= limiteIzquierdo) || (direccionX > 0f && nuevaX >= limiteDerecho))
                OnEmpujaBorde?.Invoke(direccionX < 0f ? -1 : 1);

            transform.position = new Vector3(nuevaX, transform.position.y, transform.position.z);

            // Ya no se voltea el sprite con escala negativa (2026-12-05): el arte tiene dibujos
            // propios para la izquierda y AspectoLuis elige el cuadro según Mirando.
            Mirando = direccionX < 0f ? -1 : 1;
        }

        Caminando = caminando;

        if (animator != null && animator.enabled)
            animator.SetBool("EstaCaminando", caminando);
    }
}