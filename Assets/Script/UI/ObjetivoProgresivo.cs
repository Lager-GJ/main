using System.Linq;
using TMPro;
using UnityEngine;

namespace Terror.UI
{
    /// <summary>
    /// El objetivo de la esquina, según hasta dónde llegó el jugador (PLAN_CUARTO1_PULIDO 2.5).
    /// Se calcula del estado de las cerraduras y del inventario, así no depende del orden
    /// en que se haga cada cosa.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ObjetivoProgresivo : MonoBehaviour
    {
        private const string LlaveArmario = "llave_armario";

        private TMP_Text texto;
        private Cerradura cajon;
        private CandadoNumerico neceser;
        private bool tuvoLlave;

        private void Awake()
        {
            texto = GetComponent<TMP_Text>();
            cajon = FindObjectsByType<Cerradura>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.IdRequerido == LlaveArmario);
            neceser = FindFirstObjectByType<CandadoNumerico>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            var inventario = Inventario.Instance;
            if (inventario != null && inventario.Tiene(LlaveArmario)) tuvoLlave = true;

            string objetivo =
                cajon != null && cajon.Abierta ? "abre la lata de galletas" :
                tuvoLlave ? "abre el cajón del armario" :
                neceser != null && neceser.Abierto ? "recoge la llave" :
                neceser != null && neceser.SeIntento ? "el neceser pide una clave" :
                cajon != null && cajon.SeIntento ? "el cajón del armario tiene llave" :
                "encuentra la caja de galletas";

            string nuevo = "Objetivo: " + objetivo;
            if (texto.text != nuevo) texto.text = nuevo;
        }
    }
}
