using Terror.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Terror.Prueba3D
{
    /// <summary>
    /// El arranque de la partida en 3D y cuándo el cuarto no atiende. Por ahora (fase 2) Luis
    /// empieza con la caja de fósforos en la mano; el cajón del velador llega en la fase 3.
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
                return panel != null && (panel.EstaAbierto || panel.HayCapaAbierta);
            }
        }

        /// <summary>El mouse está sobre un botón o una tarjeta de la interfaz.</summary>
        public static bool SobreLaInterfaz => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private System.Collections.IEnumerator Start()
        {
            yield return null; // que el tutorial y los fósforos terminen su Start

            var tutorial = FindFirstObjectByType<TutorialSecuencial>();
            if (InicioCuarto.OmitirTutorial) // "Intentar de nuevo"
            {
                InicioCuarto.OmitirTutorial = false;
                if (tutorial != null) tutorial.Omitir();
            }
            if (fosforos != null) fosforos.Recoger();
            if (tutorial != null) tutorial.SinPrimerPlanoInicial(); // después: recoger lo reinicia
            FosforoManager.Instance?.HabilitarEncendido(true);
        }
    }
}
