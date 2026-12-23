using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// La lata dentro del cajón del armario. Al tocarla se muestra la del juego 2D (en la
    /// interfaz), que tiembla, se abre y gana el nivel.
    /// </summary>
    public class LataPrueba3D : MonoBehaviour
    {
        [SerializeField] private Cerradura lataEnPantalla;

        private bool abierta;

        public void Abrir(ArmarioPrueba3D armario)
        {
            if (abierta || lataEnPantalla == null) return;
            var fm = FosforoManager.Instance;
            if (fm != null && !fm.PuedeInteractuar()) return;
            abierta = true;
            armario.Salir();
            fm?.PausarQuemado(this); // ya está: que no se apague mientras se abre
            lataEnPantalla.gameObject.SetActive(true);
            lataEnPantalla.Intentar();
            gameObject.SetActive(false);
        }
    }
}
