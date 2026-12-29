using Terror.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Terror.Prueba3D
{
    /// <summary>
    /// El arranque de la partida en 3D y cuándo el cuarto no atiende.
    /// </summary>
    public class PartidaPrueba3D : MonoBehaviour
    {
        [SerializeField] private ObjetoRecogible fosforos;

        /// <summary>Hay pausa, tarjeta, inventario, pantalla final o algo abierto encima.</summary>
        public static bool Ocupado
        {
            get
            {
                if (Time.timeScale == 0f) return true;
                if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return true;
                var panel = PanelInspeccion.Instance;
                return panel != null && (panel.EstaAbierto || panel.HayCapaAbierta || panel.CierreBloqueado); // CierreBloqueado: se abre la lata
            }
        }

        /// <summary>El mouse está sobre un botón o una tarjeta de la interfaz.</summary>
        public static bool SobreLaInterfaz => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private TutorialSecuencial tutorial;

        /// <summary>Luis ya tiene la caja (también al reintentar: se empieza con ella, sin cajón ni tutorial).</summary>
        public bool YaTieneFosforos { get; private set; }

        private System.Collections.IEnumerator Start()
        {
            yield return null; // que el tutorial y los fósforos terminen su Start

            tutorial = FindFirstObjectByType<TutorialSecuencial>();
            if (!InicioCuarto.OmitirTutorial)
            {
                FosforoManager.Instance?.HabilitarEncendido(false);
                yield break; // los entrega el velador
            }
            InicioCuarto.OmitirTutorial = false;
            if (tutorial != null) tutorial.Omitir();
            EntregarFosforos();
        }

        public void EntregarFosforos()
        {
            YaTieneFosforos = true;
            if (fosforos != null) fosforos.Recoger();
            if (tutorial != null) tutorial.SinPrimerPlanoInicial(); // después: recoger lo reinicia
            FosforoManager.Instance?.HabilitarEncendido(true);
        }
    }
}
