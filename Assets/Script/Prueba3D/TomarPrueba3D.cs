using Terror.UI;
using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>Algo que Luis guarda en la bolsa al revisarlo (la foto, la agenda).</summary>
    public class TomarPrueba3D : MonoBehaviour
    {
        [SerializeField] private string idObjeto;
        [SerializeField] private AudioClip sonido;
        [SerializeField] private string textoGuardado = "Lo guardé en la bolsa.";

        public void Tomar()
        {
            var inventario = Inventario.Instance;
            if (inventario == null || !inventario.Agregar(idObjeto)) return;
            if (sonido != null) AudioManager.ReproducirEfecto(sonido);
            CartelNarrativa.Instancia.Decir(Inventario.Instance, textoGuardado, null);
            gameObject.SetActive(false);
        }
    }
}
