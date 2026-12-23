using UnityEngine;
using UnityEngine.InputSystem;

namespace Terror.Prueba3D
{
    /// <summary>PRUEBA 3D (2026-12-21). F3 muestra los cuadros por segundo; la tecla H para comparar sombras.</summary>
    public class MedidorPrueba3D : MonoBehaviour
    {
        [SerializeField] private Light luz;

        private static readonly LightShadows[] Modos = { LightShadows.Soft, LightShadows.Hard, LightShadows.None };
        private static readonly string[] Nombres = { "suaves", "duras", "no" };
        private int modo;
        private float reloj, peor, peorMostrado;
        private int cuadros;
        private float fps;
        private GUIStyle estilo;
        private bool visible; // F3

        /// <summary>Promedio del último segundo.</summary>
        public float Fps => fps;

        public void PonerModo(int m)
        {
            modo = m % Modos.Length;
            luz.shadows = Modos[modo];
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) PonerModo(modo + 1);
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) visible = !visible;
            float dt = Time.unscaledDeltaTime;
            cuadros++; reloj += dt; peor = Mathf.Max(peor, dt);
            if (reloj < 1f) return;
            fps = cuadros / reloj; peorMostrado = peor;
            Debug.Log($"[Prueba3D] fps {fps:0} peor {peorMostrado * 1000f:0} ms sombras {Nombres[modo]} {Screen.width}x{Screen.height}");
            reloj = 0f; cuadros = 0; peor = 0f;
        }

        private void OnGUI()
        {
            if (!visible) return;
            estilo ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 45) };
            GUI.Label(new Rect(16f, 12f, Screen.width - 32f, Screen.height * 0.2f),
                $"{fps:0} fps (peor cuadro {peorMostrado * 1000f:0} ms)   Sombras: {Nombres[modo]} [H]\n" +
                "WASD o clic en el piso: caminar   E encender   Q apagar   Mouse sobre un objeto cercano + clic: revisarlo   Esc volver", estilo);
        }
    }
}
