using UnityEngine;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21). La cámara con la que se dibujó la pared: mira de frente, con el
    /// punto de fuga arriba y al centro del dibujo. Como el dibujo está proyectado desde este
    /// mismo lugar, con la cámara en su sitio se ve idéntico al original.
    ///
    /// Se corre un poco hacia los lados siguiendo a Luis, y ahí aparece la profundidad. Al
    /// acercarse a un mueble recorta el encuadre en vez de girar: las líneas verticales del
    /// dibujo siguen rectas.
    ///
    /// Medidas del dibujo: píxeles de una imagen de 1000 x 562,5 (y hacia abajo).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CamaraPared3D : MonoBehaviour
    {
        public const float Ancho = 1000f, Alto = 562.5f;
        public const float FugaX = 500f, FugaY = 44f;
        public const float Focal = 1094f;      // píxeles
        public const float AlturaOjo = 1.93f;  // metros
        public const float Fondo = 6f;         // metros hasta la pared

        [SerializeField] private Transform luis;
        [Tooltip("Cuánto se corre la cámara por cada metro que camina Luis.")]
        [SerializeField] private float seguimiento = 0.22f;
        [SerializeField] private float corrimientoMaximo = 0.45f;
        [Tooltip("Profundidad que queda quieta en pantalla cuando la cámara se corre (el frente de los muebles).")]
        [SerializeField] private float profundidadFija = 5.3f;
        [Tooltip("Parte del dibujo que se ve: deja un borde libre para cuando la cámara se corre.")]
        [SerializeField, Range(0.5f, 1f)] private float encuadre = 0.94f;
        [SerializeField] private float suavizado = 3f;

        private Camera cam;
        private float x;
        private Vector2 centro = new Vector2(Ancho * 0.5f, Alto * 0.5f);
        private float zoom = 1f, peso;
        private Vector2 centroFoco;
        private float zoomFoco = 1f, corrimientoFoco;

        public bool Enfocada { get; private set; }

        /// <summary>Punto del mundo que cae en el píxel (px, py) del dibujo, a 'z' metros de la cámara.</summary>
        public static Vector3 Punto(float px, float py, float z) =>
            new Vector3((px - FugaX) * z / Focal, AlturaOjo - (py - FugaY) * z / Focal, z);

        private void Awake() => cam = GetComponent<Camera>();

        /// <summary>Se acerca a un punto del dibujo. zoom 0.7 = se ve el 70 % de lo normal.</summary>
        public void Enfocar(Vector2 pixel, float cuanto, float corrimiento)
        {
            centroFoco = pixel; zoomFoco = cuanto; corrimientoFoco = corrimiento; Enfocada = true;
        }

        public void Soltar() => Enfocada = false;

        /// <summary>Sin barrido: la cámara queda ya donde le toca según Luis.</summary>
        public void Saltar()
        {
            if (luis != null) x = Mathf.Clamp(luis.position.x * seguimiento, -corrimientoMaximo, corrimientoMaximo);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            peso = Mathf.MoveTowards(peso, Enfocada ? 1f : 0f, dt / 0.6f);
            float e = Mathf.SmoothStep(0f, 1f, peso);

            float destino = luis != null ? Mathf.Clamp(luis.position.x * seguimiento, -corrimientoMaximo, corrimientoMaximo) : 0f;
            x = Mathf.Lerp(x, Mathf.Lerp(destino, corrimientoFoco, e), 1f - Mathf.Exp(-suavizado * dt));
            transform.SetPositionAndRotation(new Vector3(x, AlturaOjo, 0f), Quaternion.identity);

            zoom = Mathf.Lerp(encuadre, encuadre * zoomFoco, e);
            centro = Vector2.Lerp(new Vector2(Ancho * 0.5f, Alto * 0.5f), centroFoco, e);
            float medioAncho = Ancho * 0.5f * zoom, medioAlto = Alto * 0.5f * zoom;
            // Pantallas que no son 16:9: se ve menos dibujo, nunca más.
            float proporcion = cam.aspect / (Ancho / Alto);
            if (proporcion < 1f) medioAncho *= proporcion; else medioAlto /= proporcion;

            float borde = 0.5f * (1f - encuadre);
            centro.x = Mathf.Clamp(centro.x, Ancho * borde + medioAncho, Ancho * (1f - borde) - medioAncho);
            centro.y = Mathf.Clamp(centro.y, Alto * borde + medioAlto, Alto * (1f - borde) - medioAlto);

            // Correr la cámara mueve todo en pantalla: se compensa para que quede quieta 'profundidadFija'.
            float cx = centro.x - x * Focal / profundidadFija;
            float n = cam.nearClipPlane, k = n / Focal;
            cam.projectionMatrix = Matrix4x4.Frustum(
                (cx - medioAncho - FugaX) * k, (cx + medioAncho - FugaX) * k,
                -(centro.y + medioAlto - FugaY) * k, -(centro.y - medioAlto - FugaY) * k, n, cam.farClipPlane);
        }
    }
}
