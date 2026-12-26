using System.Collections;
using TMPro;
using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El Cuco dibujado sobre las paredes 2D. El personaje (ojos, sombra, figura completa y
    /// reflejo de la tele) sale de la pantalla de derrota del equipo («GUIA-pantalla final
    /// game over»); la puerta abierta y la foto volteada son provisionales. Para cambiar el
    /// arte se cambian los PNG de Resources/Cuco/. Los lugares van en píxeles del dibujo de la
    /// pared a 1400 x 787.
    ///
    /// Ojo: a oscuras no hay ninguna Light2D encendida; agregar una deja negro todo lo demás.
    /// </summary>
    public class VistaCuco2D : MonoBehaviour, IVistaCuco
    {
        private const float Px = 3170.95f / 1400f; // unidades del mundo por píxel de ese dibujo
        private const float CentroY = -708f;

        // Lo más oscuro de cada pared, para que los ojos se noten.
        private static readonly Vector2[] LugarOjos =
        {
            new Vector2(245f, 330f), new Vector2(430f, 240f), new Vector2(230f, 320f), new Vector2(1290f, 300f),
        };

        private Material conLuz;
        private Material sinLuz;
        private AudioSource audioFuente;
        private TeleEmbrujada tele;
        private SpriteRenderer luis;

        private void Start()
        {
            // Las paredes bajan un puesto para poder dibujar entre ellas y Luis (orden 1).
            for (int i = 1; i <= 4; i++)
            {
                var pared = GameObject.Find("Pared" + i);
                var dibujo = pared != null ? pared.GetComponent<SpriteRenderer>() : null;
                if (dibujo == null) continue;
                dibujo.sortingOrder = -5;
                conLuz = dibujo.sharedMaterial;
            }

            var nino = FindFirstObjectByType<NinoController>();
            if (nino != null) luis = nino.GetComponent<SpriteRenderer>();
            var collar = FindFirstObjectByType<CollarCuarzo>();
            if (collar != null) sinLuz = collar.MaterialSinLuz;
            tele = FindFirstObjectByType<TeleEmbrujada>();

            audioFuente = gameObject.AddComponent<AudioSource>();
            audioFuente.playOnAwake = false;
            audioFuente.spatialBlend = 0f;
        }

        public int ParedActual => ParedesCuarto.Instance != null ? ParedesCuarto.Instance.ParedActual : 0;
        public int ParedDeLaSombra => 1; // la cortina

        public bool Ocupada =>
            (ParedesCuarto.Instance != null && ParedesCuarto.Instance.Cambiando)
            || (CamaraController.Instance != null && CamaraController.Instance.Enfocando);

        private static Vector3 Punto(int pared, float x, float y)
        {
            float centroX = ParedesCuarto.Instance != null ? ParedesCuarto.Instance.CentroX(pared) : 0f;
            return new Vector3(centroX + (x - 700f) * Px, CentroY - (y - 393.5f) * Px, 0f);
        }

        /// <param name="ancho">En píxeles del dibujo de la pared.</param>
        private SpriteRenderer Nuevo(string nombre, Vector3 posicion, float ancho, Material material, int orden = 0)
        {
            var go = new GameObject("Cuco_" + nombre);
            go.transform.SetParent(transform, false);
            go.transform.position = posicion;
            var dibujo = go.AddComponent<SpriteRenderer>();
            dibujo.sprite = Resources.Load<Sprite>("Cuco/" + nombre);
            dibujo.sortingOrder = orden;
            if (material != null) dibujo.sharedMaterial = material;
            if (dibujo.sprite != null)
                go.transform.localScale = Vector3.one * (ancho * Px / dibujo.sprite.bounds.size.x);
            return dibujo;
        }

        public void Cambiar(CambioCuco cambio)
        {
            switch (cambio)
            {
                case CambioCuco.ArmarioAbierto:
                    Nuevo("puerta_abierta", Punto(3, 879f, 355f), 132f, conLuz);
                    break;
                case CambioCuco.FotoVolteada:
                    Nuevo("foto_volteada", Punto(0, 768f, 252f), 122f, conLuz);
                    break;
                case CambioCuco.TeleEncendida:
                    if (tele != null) tele.MostrarEstatica(true);
                    break;
                case CambioCuco.MensajeEspejo:
                    EscribirEnElEspejo();
                    break;
            }
        }

        // Se lee también a oscuras: el texto de TextMeshPro no depende de la luz del cuarto.
        private void EscribirEnElEspejo()
        {
            var go = new GameObject("Cuco_MensajeEspejo");
            go.transform.SetParent(transform, false);
            go.transform.position = Punto(3, 661f, 262f);
            var texto = go.AddComponent<TextMeshPro>();
            texto.rectTransform.sizeDelta = new Vector2(96f, 110f) * Px;
            texto.text = "TE\nVEO";
            texto.alignment = TextAlignmentOptions.Center;
            texto.fontStyle = FontStyles.Bold;
            texto.enableAutoSizing = true;
            texto.fontSizeMin = 1f;
            texto.fontSizeMax = 2000f;
            texto.color = new Color(0.85f, 0.1f, 0.08f, 1f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        }

        public void Ojos(int pared)
        {
            Vector2 lugar = LugarOjos[Mathf.Clamp(pared, 0, LugarOjos.Length - 1)];
            var ojos = Nuevo("ojos", Punto(pared, lugar.x, lugar.y), 90f, sinLuz);
            StartCoroutine(Parpadear(ojos));
        }

        // Aparecen, miran, parpadean una vez y se van.
        private IEnumerator Parpadear(SpriteRenderer ojos)
        {
            yield return Fundir(ojos, 0f, 1f, 0.25f);
            yield return new WaitForSeconds(0.9f);
            ojos.enabled = false;
            yield return new WaitForSeconds(0.12f);
            ojos.enabled = true;
            yield return new WaitForSeconds(0.5f);
            yield return Fundir(ojos, 1f, 0f, 0.15f);
            Destroy(ojos.gameObject);
        }

        public void Aparecer(AparicionCuco aparicion)
        {
            if (aparicion == AparicionCuco.SustoTele)
            {
                if (tele != null) tele.Dispararse();
                return;
            }
            StartCoroutine(CruzarSombra());
        }

        // La sombra de los cuernos sube sobre la cortina, se queda un momento y se retira.
        private IEnumerator CruzarSombra()
        {
            Vector3 desde = Punto(1, 500f, 390f), hasta = Punto(1, 575f, 265f);
            var sombra = Nuevo("sombra", desde, 330f, conLuz);
            Sonar(PresenciaManager.Instance != null ? PresenciaManager.Instance.SonidoPasos : null, 0f, 0.9f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / 1.2f);
                sombra.transform.position = Vector3.Lerp(desde, hasta, p);
                sombra.color = new Color(1f, 1f, 1f, p);
                yield return null;
            }
            yield return new WaitForSeconds(1.4f);
            yield return Fundir(sombra, 1f, 0f, 0.5f);
            Destroy(sombra.gameObject);
        }

        public void Llamar(int lado)
        {
            Sonar(PresenciaManager.Instance != null ? PresenciaManager.Instance.SonidoPasos : null, 0.85f * lado, 0.7f);
        }

        // Entero, grande, asomando detrás de Luis.
        public void Completo()
        {
            if (luis == null) return;
            Bounds b = luis.bounds;
            int pared = ParedesCuarto.Instance != null ? ParedesCuarto.Instance.ParedActual : 0;
            var cuco = Nuevo("completo", Vector3.zero, 640f, sinLuz);
            if (cuco.sprite == null) return;
            float alto = cuco.sprite.bounds.size.y * cuco.transform.localScale.y;
            // Sin salirse de la pared.
            float x = Mathf.Clamp(b.center.x, Punto(pared, 330f, 0f).x, Punto(pared, 1070f, 0f).x);
            cuco.transform.position = new Vector3(x, b.center.y + alto * 0.3f, 0f);
            StartCoroutine(Fundir(cuco, 0f, 1f, 0.6f));
        }

        private void Sonar(AudioClip clip, float lado, float volumen)
        {
            if (audioFuente == null || clip == null) return;
            audioFuente.panStereo = lado;
            audioFuente.PlayOneShot(clip, volumen);
        }

        private static IEnumerator Fundir(SpriteRenderer dibujo, float desde, float hasta, float segundos)
        {
            for (float t = 0f; t < segundos; t += Time.unscaledDeltaTime)
            {
                dibujo.color = new Color(1f, 1f, 1f, Mathf.Lerp(desde, hasta, t / segundos));
                yield return null;
            }
            dibujo.color = new Color(1f, 1f, 1f, hasta);
        }
    }
}
