using UnityEngine;
using UnityEngine.UI;

namespace Terror
{
    /// <summary>
    /// El cuarzo en la pantalla (a la izquierda, debajo de la mochila): se tiñe de gris a rojo
    /// según el peligro (PeligroCuarzo) y, si tiene barra, la llena. Lo arma InventarioFosforo;
    /// el dibujo es blanco y se tiñe con el color de la Image.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class CuarzoHUD : MonoBehaviour
    {
        /// <summary>La barra roja (Image.Type.Filled). Null = solo cambia el color.</summary>
        public Image Barra { get; set; }

        private Image imagen;
        private float mostrado;

        private void Awake() => imagen = GetComponent<Image>();

        private void OnEnable()
        {
            mostrado = CuarzoColor.Progreso();
            Pintar();
        }

        private void Update()
        {
            mostrado = CuarzoColor.Acercar(mostrado);
            Pintar();
        }

        private void Pintar()
        {
            imagen.color = CuarzoColor.Mezclar(mostrado);
            if (Barra != null) Barra.fillAmount = mostrado;
        }
    }
}
