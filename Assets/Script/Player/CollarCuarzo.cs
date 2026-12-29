using UnityEngine;

namespace Terror
{
    /// <summary>
    /// El collar de cuarzo de la abuela. Luis no lo trae puesto: está en el cajón del velador y se
    /// puede pasar por alto (2026-12-22). Por ahora solo avisa: el peligro (PeligroCuarzo) corre igual
    /// con collar o sin él. Sin programar: que la primera vez que se llene se quiebre y salve a Luis. Dibuja el collar
    /// como un SpriteRenderer hijo, colgado del cuello. El cuarzo
    /// se dibuja con un material sin luz 2D (Sprite-Unlit-Default), así brilla
    /// aunque el cuarto esté a oscuras.
    ///
    /// El color del cuarzo cambia con el peligro: gris en calma, rojo cuando la Presencia está
    /// cerca (PeligroCuarzo y CuarzoColor). El dibujo es blanco
    /// y negro (collarCuarzo_Tintable.png) y el color se pone con el SpriteRenderer.
    ///
    /// La posición inicial es la de "posicion"; después AspectoLuis la mueve con cada cuadro
    /// del dibujo de Luis (mirando a la derecha o a la izquierda, reposo o caminata). Se ve por encima de Luis y se desvanece junto
    /// con él (LuisEnPrimerPlano recorre los SpriteRenderer hijos).
    ///
    /// Más adelante el cuarzo tendrá más funciones.
    /// </summary>
    public class CollarCuarzo : MonoBehaviour
    {
        [Tooltip("collarCuarzo_Tintable.png (blanco y negro, se tiñe por código). El pivote del dibujo está en la argolla del cordón.")]
        [SerializeField] private Sprite collar;
        [Tooltip("Sprite-Unlit-Default: el cuarzo brilla sin depender de la luz del cuarto. Vacío = el material normal.")]
        [SerializeField] private Material material;

        [Header("Lugar (en unidades del dibujo de Luis: 100 píxeles = 1)")]
        [Tooltip("Dónde cuelga la argolla, desde el centro del dibujo de Luis: justo bajo la barbilla.")]
        [SerializeField] private Vector2 posicion = new Vector2(-0.15f, 9.9f);
        [Tooltip("Tamaño del collar respecto al dibujo original.")]
        [SerializeField] private float escala = 1.25f;
        [Tooltip("Cuántos puestos por encima del dibujo de Luis se dibuja.")]
        [SerializeField] private int ordenSobreLuis = 1;

        private SpriteRenderer dibujo;
        private Transform raiz;
        private float mostrado;

        /// <summary>Luis lo recogió.</summary>
        public bool Puesto { get; private set; }

        /// <summary>Para "Intentar de nuevo": si ya lo tenía, vuelve con él.</summary>
        public static bool RecogidoEnElIntentoAnterior { get; set; }

        public Material MaterialSinLuz => material;

        public void Poner()
        {
            Puesto = true;
            RecogidoEnElIntentoAnterior = true;
            if (dibujo != null) dibujo.enabled = true;
        }

        private void Awake()
        {
            if (collar == null) return;

            var go = new GameObject("CollarCuarzo");
            go.transform.SetParent(transform, false);
            raiz = go.transform;
            go.transform.localPosition = new Vector3(posicion.x, posicion.y, 0f);
            go.transform.localScale = Vector3.one * escala;

            dibujo = go.AddComponent<SpriteRenderer>();
            dibujo.sprite = collar;
            dibujo.enabled = Puesto;
            mostrado = CuarzoColor.Progreso();
            dibujo.color = CuarzoColor.Mezclar(mostrado);
            if (material != null) dibujo.sharedMaterial = material;

            var luis = GetComponent<SpriteRenderer>();
            if (luis != null)
            {
                dibujo.sortingLayerID = luis.sortingLayerID;
                dibujo.sortingOrder = luis.sortingOrder + ordenSobreLuis;
            }
        }

        /// <summary>
        /// Pone la argolla en otro lugar (AspectoLuis lo hace con cada cuadro: la cabeza cambia de sitio
        /// entre mirar a la derecha y a la izquierda). Mismas unidades que "posicion".
        /// </summary>
        public void MoverA(Vector2 nueva)
        {
            if (raiz != null) raiz.localPosition = new Vector3(nueva.x, nueva.y, 0f);
        }

        private void Update()
        {
            if (dibujo == null) return;
            mostrado = CuarzoColor.Acercar(mostrado);
            // Solo cambia el color: la transparencia la maneja LuisEnPrimerPlano.
            Color c = CuarzoColor.Mezclar(mostrado);
            c.a = dibujo.color.a;
            dibujo.color = c;
        }
    }
}
