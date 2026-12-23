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
    public class ArmarioPrueba3D : MonoBehaviour
    {
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private Vector2 pixelDelFoco = new Vector2(725f, 290f);
        [SerializeField, Range(0.3f, 1f)] private float zoom = 0.95f;
        [SerializeField] private float corrimiento = 0.35f;

        private void Update()
        {
            var raton = Mouse.current;
            var teclado = Keyboard.current;
            if (!camara.Enfocada) return; // de lejos, el clic lo maneja RatonPrueba3D
            if (teclado != null && teclado.escapeKey.wasPressedThisFrame) { Salir(); return; }
            if (raton == null || !raton.leftButton.wasPressedThisFrame) return;

            Ray rayo = camara.GetComponent<Camera>().ScreenPointToRay(raton.position.ReadValue());
            bool toca = Physics.Raycast(rayo, out RaycastHit golpe, 20f) && golpe.transform.IsChildOf(transform);
            if (!toca) { Salir(); return; }
            var pieza = golpe.transform.GetComponentInParent<PiezaQueAbre3D>();
            if (pieza != null) pieza.Abierta = !pieza.Abierta;
        }

        public void Entrar()
        {
            FosforoManager.Instance?.PausarQuemado(this);
            camara.Enfocar(pixelDelFoco, zoom, corrimiento);
            var raton = camara.GetComponent<RatonPrueba3D>();
            CartelNarrativa.Instancia.Decir(this, "Clic en puertas y cajones para abrirlos. Clic afuera o Esc para volver.",
                raton != null ? raton.Fuente : null);
        }

        public void Salir()
        {
            // Todo se cierra al volver: un cajón salido encerraba a Luis (video del 22/12).
            foreach (var pieza in GetComponentsInChildren<PiezaQueAbre3D>()) pieza.Abierta = false;
            CartelNarrativa.Instancia.Callar();
            FosforoManager.Instance?.ReanudarQuemado(this);
            camara.Soltar();
        }
    }
}
