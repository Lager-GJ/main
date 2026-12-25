using System.Collections;
using Terror.UI;
using TMPro;
using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// Cómo se ve el Cuco en el cuarto 3D. Cuándo pasa cada cosa lo decide AparicionesCuco,
    /// igual que en 2D. Los lugares son píxeles del dibujo de 1000x562,5 de cada pared.
    /// </summary>
    public class VistaCuco3D : MonoBehaviour, IVistaCuco
    {
        [SerializeField] private CambioPared3D cambio;
        [SerializeField] private CamaraPared3D camara;
        [SerializeField] private Transform luis;
        [SerializeField] private Material material; // sprites sin luz: se ven a oscuras
        [SerializeField] private PiezaQueAbre3D puertaArmario;
        [SerializeField] private GameObject fotoVolteada;
        [SerializeField] private TextMeshPro mensajeEspejo;
        [SerializeField] private SpriteRenderer pantallaTele;
        [SerializeField] private Light luzTele;
        [SerializeField] private Interactuable3D revisarTele;
        [SerializeField] private Vector2 pixelTele, tamanoTele;
        [SerializeField] private Sprite[] estatica;
        [SerializeField] private Sprite reflejo;
        [SerializeField] private AudioClip sonidoEstatica, sonidoGolpe;
        [SerializeField] private TMP_FontAsset fuente;

        // Lo más oscuro de cada pared, para que los ojos se noten.
        private static readonly Vector2[] LugarOjos =
        {
            new Vector2(175f, 236f), new Vector2(307f, 171f), new Vector2(164f, 229f), new Vector2(921f, 214f),
        };

        private AudioSource audioFuente;
        private bool teleEncendida, asustando;
        private float proximoCuadro;
        private int cuadro;
        private string[] textosTeleApagada;

        public int ParedActual => cambio.Actual;
        public bool Ocupada => cambio.Cambiando || camara.Enfocada;

        private void Awake()
        {
            audioFuente = gameObject.AddComponent<AudioSource>();
            audioFuente.playOnAwake = false;
            audioFuente.spatialBlend = 0f;
        }

        private void Update()
        {
            if (!teleEncendida && !asustando) return;
            if (Time.timeScale == 0f || Time.unscaledTime < proximoCuadro || estatica.Length == 0) return;
            proximoCuadro = Time.unscaledTime + (Preferencias.ReducirDestellos ? 0.25f : 0.08f);
            if (pantallaTele.sprite != reflejo) MostrarEnTele(estatica[cuadro++ % estatica.Length]);
        }

        public void Cambiar(CambioCuco cual)
        {
            switch (cual)
            {
                case CambioCuco.ArmarioAbierto: puertaArmario.Entornada = 0.3f; break;
                case CambioCuco.FotoVolteada: fotoVolteada.SetActive(true); break;
                case CambioCuco.MensajeEspejo: mensajeEspejo.gameObject.SetActive(true); break;
                case CambioCuco.TeleEncendida: EncenderTele(true); break;
            }
        }

        public void Ojos(int pared)
        {
            Vector2 lugar = LugarOjos[Mathf.Clamp(pared, 0, LugarOjos.Length - 1)];
            var ojos = Nuevo("ojos", CamaraPared3D.Punto(lugar.x, lugar.y, 3.8f), 64f);
            StartCoroutine(Parpadear(ojos));
        }

        public void Aparecer(AparicionCuco aparicion) =>
            StartCoroutine(aparicion == AparicionCuco.SustoTele ? SustoTele() : CruzarSombra());

        public void Llamar(int lado) => Sonar(Pasos, 0.85f * lado, 0.7f);

        // Entero, grande, asomando detrás de Luis.
        public void Completo()
        {
            float z = luis.position.z + 0.05f;
            var cuco = Nuevo("completo", Vector3.zero, 0f);
            Vector2 dibujo = cuco.sprite.bounds.size;
            float ancho = 457f * z / CamaraPared3D.Focal, escala = ancho / dibujo.x;
            cuco.transform.localScale = Vector3.one * escala;
            float medio = 2.6f - ancho * 0.5f;
            cuco.transform.position = new Vector3(Mathf.Clamp(luis.position.x, -medio, medio),
                luis.position.y + dibujo.y * escala * 0.3f, z);
            StartCoroutine(Fundir(cuco, 0f, 1f, 0.6f));
        }

        private AudioClip Pasos => PresenciaManager.Instance != null ? PresenciaManager.Instance.SonidoPasos : null;

        // ancho: en píxeles del dibujo, a la profundidad donde se pone.
        private SpriteRenderer Nuevo(string nombre, Vector3 posicion, float ancho)
        {
            var go = new GameObject("Cuco_" + nombre);
            go.transform.SetParent(transform, false);
            go.transform.position = posicion;
            var dibujo = go.AddComponent<SpriteRenderer>();
            dibujo.sprite = Resources.Load<Sprite>("Cuco/" + nombre);
            // Su propia copia: compartiendo el material, el collar de Luis mostraba el dibujo de los
            // ojos mientras estaban en pantalla (video del 24/12).
            dibujo.material = new Material(material);
            if (dibujo.sprite != null && ancho > 0f)
                go.transform.localScale = Vector3.one * (ancho * posicion.z / CamaraPared3D.Focal / dibujo.sprite.bounds.size.x);
            return dibujo;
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

        // La sombra de los cuernos sube sobre la cortina (pared 2), se queda y se retira.
        private IEnumerator CruzarSombra()
        {
            const float z = 5.7f;
            Vector3 desde = CamaraPared3D.Punto(357f, 279f, z), hasta = CamaraPared3D.Punto(411f, 189f, z);
            var sombra = Nuevo("sombra", new Vector3(desde.x, desde.y, z), 236f);
            Sonar(Pasos, 0f, 0.9f);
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

        private void EncenderTele(bool encendida)
        {
            teleEncendida = encendida;
            pantallaTele.gameObject.SetActive(encendida);
            luzTele.enabled = encendida;
            if (encendida) textosTeleApagada = revisarTele.CambiarTextos("Nadie la prendió... Solo hay ruido.");
            else if (textosTeleApagada != null) revisarTele.CambiarTextos(textosTeleApagada);
        }

        private void MostrarEnTele(Sprite s)
        {
            pantallaTele.sprite = s;
            if (s == null) return;
            float z = pantallaTele.transform.position.z, metros = z / CamaraPared3D.Focal;
            Vector2 d = s.bounds.size;
            pantallaTele.transform.localScale = new Vector3(tamanoTele.x * metros / d.x, tamanoTele.y * metros / d.y, 1f);
        }

        // La cámara se acerca, estática, el reflejo un instante, golpe y se apaga.
        private IEnumerator SustoTele()
        {
            asustando = true;
            FosforoManager.Instance?.PausarQuemado(this);
            camara.Enfocar(pixelTele, 0.4f, 0f);
            yield return Esperar(0.9f);
            pantallaTele.gameObject.SetActive(true);
            luzTele.enabled = true;
            pantallaTele.sprite = null;
            if (sonidoEstatica != null) AudioManager.ReproducirEfecto(sonidoEstatica);
            yield return Esperar(1.3f);
            MostrarEnTele(reflejo);
            Sonar(sonidoGolpe, 0f, 1f);
            yield return Esperar(0.4f);
            pantallaTele.sprite = null;
            asustando = false;
            EncenderTele(false);
            yield return Esperar(0.5f);
            CartelNarrativa.Instancia.Decir(this, "...¿Quién está ahí?", fuente);
            yield return Esperar(0.6f);
            camara.Soltar();
            FosforoManager.Instance?.ReanudarQuemado(this);
        }

        // No avanza con el juego en pausa.
        private static IEnumerator Esperar(float segundos)
        {
            for (float t = 0f; t < segundos; t += Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f)
                yield return null;
        }

        private void Sonar(AudioClip clip, float lado, float volumen)
        {
            if (clip == null) return;
            audioFuente.panStereo = lado;
            audioFuente.PlayOneShot(clip, volumen * Preferencias.VolSfx);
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
