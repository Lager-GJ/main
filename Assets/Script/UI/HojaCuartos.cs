using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// Los cuartos de la casa, en una hoja de papel sobre el menú de inicio (2026-12-26;
    /// reemplaza a la escena Nivel). Los que no tienen escena dicen «Próximamente».
    /// </summary>
    public class HojaCuartos : MonoBehaviour
    {
        private Action alCerrar;
        private Button primero;

        /// <param name="alEntrar">Recibe la escena del cuarto elegido.</param>
        public static void Abrir(CatalogoLeyendas catalogo, TMP_FontAsset fuente, Sprite candado, Action<string> alEntrar, Action alCerrar)
        {
            var hoja = new GameObject("[HojaCuartos]").AddComponent<HojaCuartos>();
            hoja.alCerrar = alCerrar;
            hoja.Construir(catalogo, fuente, candado, alEntrar);
        }

        private void Cerrar()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Destroy(gameObject);
            alCerrar?.Invoke();
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { Cerrar(); return; }
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != null) return;
            if (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)
                es.SetSelectedGameObject(primero.gameObject);
        }

        private void Construir(CatalogoLeyendas catalogo, TMP_FontAsset fuente, Sprite candado, Action<string> alEntrar)
        {
            UIRuntime.Lienzo(gameObject, 850);
            var fondo = UIRuntime.NuevaImagen("Fondo", transform, Vector2.zero, Vector2.zero, null);
            UIRuntime.Estirar(fondo.rectTransform);
            fondo.color = new Color(0f, 0f, 0f, 0.7f);

            var papel = UIRuntime.NuevaImagen("Hoja", transform, Vector2.zero, new Vector2(1640f, 960f), ArteUI.Papel());
            papel.type = Image.Type.Sliced;
            Transform hoja = papel.transform;

            TextMeshProUGUI Texto(Transform padre, Vector2 lugar, Vector2 tamano, float letra, FontStyles estilo, string texto)
            {
                var t = UIRuntime.NuevoTexto("Texto", padre, lugar, tamano, letra, estilo, fuente);
                t.color = ArteUI.Tinta;
                t.text = texto;
                return t;
            }

            Button Boton(Vector2 lugar, Vector2 tamano, string texto, Action alTocar)
            {
                var img = UIRuntime.NuevaImagen(texto, hoja, lugar, tamano, null);
                ArteUI.PonerPapel(img);
                var b = UIRuntime.BotonPlano(img.gameObject, alTocar);
                Texto(img.transform, Vector2.zero, tamano - new Vector2(20f, 24f), 36f, FontStyles.Normal, texto);
                return b;
            }

            Texto(hoja, new Vector2(0f, 345f), new Vector2(1200f, 90f), 60f, FontStyles.Normal, "Los secretos de la casa");

            var perfil = SaveSystem.Cargar();
            const float ancho = 280f, alto = 352f, paso = 340f;
            int n = catalogo.leyendas.Length;
            for (int i = 0; i < n; i++)
            {
                var cuarto = catalogo.leyendas[i];
                float x = (i - (n - 1) * 0.5f) * paso;
                bool hecho = !string.IsNullOrEmpty(cuarto.nombreEscena);
                bool abierto = hecho && (cuarto.desbloqueadaPorDefecto || perfil.leyendasDesbloqueadas.Contains(cuarto.id));

                var marco = UIRuntime.NuevaImagen("Marco", hoja, new Vector2(x, 100f), new Vector2(ancho + 10f, alto + 10f), null);
                marco.color = ArteUI.Tinta;
                var dibujo = UIRuntime.NuevaImagen("Portada", marco.transform, Vector2.zero, new Vector2(ancho, alto), cuarto.portada);
                if (!abierto)
                {
                    dibujo.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                    if (!cuarto.candadoEnLaPortada)
                        UIRuntime.NuevaImagen("Candado", dibujo.transform, Vector2.zero, new Vector2(80f, 100f), candado);
                }

                Texto(hoja, new Vector2(x, -128f), new Vector2(paso - 20f, 90f), 34f, FontStyles.Normal, cuarto.nombre);
                if (abierto)
                {
                    bool terminado = perfil.leyendasCompletadas.Contains(cuarto.id);
                    var b = Boton(new Vector2(x, -225f), new Vector2(300f, 104f), terminado ? "Volver a entrar" : "Entrar", () => { Cerrar(); alEntrar(cuarto.nombreEscena); });
                    if (primero == null) primero = b;
                }
                else
                    Texto(hoja, new Vector2(x, -218f), new Vector2(paso - 20f, 80f), 32f, FontStyles.Italic,
                        hecho ? "Termina el cuarto anterior" : "Próximamente");
            }

            var volver = Boton(new Vector2(0f, -345f), new Vector2(300f, 100f), "Volver", Cerrar);
            if (primero == null) primero = volver;
        }
    }
}
