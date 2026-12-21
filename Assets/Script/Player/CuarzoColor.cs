using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El color del cuarzo según el peligro (PeligroCuarzo): gris en calma (el gris de la imagen
    /// de referencia del equipo) y rojo fosforescente pastel cuando la Presencia está por
    /// encontrar a Luis. Sube con la luz y se calma a oscuras. El mismo color lo usan el collar
    /// de Luis (CollarCuarzo) y el cuarzo de la pantalla (CuarzoHUD).
    ///
    /// El cambio se acelera al final: al principio casi no se nota y el rojo llega fuerte.
    /// Hasta 2026-12-21 dependía de los fósforos que quedaban y nunca volvía a gris.
    /// </summary>
    public static class CuarzoColor
    {
        public static readonly Color Gris = new Color32(92, 84, 86, 255);    // #5C5456
        public static readonly Color Rojo = new Color32(255, 130, 125, 255); // #FF827D

        /// <summary>Qué tan temprano llega el rojo: 1 = parejo, 2 = se acelera al final.</summary>
        private const float Curva = 2f;

        /// <summary>Cuánto cambia el color por segundo hacia su objetivo (solo para suavizar saltos).</summary>
        private const float Velocidad = 0.5f;

        /// <summary>0 = en calma (gris), 1 = lleno (rojo).</summary>
        public static float Progreso() => PeligroCuarzo.Instance != null ? PeligroCuarzo.Instance.Valor : 0f;

        /// <summary>Acerca 'actual' al progreso de ahora, con tiempo real (la pausa no lo congela a medias).</summary>
        public static float Acercar(float actual) =>
            Mathf.MoveTowards(actual, Progreso(), Time.unscaledDeltaTime * Velocidad);

        /// <summary>El color para un progreso de 0 (gris) a 1 (rojo), con la curva que acelera el rojo al final.</summary>
        public static Color Mezclar(float t)
        {
            float k = Mathf.Pow(Mathf.Clamp01(t), Curva);
            return Color.Lerp(Gris, Rojo, k);
        }
    }
}
