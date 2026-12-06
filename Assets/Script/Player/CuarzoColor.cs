using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El color del cuarzo según los fósforos que quedan (2026-12-05): empieza gris (el gris de
    /// la imagen de referencia del equipo) y se va poniendo rojo fosforescente pastel a medida
    /// que se acaban los fósforos, hasta quedar del todo rojo cuando está por perder. El mismo
    /// color lo usan el collar de Luis (CollarCuarzo) y el cuarzo de la pantalla
    /// (InventarioFosforo / CuarzoHUD).
    ///
    /// El cambio es progresivo y se acelera al final: con los primeros fósforos casi no se nota
    /// y el rojo llega fuerte con el último. Cuenta también lo que le falta al fósforo
    /// encendido: el color cambia poco a poco mientras se quema, no a saltos.
    /// </summary>
    public static class CuarzoColor
    {
        public static readonly Color Gris = new Color32(92, 84, 86, 255);    // #5C5456
        public static readonly Color Rojo = new Color32(255, 130, 125, 255); // #FF827D

        /// <summary>Qué tan temprano llega el rojo: 1 = parejo, 2 = se acelera al final.</summary>
        private const float Curva = 2f;

        /// <summary>Cuánto cambia el color por segundo hacia su objetivo (solo para suavizar saltos).</summary>
        private const float Velocidad = 0.5f;

        /// <summary>0 = todos los fósforos nuevos (gris), 1 = ninguno (rojo).</summary>
        public static float Progreso()
        {
            var fm = FosforoManager.Instance;
            if (fm == null) return 0f;
            int total = Mathf.Max(1, fm.FosforosIniciales);
            float quedan = fm.FosforosRestantes + (fm.Encendido ? fm.ProgresoRestante : 0f);
            return Mathf.Clamp01(1f - quedan / total);
        }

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
