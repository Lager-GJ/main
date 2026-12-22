using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Terror.UI
{
    /// <summary>
    /// Banda oscura detrás de un mensaje, del tamaño de sus letras: sobre los cuadros y la
    /// pared iluminada el contorno solo no alcanzaba para leerlo (video del 21/12).
    /// La banda es un hermano anterior del texto (un hijo se dibujaría encima).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class FondoMensaje : MonoBehaviour
    {
        private static readonly Vector2 Margen = new Vector2(56f, 24f);

        private TMP_Text texto;
        private Image banda;

        public static void Poner(TMP_Text t)
        {
            if (t != null && t.GetComponent<FondoMensaje>() == null)
                t.gameObject.AddComponent<FondoMensaje>();
        }

        private void Awake()
        {
            texto = GetComponent<TMP_Text>();
            var go = new GameObject("Fondo_" + name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            go.transform.SetParent(transform.parent, false);
            go.transform.SetSiblingIndex(transform.GetSiblingIndex());
            banda = go.GetComponent<Image>();
            banda.sprite = ArteUI.Relleno(24);
            banda.type = Image.Type.Sliced;
            banda.color = new Color(0f, 0f, 0f, 0.72f);
            banda.raycastTarget = false;
            banda.enabled = false;
        }

        private void LateUpdate()
        {
            if (banda == null) return;
            Bounds limites = texto.textBounds;
            bool visible = texto.enabled && limites.size.x > 0f && limites.size.y > 0f;
            banda.enabled = visible;
            if (!visible) return;

            RectTransform rt = banda.rectTransform;
            rt.position = transform.TransformPoint(limites.center);
            rt.localScale = transform.localScale;
            rt.sizeDelta = (Vector2)limites.size + Margen;
        }

        // Se apaga solo la imagen: cambiar de activo un objeto mientras se apaga el panel da error.
        private void OnDisable()
        {
            if (banda != null) banda.enabled = false;
        }

        private void OnDestroy()
        {
            if (banda != null) Destroy(banda.gameObject);
        }
    }
}
