using Terror.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21). Luis llega al armario y lo revisa (Interactuable3D llama a Entrar):
    /// la cámara se acerca. Ya cerca, clic en una puerta o un cajón los abre o los cierra; clic
    /// afuera o Escape vuelve (y se cierra todo).
    /// Como en el juego, mirar de cerca pausa el fósforo y Luis no camina.
    /// </summary>
    public class ArmarioPrueba3D : MonoBehaviour, ICapaDeVista
    {
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private Vector2 pixelDelFoco = new Vector2(725f, 290f);
        [SerializeField, Range(0.3f, 1f)] private float zoom = 0.95f;
        [SerializeField] private float corrimiento = 0.35f;

        private void Update()
        {
            var raton = Mouse.current;
            var teclado = Keyboard.current;
            if (!camara.Enfocada || Time.timeScale == 0f) return; // de lejos, el clic lo maneja RatonPrueba3D
            // Con la partida, Escape lo reparte PanelInspeccion (así no abre la pausa encima).
            if (PanelInspeccion.Instance == null && teclado != null && teclado.escapeKey.wasPressedThisFrame) { Salir(); return; }
            if (raton == null || !raton.leftButton.wasPressedThisFrame || PartidaPrueba3D.SobreLaInterfaz) return;

            Ray rayo = camara.GetComponent<Camera>().ScreenPointToRay(raton.position.ReadValue());
            bool toca = Physics.Raycast(rayo, out RaycastHit golpe, 20f) && golpe.transform.IsChildOf(transform);
            if (!toca) { Salir(); return; }
            var lata = golpe.transform.GetComponentInParent<LataPrueba3D>();
            if (lata != null) { lata.Abrir(this); return; }
            var pieza = golpe.transform.GetComponentInParent<PiezaQueAbre3D>();
            if (pieza != null) Tocar(pieza);
        }

        public bool CapaAbierta => camara != null && camara.Enfocada;

        public void CerrarCapa() => Salir();

        /// <summary>Clic en una puerta o un cajón. Con cerradura puesta, primero hay que abrirla.</summary>
        public void Tocar(PiezaQueAbre3D pieza)
        {
            CartelNarrativa.Instancia.Callar(); // ya hizo clic: la ayuda no retrasa «está con llave»
            var cerradura = pieza.Cerradura;
            if (cerradura != null && !cerradura.Abierta) cerradura.Intentar();
            else pieza.Abierta = !pieza.Abierta;
        }

        public void Entrar()
        {
            PanelInspeccion.Instance?.AbrirCapa(this);
            FosforoManager.Instance?.PausarQuemado(this);
            camara.Enfocar(pixelDelFoco, zoom, corrimiento);
            var raton = camara.GetComponent<RatonPrueba3D>();
            CartelNarrativa.Instancia.Decir(this, "Clic en puertas y cajones para abrirlos. Clic afuera o Esc para volver.",
                raton != null ? raton.Fuente : null);
        }

        public void Salir()
        {
            PanelInspeccion.Instance?.QuitarCapa(this);
            PanelInspeccion.Instance?.MarcarCierre();
            // Todo se cierra al volver: un cajón salido encerraba a Luis (video del 22/12).
            foreach (var pieza in GetComponentsInChildren<PiezaQueAbre3D>()) pieza.Abierta = false;
            CartelNarrativa.Instancia.Callar();
            FosforoManager.Instance?.ReanudarQuemado(this);
            camara.Soltar();
        }
    }
}
