using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El peligro que marca el cuarzo (2026-12-21): sube mientras hay un fósforo encendido y
    /// baja a oscuras. El collar de Luis, el cuarzo de la pantalla y su barra leen este valor.
    ///
    /// Tres fósforos seguidos lo llenan. Si se llena, la Presencia encuentra a Luis y se pierde.
    /// Calmarlo no baja el nivel de la Presencia: ese sigue subiendo uno por fósforo consumido.
    ///
    /// Mientras se mira algo de cerca, en el inventario o en pausa no sube ni baja, igual que
    /// el fósforo (FosforoManager.PausadoPorInspeccion y Time.timeScale).
    ///
    /// Va en el mismo GameObject que FosforoManager y PresenciaManager.
    /// </summary>
    public class PeligroCuarzo : MonoBehaviour
    {
        public static PeligroCuarzo Instance { get; private set; }

        [Tooltip("Cuánto sube un fósforo quemado entero (1 = lo llena). Con 0.35, tres seguidos lo llenan.")]
        [SerializeField, Range(0f, 1f)] private float subidaPorFosforo = 0.35f;
        [Tooltip("Segundos a oscuras para pasar de lleno a vacío.")]
        [SerializeField] private float segundosParaCalmarse = 20f;
        [Tooltip("Segundos a oscuras antes de que empiece a calmarse: prender otro enseguida cuenta como seguido.")]
        [SerializeField] private float esperaAntesDeCalmarse = 2f;
        [Tooltip("Marcado: si se llena, se pierde. Desmarcado: solo cambia el color.")]
        [SerializeField] private bool pierdeAlLlenarse = true;

        private float tiempoAOscuras;
        private bool lleno;

        /// <summary>0 = en calma (gris), 1 = la Presencia lo encontró (rojo).</summary>
        public float Valor { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var fm = FosforoManager.Instance;
            if (fm == null || lleno || fm.PausadoPorInspeccion || fm.SinGastar) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return;

            if (fm.Encendido)
            {
                tiempoAOscuras = 0f;
                Valor = Mathf.Clamp01(Valor + subidaPorFosforo * Time.deltaTime / Mathf.Max(0.01f, fm.DuracionFosforo));
                if (Valor >= 1f && pierdeAlLlenarse)
                {
                    lleno = true;
                    if (PresenciaManager.Instance != null) PresenciaManager.Instance.EncontrarALuis();
                    else GameStateManager.Instance?.Perder();
                }
                return;
            }

            tiempoAOscuras += Time.deltaTime;
            if (tiempoAOscuras >= esperaAntesDeCalmarse)
                Valor = Mathf.MoveTowards(Valor, 0f, Time.deltaTime / Mathf.Max(0.01f, segundosParaCalmarse));
        }
    }
}
