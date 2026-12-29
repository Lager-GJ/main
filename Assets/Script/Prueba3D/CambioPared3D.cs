using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-22). Cada pared es su propio escenario y hay una sola activa. Al
    /// seguir caminando contra un borde (con las teclas) se funde a negro, aparece la pared de
    /// al lado y Luis entra por el lado contrario, como en el juego 2D. El recorrido es circular.
    /// </summary>
    public class CambioPared3D : MonoBehaviour
    {
        [SerializeField] private GameObject[] paredes;
        [SerializeField] private MovimientoLuis3D luis;
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private float segundosFundido = 0.18f;
        [Tooltip("Al entrar a una pared, Luis aparece este tanto más adentro del borde.")]
        [SerializeField] private float entrada = 0.08f;

        private int actual;
        private CanvasGroup negro;

        public int Actual => actual;
        public bool Cambiando { get; private set; }

        // La primera vez que se dibuja una pared, sus dibujos suben a la placa de video y el juego
        // se frena hasta 0,3 s (medido en la web, 29/12). Se dibujan todas una vez, detrás del
        // negro, apenas empieza. La pared actual no se apaga: su velador ya está en marcha.
        private IEnumerator Start()
        {
            Cambiando = true;
            CrearFundido();
            negro.alpha = 1f;
            for (int i = 0; i < paredes.Length; i++) paredes[i].SetActive(true);
            yield return null;
            yield return null;
            for (int i = 0; i < paredes.Length; i++) if (i != actual) paredes[i].SetActive(false);
            yield return Fundir(1f, 0f);
            Cambiando = false;
        }

        private void Update()
        {
            if (Cambiando || paredes.Length < 2 || camara.Enfocada || PartidaPrueba3D.Ocupado) return;
            float x = luis.Posicion.x;
            if (x <= luis.LimitesX.x + 0.02f && Controles.Mantenida(Accion.Izquierda)) StartCoroutine(Cambiar(-1));
            else if (x >= luis.LimitesX.y - 0.02f && Controles.Mantenida(Accion.Derecha)) StartCoroutine(Cambiar(1));
        }

        /// <summary>Pasa a la pared de al lado: -1 = izquierda, 1 = derecha.</summary>
        public IEnumerator Cambiar(int direccion)
        {
            Cambiando = true;
            yield return Fundir(0f, 1f);

            paredes[actual].SetActive(false);
            actual = (actual + direccion + paredes.Length) % paredes.Length;
            paredes[actual].SetActive(true);
            luis.Teletransportar(direccion > 0 ? luis.LimitesX.x + entrada : luis.LimitesX.y - entrada);
            camara.Saltar();

            yield return Fundir(1f, 0f);
            Cambiando = false;
        }

        private void CrearFundido()
        {
            var go = new GameObject("Fundido", typeof(Canvas), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            go.GetComponent<Image>().color = Color.black;
            negro = go.GetComponent<CanvasGroup>();
            negro.blocksRaycasts = false;
        }

        private IEnumerator Fundir(float desde, float hasta)
        {
            for (float t = 0f; t < segundosFundido; t += Time.unscaledDeltaTime)
            {
                negro.alpha = Mathf.Lerp(desde, hasta, t / segundosFundido);
                yield return null;
            }
            negro.alpha = hasta;
        }
    }
}
