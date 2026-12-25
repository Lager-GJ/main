using System.Collections;
using Terror.UI;
using TMPro;
using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// El comienzo: el cajón del velador abierto y la luz de afuera. Luis toma la caja de
    /// fósforos, la puerta se cierra de golpe y queda a oscuras. Después, debajo de donde
    /// estaba la caja, se lee la nota de la abuelita.
    /// </summary>
    public class VeladorPrueba3D : MonoBehaviour
    {
        [SerializeField] private PartidaPrueba3D partida;
        [SerializeField] private PiezaQueAbre3D cajon;
        [SerializeField] private GameObject caja;
        [SerializeField] private Light luzPuerta;
        [SerializeField] private CollarCuarzo collar;
        [SerializeField] private GameObject collarEnCajon;
        [TextArea(1, 3)] [SerializeField] private string textoCollar =
            "El collar de la abuela. Una notita atada al cordón: «Si se pone rojo, quédate a oscuras».";
        [SerializeField] private TMP_FontAsset fuente;
        [SerializeField] private AudioClip sonidoCajon, sonidoFosforos, sonidoPortazo;
        [TextArea(1, 3)] [SerializeField] private string textoInicio = "El cajón de la abuelita está abierto. Ahí guarda sus fósforos.";
        [TextArea(1, 3)] [SerializeField] private string textoCaja = "«El Cuco»... «Cada llama tiene un precio». Qué raro.";
        [TextArea(1, 3)] [SerializeField] private string[] nota =
        {
            "Debajo de los fósforos había una nota... Es la letra de la abuelita.",
            "«Mijito: la llave del cuarto la guardo donde nadie la busca. Todo empieza por la foto del campo que se cayó del marco.»",
        };

        private Interactuable3D revisable;
        private bool tomada, tomando;
        private int linea;
        private string etiquetaDespues;

        private void Awake() => revisable = GetComponent<Interactuable3D>();

        private IEnumerator Start()
        {
            yield return null; // PartidaPrueba3D decide en su Start
            yield return null;
            if (partida.YaTieneFosforos) // "Intentar de nuevo"
            {
                if (CollarCuarzo.RecogidoEnElIntentoAnterior) collar.Poner();
                Tomada();
                luzPuerta.enabled = false;
                yield break;
            }
            CollarCuarzo.RecogidoEnElIntentoAnterior = false;
            revisable.SinLuz = true;
            etiquetaDespues = revisable.Etiqueta;
            revisable.Etiqueta = "Tomar los fósforos";
            cajon.Abierta = true;
            CartelNarrativa.Instancia.Decir(this, textoInicio, fuente);
        }

        private void Tomada()
        {
            tomada = true;
            caja.SetActive(false);
            revisable.SinLuz = false;
            if (etiquetaDespues != null) revisable.Etiqueta = etiquetaDespues;
            var delCollar = collarEnCajon.GetComponent<Interactuable3D>();
            delCollar.SinLuz = false;
        }

        private void Update() => collarEnCajon.SetActive(cajon.Abierta && !collar.Puesto);

        public void TomarCollar()
        {
            collar.Poner();
            Sonar(sonidoFosforos);
            CartelNarrativa.Instancia.Decir(this, textoCollar, fuente);
        }

        public void Revisar()
        {
            if (tomando) return;
            if (!tomada) { StartCoroutine(Tomar()); return; }
            if (!cajon.Abierta) { cajon.Abierta = true; Sonar(sonidoCajon); } // por si quedó el collar
            CartelNarrativa.Instancia.Decir(this, nota[linea++ % nota.Length], fuente);
        }

        private IEnumerator Tomar()
        {
            tomando = true;
            Sonar(sonidoFosforos);
            caja.SetActive(false);
            CartelNarrativa.Instancia.Decir(this, textoCaja, fuente);
            yield return new WaitForSeconds(1.4f);

            Sonar(sonidoPortazo);
            float desde = luzPuerta.intensity;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                luzPuerta.intensity = Mathf.Lerp(desde, 0f, t / 0.5f);
                yield return null;
            }
            luzPuerta.enabled = false;
            cajon.Abierta = false;
            Sonar(sonidoCajon);
            Tomada();
            // La hoja de instrucciones espera a que se termine de leer la frase.
            for (float t = 0f; t < 4f && CartelNarrativa.Instancia.Hablando; t += Time.deltaTime) yield return null;
            tomando = false;
            partida.EntregarFosforos();
        }

        private static void Sonar(AudioClip clip)
        {
            if (clip != null) AudioManager.ReproducirEfecto(clip);
        }
    }
}
