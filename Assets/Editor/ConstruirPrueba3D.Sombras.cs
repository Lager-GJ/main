using Terror.Prueba3D;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// Las sombras que asustan (2026-12-30): las de las paredes que a oscuras se vuelven caras, la de
/// Luis con cuernos y los ojos que se acercan. Los dibujos son provisionales, hechos por código:
/// Assets/Recursos/Sombras (R = distancia al borde de la sombra normal, G = de la cara).
/// </summary>
public static partial class ConstruirPrueba3D
{
    private const string CarpetaSombras = "Assets/Recursos/Sombras";

    // Una por fila: pared (1 a 4), dibujo, centro y lado en píxeles, espejada, desde qué nivel, espera.
    // Van en pared vacía. En cada pared la primera sale desde el principio.
    private static readonly (int pared, string dibujo, float x, float y, float lado, bool espejo, int nivel, float espera)[] CarasEnLaPared =
    {
        (1, "Hierbas_Grito", 655f, 148f, 165f, false, 0, 4f),
        (1, "Florero_Sonrisa", 900f, 265f, 165f, false, 1, 9f),
        (1, "Ropa_Llanto", 318f, 250f, 145f, true, 3, 6f),
        (2, "Ropa_Llanto", 290f, 325f, 160f, false, 0, 4f),
        (2, "Hierbas_Grito", 895f, 165f, 170f, true, 1, 9f),
        (2, "Florero_Sonrisa", 520f, 120f, 160f, false, 3, 6f),
        (3, "Florero_Sonrisa", 245f, 115f, 150f, true, 0, 4.5f),
        (3, "Hierbas_Grito", 535f, 118f, 145f, false, 1, 9f),
        (3, "Ropa_Llanto", 905f, 270f, 155f, false, 3, 6f),
        (4, "Hierbas_Grito", 300f, 325f, 170f, false, 0, 4f),
        (4, "Ropa_Llanto", 125f, 215f, 150f, false, 1, 9f),
        (4, "Florero_Sonrisa", 465f, 325f, 135f, false, 3, 6f),
    };

    private static void Sombras(GameObject[] paredes, Transform luis, C camara, CambioPared3D cambio)
    {
        const float z = 5.95f;
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        foreach (var s in CarasEnLaPared)
        {
            var go = new GameObject("Cara_" + s.dibujo, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(paredes[s.pared - 1].transform, false);
            go.transform.position = C.Punto(s.x, s.y, z);
            float lado = s.lado * z / C.Focal;
            go.transform.localScale = new Vector3(s.espejo ? -lado : lado, lado, 1f);
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialDeSombra(s.dibujo, "Lumbre/SombraQueCambia", "_Formas", true);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            var cara = go.AddComponent<SombraConCara3D>();
            Poner(cara, "desdeNivel", s.nivel);
            Poner(cara, "espera", s.espera);
        }

        var deLuis = luis.gameObject.AddComponent<SombraDeLuis3D>();
        Poner(deLuis, "luis", luis.GetComponent<LuisEnPlano3D>());
        Poner(deLuis, "camara", camara);
        Poner(deLuis, "cambio", cambio);
        Poner(deLuis, "cuernos", QueTapaLaLuz("Cuernos"));
        Poner(deLuis, "figura", QueTapaLaLuz("Cuco_Figura"));

        var vista = Object.FindFirstObjectByType<VistaCuco3D>(FindObjectsInactive.Include);
        var ojos = vista.gameObject.AddComponent<OjosAOscuras3D>();
        Poner(ojos, "vista", vista);
        Poner(ojos, "luis", luis);
    }

    // datos: la textura guarda distancias, no colores.
    private static Material MaterialDeSombra(string nombre, string shader, string campo, bool datos)
    {
        string dibujo = $"{CarpetaSombras}/{nombre}.png", ruta = $"{Carpeta}/Sombra_{nombre}.mat";
        var ti = (TextureImporter)AssetImporter.GetAtPath(dibujo);
        if (ti.textureType != TextureImporterType.Default || ti.sRGBTexture == datos || ti.mipmapEnabled || ti.wrapMode != TextureWrapMode.Clamp)
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = !datos;
            ti.alphaIsTransparency = !datos;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = datos ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture(campo, AssetDatabase.LoadAssetAtPath<Texture2D>(dibujo));
        EditorUtility.SetDirty(m);
        return m;
    }

    // Igual que la sombra de Luis: no se ve, solo tapa la luz.
    private static Material QueTapaLaLuz(string nombre)
    {
        var m = MaterialDeSombra(nombre, "Universal Render Pipeline/Simple Lit", "_BaseMap", false);
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.SetFloat("_Cull", (float)CullMode.Off);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = (int)RenderQueue.AlphaTest;
        return m;
    }
}
