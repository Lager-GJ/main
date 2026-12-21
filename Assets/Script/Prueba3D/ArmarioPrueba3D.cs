using UnityEngine;
using UnityEngine.InputSystem;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21). Clic en el armario con un fósforo encendido: la cámara se acerca.
    /// Ya cerca, clic en una puerta o un cajón los abre o los cierra; clic afuera o Escape vuelve.
    /// Como en el juego, mirar de cerca pausa el fósforo y Luis no camina.
    /// </summary>
    public class ArmarioPrueba3D : MonoBehaviour
    {
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private Vector2 pixelDelFoco = new Vector2(725f, 250f);
        [SerializeField, Range(0.3f, 1f)] private float zoom = 0.78f;
        [SerializeField] private float corrimiento = 0.35f;

        private void Update()
        {
            var fm = FosforoManager.Instance;
            var raton = Mouse.current;
            var teclado = Keyboard.current;
            if (camara.Enfocada && teclado != null && teclado.escapeKey.wasPressedThisFrame) { Salir(); return; }
            if (raton == null || !raton.leftButton.wasPressedThisFrame) return;

            Ray rayo = camara.GetComponent<Camera>().ScreenPointToRay(raton.position.ReadValue());
            bool toca = Physics.Raycast(rayo, out RaycastHit golpe, 20f) && golpe.transform.IsChildOf(transform);
            if (!camara.Enfocada)
            {
                if (toca && fm != null && fm.PuedeInteractuar()) Entrar();
                return;
            }
            if (!toca) { Salir(); return; }
            var pieza = golpe.transform.GetComponentInParent<PiezaQueAbre3D>();
            if (pieza != null) pieza.Abierta = !pieza.Abierta;
        }

        public void Entrar()
        {
            FosforoManager.Instance?.PausarQuemado(this);
            camara.Enfocar(pixelDelFoco, zoom, corrimiento);
        }

        public void Salir()
        {
            FosforoManager.Instance?.ReanudarQuemado(this);
            camara.Soltar();
        }
    }
}
