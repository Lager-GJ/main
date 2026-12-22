using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terror;
using Terror.Prueba3D;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// PRUEBA 3D (2026-12-21). Arma Prueba3D_Pared4.unity a partir del dibujo de la pared 4:
/// formas simples (piso, paredes, armario, repisas) con el dibujo proyectado encima desde la
/// cámara con la que se dibujó. Se puede volver a correr: reemplaza la escena y sus piezas.
///
/// Todas las medidas están en píxeles del dibujo (1000 x 562,5) más una profundidad en metros.
/// Con eso el resultado calza exacto con el dibujo cuando la cámara está en su sitio.
/// </summary>
public static class ConstruirPrueba3D
{
    private const string Carpeta = "Assets/Prueba3D";
    private const string Escena = "Assets/Scenes/Prueba3D_Pared4.unity";
    private const string Dibujo = "Assets/Recursos/Paredes/LUMBRE_FONDO_04.png";
    private const string Limpio = Carpeta + "/Pared4_Limpia.png";

    private const float ZArmario = 5.305f, ZRepisa1 = 5.59f, ZRepisa2 = 5.415f;
    private const float MedioCuarto = 2.5f; // metros del centro a cada pared lateral
    private static readonly Vector2 Oscuro = new Vector2(576f, 250f); // un punto de madera oscura, para los lados que no se dibujaron

    private static Material mDibujo, mLimpio;
    private static readonly List<Object> mallas = new List<Object>();

    // ---------- Siluetas (píxeles del dibujo) ----------

    private static Vector2[] Arriba(params float[] n) => Pares(n, 0f, 0f, 1f);
    // Medidas tomadas sobre el recorte de las repisas a tamaño real (3840), corrido (600, 80).
    private static Vector2[] Rep(params float[] n) => Pares(n, 600f, 80f, 3.84f);

    private static Vector2[] Pares(float[] n, float dx, float dy, float k)
    {
        var r = new Vector2[n.Length / 2];
        for (int i = 0; i < r.Length; i++) r[i] = new Vector2((n[i * 2] + dx) / k, (n[i * 2 + 1] + dy) / k);
        return r;
    }

    private static readonly (string nombre, float z, Vector2[] p)[] Siluetas =
    {
        ("Frazadas", 5.6f, Arriba(566,38, 570,27, 590,24, 640,24, 664,30, 667,38, 660,43, 671,50, 671,60, 664,66, 568,66, 562,58, 566,48)),
        ("Canasto", 5.6f, Arriba(697,32, 706,28, 748,28, 751,36, 745,42, 750,52, 741,66, 706,66, 698,52, 703,42)),
        ("Caja", 5.6f, Arriba(768,31, 776,29, 852,29, 854,42, 851,66, 771,66, 771,42)),
        ("Vela1", 5.72f, Rep(203,372, 206,332, 190,324, 192,318, 203,316, 203,222, 213,204, 224,218, 226,316, 238,318, 238,324, 224,332, 224,372)),
        ("Jarron", 5.75f, Rep(228,200, 250,155, 252,125, 270,118, 272,103, 304,95, 304,82, 295,65, 322,29, 347,65, 332,82, 332,96, 372,108, 392,128, 392,160, 428,222, 428,376, 278,376, 278,340, 226,290)),
        ("Gato", 5.68f, Rep(370,378, 372,300, 358,290, 355,240, 372,250, 395,250, 412,238, 416,268, 432,290, 460,330, 472,360, 466,376)),
        ("Tarro", 5.75f, Rep(470,374, 470,270, 459,262, 459,222, 504,212, 506,202, 524,202, 526,212, 571,225, 570,264, 560,272, 560,374)),
        ("Diploma", 5.88f, Rep(556,181, 784,181, 784,366, 582,366, 556,340)),
        ("Bol", 5.7f, Rep(605,376, 605,345, 628,305, 690,297, 766,318, 768,340, 781,350, 772,379)),
        ("Vela2", 5.75f, Rep(780,374, 775,238, 798,232, 800,220, 806,232, 826,240, 834,368, 812,376)),
        ("Mantel", 5.57f, Rep(150,383, 482,383, 285,549, 262,547)),
        ("Planta", 5.68f, Rep(172,712, 172,650, 140,650, 110,642, 130,600, 75,618, 58,608, 95,583, 95,548, 140,553, 116,510, 116,472, 163,490, 185,495, 232,515, 232,545, 330,539, 318,572, 292,574, 366,560, 362,602, 340,606, 292,606, 272,716, 180,714)),
        ("Frascos", 5.62f, Rep(372,710, 372,622, 402,618, 406,640, 418,640, 420,620, 428,618, 426,590, 466,592, 468,612, 490,612, 492,708)),
        ("Frasquito", 5.6f, Rep(293,692, 305,665, 312,648, 350,648, 354,664, 370,690, 356,713, 308,715)),
        ("Globo", 5.6f, Rep(504,610, 520,575, 565,560, 611,568, 628,605, 625,640, 610,672, 612,706, 590,717, 524,712, 520,672, 504,645)),
        ("Marco", 5.85f, Rep(730,487, 852,490, 810,688, 690,682)),
        ("Angel", 5.68f, Rep(590,478, 640,478, 666,518, 685,485, 715,476, 734,490, 736,525, 799,556, 775,581, 742,562, 736,612, 716,622, 714,668, 720,680, 716,708, 614,710, 614,680, 650,668, 654,610, 638,570, 654,540, 618,520)),
        ("Espejo", 5.92f, Arriba(424,140, 432,134, 455,130, 472,119, 490,130, 513,134, 522,140, 522,250, 513,257, 490,260, 472,267, 455,260, 432,257, 424,250)),
    };

    // ---------- Entrada ----------

    [MenuItem("Lumbre/Prueba 3D/Construir pared 4")]
    public static void Construir()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets", "Prueba3D");
        mallas.Clear();
        int indice = PrepararRender();
        PintarLimpio();
        mDibujo = MaterialSimple("Pared4_Dibujo", AssetDatabase.LoadAssetAtPath<Texture2D>(Dibujo), Color.white);
        mLimpio = MaterialSimple("Pared4_Limpia", AssetDatabase.LoadAssetAtPath<Texture2D>(Limpio), Color.white);

        // Lo que se reutiliza del juego sale de JUEGO.unity tal como está configurado.
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var juego = EditorSceneManager.OpenScene("Assets/Scenes/JUEGO.unity", OpenSceneMode.Additive);
        EditorSceneManager.SetActiveScene(escena);
        T Del<T>() where T : Component => juego.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).First();

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.24f);
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

        Cuarto();
        Armario(out var armario);
        Repisas();
        var raizObjetos = new GameObject("Objetos").transform;
        foreach (var s in Siluetas) Recorte(s.nombre, raizObjetos, s.p, s.z);
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Recursos/IMFellEnglish-Regular SDF.asset");
        Obstaculos();

        // Lo que se puede revisar (pedido de David, 2026-12-21): Luis camina hasta ahí y lo mira.
        // Textos provisionales.
        var armarioRevisable = Revisable(armario.gameObject, "Revisar el armario", new Vector2(1.05f, 5.15f), null);
        UnityEventTools.AddPersistentListener(EventoDe(armarioRevisable), armario.Entrar);
        Revisable(raizObjetos.Find("Espejo").gameObject, "Mirar el espejo", new Vector2(-0.15f, 5.65f),
            new[] { "Casi no me veo... está todo muy oscuro.", "Por un momento me pareció que había alguien atrás." });
        Revisable(raizObjetos.Find("Diploma").gameObject, "Mirar el diploma", new Vector2(-0.9f, 5.2f),
            new[] { "Un diploma viejo. El nombre ya no se lee." });
        Revisable(raizObjetos.Find("Frascos").gameObject, "Mirar los frascos", new Vector2(-1.3f, 5.2f),
            new[] { "Frascos con hierbas secas. Huelen a la abuelita." });

        // Fósforos: el mismo FosforoManager, con fósforos de sobra para poder probar.
        var goFosforo = new GameObject("FosforoManager");
        var fm = goFosforo.AddComponent<FosforoManager>();
        EditorUtility.CopySerialized(Del<FosforoManager>(), fm);
        Poner(fm, "luzFosforo", null);
        Poner(fm, "fosforosIniciales", 99);

        // Cámara.
        var goCam = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = goCam.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.allowHDR = false; // el formato HDR tiñe de morado y verde lo casi negro
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 12f;
        cam.fieldOfView = 2f * Mathf.Atan(C.Alto * 0.5f / C.Focal) * Mathf.Rad2Deg;
        goCam.transform.position = new Vector3(0f, C.AlturaOjo, 0f);
        goCam.AddComponent<AudioListener>();
        goCam.AddComponent<UniversalAdditionalCameraData>().SetRenderer(indice);
        var camara = goCam.AddComponent<C>();

        Luis(Del<AspectoLuis>(), Del<NinoController>(), camara, out Transform luis, out Transform punta);
        Poner(camara, "luis", luis);
        Poner(armario, "camara", camara);
        var raton = goCam.AddComponent<RatonPrueba3D>();
        Poner(raton, "luis", luis.GetComponent<MovimientoLuis3D>());
        Poner(raton, "camara", camara);
        Poner(raton, "fuente", fuente);

        var goLuz = new GameObject("LuzFosforo3D");
        goLuz.transform.position = new Vector3(0f, 1f, 4f);
        var luz = goLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 7f;
        luz.shadows = LightShadows.Soft;
        luz.shadowStrength = 0.92f;
        luz.shadowNearPlane = 0.1f;
        Poner(goLuz.AddComponent<UniversalAdditionalLightData>(), "m_AdditionalLightsShadowResolutionTier", 1); // media
        Poner(goLuz.AddComponent<LuzFosforo3D>(), "punta", punta);
        Poner(new GameObject("Medidor").AddComponent<MedidorPrueba3D>(), "luz", luz);

        // Las mallas van a un solo archivo.
        string rutaMallas = Carpeta + "/Pared4_Mallas.asset";
        AssetDatabase.DeleteAsset(rutaMallas);
        AssetDatabase.CreateAsset(mallas[0], rutaMallas);
        foreach (var m in mallas.Skip(1)) AssetDatabase.AddObjectToAsset(m, rutaMallas);

        EditorSceneManager.CloseScene(juego, true);
        EditorSceneManager.SaveScene(escena, Escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Prueba3D] Escena lista: {Escena}, {mallas.Count} mallas.");
    }

    // ---------- Render ----------

    // Agrega un renderer 3D al lado del 2D, que sigue siendo el predeterminado, y prende las
    // sombras de las luces puntuales. Devuelve el índice del renderer 3D.
    private static int PrepararRender()
    {
        const string ruta = "Assets/Settings/Renderer3D.asset";
        var r3d = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ruta);
        if (r3d == null)
        {
            r3d = ScriptableObject.CreateInstance<UniversalRendererData>();
            r3d.renderingMode = RenderingMode.Forward;
            var r2d = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Renderer2D.asset"));
            r3d.postProcessData = r2d.FindProperty("m_PostProcessData").objectReferenceValue as PostProcessData;
            AssetDatabase.CreateAsset(r3d, ruta);
        }

        var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset"));
        var lista = so.FindProperty("m_RendererDataList");
        int indice = -1;
        for (int i = 0; i < lista.arraySize; i++)
            if (lista.GetArrayElementAtIndex(i).objectReferenceValue == r3d) indice = i;
        if (indice < 0)
        {
            indice = lista.arraySize;
            lista.InsertArrayElementAtIndex(indice);
            lista.GetArrayElementAtIndex(indice).objectReferenceValue = r3d;
        }
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        return indice;
    }

    private static Material MaterialSimple(string nombre, Texture2D tex, Color color)
    {
        string ruta = $"{Carpeta}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetColor("_SpecColor", Color.black);
        m.SetFloat("_SpecularHighlights", 0f);
        m.DisableKeyword("_SPECULAR_COLOR");
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Cuarto ----------

    private static void Cuarto()
    {
        var raiz = new GameObject("Cuarto").transform;
        const float cerca = 3.6f, techo = 2.7f;
        float x = MedioCuarto, f = C.Fondo;
        Rejilla("ParedFondo", raiz, mLimpio, new Vector3(-x, techo, f), new Vector3(x, techo, f), new Vector3(x, 0, f), new Vector3(-x, 0, f), 1, 1);
        Rejilla("Piso", raiz, mLimpio, new Vector3(-x, 0, f), new Vector3(x, 0, f), new Vector3(x, 0, cerca), new Vector3(-x, 0, cerca), 40, 40);
        Rejilla("ParedIzquierda", raiz, mLimpio, new Vector3(-x, techo, cerca), new Vector3(-x, techo, f), new Vector3(-x, 0, f), new Vector3(-x, 0, cerca), 40, 12);
        Rejilla("ParedDerecha", raiz, mLimpio, new Vector3(x, techo, f), new Vector3(x, techo, cerca), new Vector3(x, 0, cerca), new Vector3(x, 0, f), 40, 12);
    }

    // ---------- Armario ----------

    private static void Armario(out ArmarioPrueba3D control)
    {
        var raiz = new GameObject("Armario");
        control = raiz.AddComponent<ArmarioPrueba3D>();
        Transform t = raiz.transform;
        const float x0 = 571.4f, x1 = 879.7f, y0 = 64.5f, y1 = 442f, z = ZArmario;
        const float puerta0 = 682f, puertaM = 773.7f, puerta1 = 868.7f;
        const float p0 = 74.2f, p1 = 340.6f, c0 = 346.4f, c1 = 381f, c2 = 387f, c3 = 430f;

        // Frente fijo: la puerta de la izquierda y el marco. Quedan huecos para lo que se abre.
        Frente("Frente_Izquierda", t, x0, y0, puerta0, y1, z);
        Frente("Frente_Derecha", t, puerta1, y0, x1, y1, z);
        Frente("Marco_Arriba", t, puerta0, y0, puerta1, p0, z);
        Frente("Marco_Medio", t, puerta0, p1, puerta1, c0, z);
        Frente("Marco_Cajones", t, puerta0, c1, puerta1, c2, z);
        Frente("Marco_Abajo", t, puerta0, c3, puerta1, y1, z);

        // Costado izquierdo: es el que se ve en el dibujo.
        Vector3 f0 = C.Punto(x0, y0, z), f1 = C.Punto(x0, y1, z), b0 = C.Punto(558f, 68.5f, 5.99f);
        Rejilla("Costado_Izquierdo", t, mDibujo, b0, f0, f1, new Vector3(b0.x, 0f, 5.99f), 24, 12);
        // Lados que no se dibujaron: madera oscura lisa.
        Vector3 d0 = C.Punto(x1, y0, z), d1 = C.Punto(x1, y1, z);
        Liso("Costado_Derecho", t, d0, Atras(d0), Atras(d1), d1);
        Liso("Techo", t, Atras(f0), Atras(d0), d0, f0);
        // Por dentro.
        Vector3 i0 = C.Punto(puerta0, p0, z), i1 = C.Punto(puerta0, c3, z), j0 = C.Punto(puerta1, p0, z), j1 = C.Punto(puerta1, c3, z);
        Liso("Dentro_Fondo", t, Atras(i0), Atras(j0), Atras(j1), Atras(i1));
        Liso("Dentro_Izquierda", t, i0, Atras(i0), Atras(i1), i1);
        Liso("Dentro_Derecha", t, Atras(j0), j0, j1, Atras(j1));
        Vector3 e0 = C.Punto(puerta0, p1, z), e1 = C.Punto(puerta1, p1, z);
        Liso("Dentro_Estante", t, Atras(e0), Atras(e1), e1, e0);

        Caja("Puerta_Izquierda", t, puerta0, p0, puertaM, p1, z, 0.03f, true, new Vector3(0f, 105f, 0f), Vector3.zero);
        Caja("Puerta_Derecha", t, puertaM, p0, puerta1, p1, z, 0.03f, false, new Vector3(0f, -105f, 0f), Vector3.zero);
        Caja("Cajon_Arriba", t, puerta0, c0, puerta1, c1, z, 0.45f, true, Vector3.zero, new Vector3(0f, 0f, -0.32f));
        Caja("Cajon_Abajo", t, puerta0, c2, puerta1, c3, z, 0.45f, true, Vector3.zero, new Vector3(0f, 0f, -0.32f));

        // Para el clic: el cuerpo entero, apenas detrás de las puertas y los cajones.
        var col = raiz.AddComponent<BoxCollider>();
        Vector3 min = new Vector3(f0.x, 0f, z + 0.05f), max = new Vector3(d0.x, f0.y, 5.98f);
        col.center = (min + max) * 0.5f;
        col.size = max - min;
    }

    private static Vector3 Atras(Vector3 p) => new Vector3(p.x, p.y, 5.97f);

    private static void Frente(string n, Transform padre, float x0, float y0, float x1, float y1, float z) =>
        Rejilla(n, padre, mDibujo, C.Punto(x0, y0, z), C.Punto(x1, y0, z), C.Punto(x1, y1, z), C.Punto(x0, y1, z), 1, 1);

    private static void Liso(string n, Transform padre, Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
        Rejilla(n, padre, mDibujo, a, b, c, d, 1, 1, Oscuro);

    // Una caja con el dibujo al frente y madera lisa en los demás lados. Gira desde un borde.
    private static void Caja(string nombre, Transform padre, float x0, float y0, float x1, float y1, float z, float fondo,
        bool bordeIzquierdo, Vector3 giro, Vector3 corrida)
    {
        Vector3 a = C.Punto(x0, y0, z), b = C.Punto(x1, y0, z), c = C.Punto(x1, y1, z), d = C.Punto(x0, y1, z);
        Vector3 origen = bordeIzquierdo ? d : c, h = new Vector3(0f, 0f, fondo);
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = origen;

        var malla = new Constructor();
        malla.Cara(a, b, c, d, 1, 1, null);
        malla.Cara(b + h, a + h, d + h, c + h, 1, 1, Oscuro);
        malla.Cara(a + h, a, d, d + h, 1, 1, Oscuro);
        malla.Cara(b, b + h, c + h, c, 1, 1, Oscuro);
        malla.Cara(d, c, c + h, d + h, 1, 1, Oscuro);
        if (fondo < 0.1f) malla.Cara(a + h, b + h, b, a, 1, 1, Oscuro);
        else
        {
            // Un cajón: abierto por arriba, se ven el piso y los lados por dentro.
            Vector3 s = Vector3.up * 0.01f;
            malla.Cara(d + h + s, c + h + s, c + s, d + s, 1, 1, Oscuro);
            malla.Cara(a, a + h, d + h, d, 1, 1, Oscuro);
            malla.Cara(b + h, b, c, c + h, 1, 1, Oscuro);
            malla.Cara(a + h, b + h, c + h, d + h, 1, 1, Oscuro);
        }
        malla.Poner(go, nombre, mDibujo, -origen);

        var col = go.AddComponent<BoxCollider>();
        col.center = (a + c + h) * 0.5f - origen;
        col.size = new Vector3(b.x - a.x, a.y - d.y, fondo);
        var pieza = go.AddComponent<PiezaQueAbre3D>();
        Poner(pieza, "giroAbierta", giro);
        Poner(pieza, "corridaAbierta", corrida);
    }

    // ---------- Repisas y recortes ----------

    private static void Repisas()
    {
        var raiz = new GameObject("Repisas").transform;
        Repisa("Repisa_Arriba", raiz, Rep(71, 383, 820, 443, 899, 363), ZRepisa1);
        Repisa("Repisa_Abajo", raiz, Rep(74, 727, 822, 783, 898, 665), ZRepisa2);
    }

    // p: esquina de arriba a la izquierda del frente, esquina de abajo a la derecha, y esquina de atrás a la derecha.
    private static void Repisa(string nombre, Transform padre, Vector2[] p, float z)
    {
        Vector3 a = C.Punto(p[0].x, p[0].y, z), c = C.Punto(p[1].x, p[1].y, z);
        Vector3 b = new Vector3(c.x, a.y, z), d = new Vector3(a.x, c.y, z);
        Vector3 At(Vector3 v) => new Vector3(v.x, v.y, C.Fondo - 0.01f);
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var m = new Constructor();
        m.Cara(a, b, c, d, 1, 1, null);                       // frente
        m.Cara(At(a), At(b), b, a, 12, 8, null);              // arriba
        m.Cara(b, At(b), At(c), c, 8, 1, null);               // costado derecho, dibujado
        m.Cara(At(a), a, d, At(d), 1, 1, p[0] + Vector2.one * 5f);
        m.Cara(d, c, At(c), At(d), 1, 1, p[0] + Vector2.one * 5f);
        m.Poner(go, nombre, mDibujo, Vector3.zero);
    }

    private static void Recorte(string nombre, Transform padre, Vector2[] px, float z)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var m = new Constructor();
        int b = m.v.Count;
        foreach (var p in px) m.Vertice(C.Punto(p.x, p.y, z), Vector3.back, null);
        foreach (int i in Triangular(px)) m.t.Add(b + i);
        m.Poner(go, nombre, mDibujo, Vector3.zero);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    // ---------- Luis ----------

    private static void Luis(AspectoLuis aspecto, NinoController nino, C camara, out Transform luis, out Transform punta)
    {
        // Mismo lugar y tamaño que en JUEGO: allá la pared mide 1000 px = 3171 unidades y Luis
        // tiene los pies en el píxel 471, que en el piso cae a unos 4,94 m de la cámara.
        const float z = 4.94f, metrosPorUnidad = z / C.Focal / 3.171f;
        float escala = Mathf.Abs(nino.transform.localScale.x) * metrosPorUnidad;
        var go = new GameObject("Luis");
        luis = go.transform;
        float y = C.Punto(0f, 281.25f + (-708f - nino.transform.position.y) / 3.171f, z).y;
        luis.position = new Vector3(-0.3f, y, z);
        luis.localScale = Vector3.one * escala;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = nino.GetComponent<SpriteRenderer>().sprite;
        var n = go.AddComponent<NinoController>();
        EditorUtility.CopySerialized(nino, n);
        Poner(n, "velocidad", 1.42f); // 1000 unidades por segundo en JUEGO
        Poner(n, "limiteIzquierdo", -1.95f);
        Poner(n, "limiteDerecho", 1.95f);
        Poner(n, "animator", null);

        punta = new GameObject("Punta").transform;
        punta.SetParent(luis, false);
        var a = go.AddComponent<AspectoLuis>();
        EditorUtility.CopySerialized(aspecto, a);
        var so = new SerializedObject(a);
        var seguir = so.FindProperty("seguirPunta");
        seguir.arraySize = 1;
        seguir.GetArrayElementAtIndex(0).objectReferenceValue = punta;
        so.ApplyModifiedPropertiesWithoutUndo();

        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        MeshRenderer Plano(string nombre, string shader)
        {
            string ruta = $"{Carpeta}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, ruta); }
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            var p = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
            p.transform.SetParent(go.transform, false);
            p.GetComponent<MeshFilter>().sharedMesh = quad;
            var r = p.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }
        var dibujo = Plano("Luis_Dibujo", "Universal Render Pipeline/Unlit");
        dibujo.shadowCastingMode = ShadowCastingMode.Off;
        var sombra = Plano("Luis_Sombra", "Universal Render Pipeline/Simple Lit");
        sombra.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        var plano = go.AddComponent<LuisEnPlano3D>();
        Poner(plano, "origen", sr);
        Poner(plano, "dibujo", dibujo);
        Poner(plano, "sombra", sombra);
        Poner(plano, "camara", camara);

        // Camina también hacia el fondo y hasta donde se hace clic (2026-12-21).
        var mov = go.AddComponent<MovimientoLuis3D>();
        Poner(mov, "nino", n);
        Poner(mov, "camara", camara);
    }

    // ---------- Lo que se revisa y lo que cierra el paso ----------

    private static TMP_FontAsset fuente;

    private static Interactuable3D Revisable(GameObject go, string etiqueta, Vector2 llegada, string[] textos)
    {
        if (go.GetComponentInChildren<Collider>() == null)
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        var it = go.AddComponent<Interactuable3D>();
        Poner(it, "etiqueta", etiqueta);
        Poner(it, "llegada", llegada);
        Poner(it, "fuente", fuente);
        if (textos != null) Poner(it, "textos", textos);
        return it;
    }

    private static UnityEngine.Events.UnityEvent EventoDe(Interactuable3D it)
    {
        var campo = typeof(Interactuable3D).GetField("alRevisar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var ev = (UnityEngine.Events.UnityEvent)campo.GetValue(it);
        if (ev == null) { ev = new UnityEngine.Events.UnityEvent(); campo.SetValue(it, ev); }
        return ev;
    }

    // Cajas invisibles que Luis no puede atravesar (el armario ya tiene la suya). Van en
    // Ignore Raycast: así no le quitan los clics a lo que está detrás.
    private static void Obstaculos()
    {
        var raiz = new GameObject("Obstaculos").transform;
        void Caja(string nombre, float x0, float x1, float z0, float z1)
        {
            var go = new GameObject(nombre) { layer = 2 };
            go.transform.SetParent(raiz, false);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3((x0 + x1) * 0.5f, 1f, (z0 + z1) * 0.5f);
            col.size = new Vector3(x1 - x0, 2f, z1 - z0);
        }
        // Las repisas están a la altura de la cabeza de Luis: no se mete debajo.
        Vector3 a = C.Punto(Rep(71f, 0f)[0].x, 300f, ZRepisa2), b = C.Punto(Rep(899f, 0f)[0].x, 300f, ZRepisa2);
        Caja("Bajo_Repisas", a.x - 0.05f, b.x + 0.05f, ZRepisa2, C.Fondo);
    }

    // ---------- Mallas ----------

    private static Vector2 Uv(Vector3 p) => new Vector2(
        (C.FugaX + p.x * C.Focal / p.z) / C.Ancho,
        1f - (C.FugaY + (C.AlturaOjo - p.y) * C.Focal / p.z) / C.Alto);

    private static void Rejilla(string nombre, Transform padre, Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int nx, int ny, Vector2? fijo = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var m = new Constructor();
        m.Cara(a, b, c, d, nx, ny, fijo);
        m.Poner(go, nombre, mat, Vector3.zero);
        // Paredes y tablas de una sola cara: que hagan sombra miren hacia donde miren.
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    private class Constructor
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        public void Vertice(Vector3 p, Vector3 normal, Vector2? fijo)
        {
            v.Add(p);
            n.Add(normal);
            uv.Add(fijo.HasValue ? new Vector2(fijo.Value.x / C.Ancho, 1f - fijo.Value.y / C.Alto) : Uv(p));
        }

        // Esquinas en el sentido del reloj vistas desde afuera: arriba izq., arriba der., abajo der., abajo izq.
        // Dividida en nx por ny: en las caras inclinadas el dibujo se deforma si hay pocos puntos.
        public void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int nx, int ny, Vector2? fijo)
        {
            int ini = v.Count;
            Vector3 normal = Vector3.Cross(b - a, d - a).normalized;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = i / (float)nx, y = j / (float)ny;
                    Vertice(Vector3.Lerp(Vector3.Lerp(a, b, x), Vector3.Lerp(d, c, x), y), normal, fijo);
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int p = ini + j * (nx + 1) + i, q = p + 1, r = p + nx + 1, s = r + 1;
                    t.AddRange(new[] { p, q, s, p, s, r });
                }
        }

        public void Poner(GameObject go, string nombre, Material mat, Vector3 corrida)
        {
            var m = new Mesh { name = nombre };
            m.SetVertices(v.Select(p => p + corrida).ToList());
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            mallas.Add(m);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    // Corta un polígono en triángulos (recorte de orejas), en el sentido del reloj visto en pantalla.
    private static List<int> Triangular(Vector2[] p)
    {
        float Cruz(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        float area = 0f;
        for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; area += p[i].x * q.y - q.x * p[i].y; }
        var idx = Enumerable.Range(0, p.Length).ToList();
        if (area < 0f) idx.Reverse(); // con la y hacia abajo, área positiva = sentido del reloj
        var r = new List<int>();
        int seguro = 0;
        while (idx.Count > 3 && seguro++ < 1000)
            for (int i = 0; i < idx.Count; i++)
            {
                int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                if (Cruz(p[a], p[b], p[c]) <= 0f) continue;
                if (idx.Any(k => k != a && k != b && k != c && Cruz(p[a], p[b], p[k]) >= 0f && Cruz(p[b], p[c], p[k]) >= 0f && Cruz(p[c], p[a], p[k]) >= 0f)) continue;
                r.AddRange(new[] { a, b, c });
                idx.RemoveAt(i);
                break;
            }
        r.AddRange(idx.Take(3));
        return r;
    }

    // ---------- Pared sin muebles ----------

    // Relleno PROVISIONAL de lo que tapan el armario, las repisas y el espejo: el tono se saca de
    // los bordes del hueco y la textura de un pedazo de pared vacía. El arte final va a reemplazar esto.
    private static void PintarLimpio()
    {
        const int w = 1920, h = 1080;
        const float k = w / C.Ancho;
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(Dibujo));
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(tex, rt);
        RenderTexture.active = rt;
        var chica = new Texture2D(w, h, TextureFormat.RGB24, false);
        chica.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        // De acá en más, y hacia abajo como en el dibujo.
        Color[] crudo = chica.GetPixels(), src = new Color[w * h];
        for (int y = 0; y < h; y++) System.Array.Copy(crudo, (h - 1 - y) * w, src, y * w, w);

        var hueco = new bool[w * h];
        void Marcar(Vector2[] p, float margen)
        {
            int x0 = Mathf.Max(0, (int)((p.Min(q => q.x) - margen) * k)), x1 = Mathf.Min(w - 1, (int)((p.Max(q => q.x) + margen) * k));
            int y0 = Mathf.Max(0, (int)((p.Min(q => q.y) - margen) * k)), y1 = Mathf.Min(h - 1, (int)((p.Max(q => q.y) + margen) * k));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (Dentro(p, new Vector2(x / k, y / k), margen)) hueco[y * w + x] = true;
        }
        foreach (var s in Siluetas) Marcar(s.p, 5f);
        Marcar(Arriba(555, 62, 884, 62, 884, 445, 555, 445), 2f);
        Marcar(Arriba(880, 70, 890, 70, 936, 398, 880, 398), 2f); // su sombra pintada: ahora la hace la luz
        Marcar(Rep(71, 383, 175, 363, 975, 363, 975, 445, 71, 445), 3f);
        Marcar(Rep(74, 727, 200, 660, 970, 660, 970, 785, 74, 785), 3f);

        // Piso: las tablas van de lado a lado, así que se copia el mismo renglón de más a la izquierda.
        int piso = (int)(394f * k), salto = (int)(330f * k);
        var dst = (Color[])src.Clone();
        for (int y = piso; y < h; y++)
            for (int x = salto; x < w; x++)
                if (hueco[y * w + x]) dst[y * w + x] = src[y * w + x - salto];

        // Pared: tono promediado desde los bordes (en chico) más el grano de una zona vacía.
        const int f = 8;
        int cw = w / f, ch = piso / f + 1;
        var tono = new Color[cw * ch];
        var libre = new bool[cw * ch];
        for (int y = 0; y < ch; y++)
            for (int x = 0; x < cw; x++)
            {
                Color s = Color.clear; int n = 0; bool tapado = false;
                for (int j = 0; j < f; j++)
                    for (int i = 0; i < f; i++)
                    {
                        int q = Mathf.Min(piso - 1, y * f + j) * w + x * f + i;
                        if (hueco[q]) tapado = true; else { s += src[q]; n++; }
                    }
                libre[y * cw + x] = !tapado;
                tono[y * cw + x] = n > 0 ? s / n : new Color(0.25f, 0.25f, 0.25f);
            }
        for (int it = 0; it < 4000; it++)
            for (int y = 0; y < ch; y++)
                for (int x = 0; x < cw; x++)
                {
                    int q = y * cw + x;
                    if (libre[q]) continue;
                    tono[q] = (tono[y * cw + Mathf.Max(0, x - 1)] + tono[y * cw + Mathf.Min(cw - 1, x + 1)] +
                               tono[Mathf.Max(0, y - 1) * cw + x] + tono[Mathf.Min(ch - 1, y + 1) * cw + x]) * 0.25f;
                }

        int gx = (int)(405 * k), gy = (int)(285 * k), gw = (int)(120 * k), gh = (int)(90 * k);
        float Gris(Color c) => c.grayscale;
        float Media(int cx, int cy)
        {
            float s = 0f;
            for (int j = -4; j <= 4; j += 2) for (int i = -4; i <= 4; i += 2) s += Gris(src[(cy + j * 3) * w + cx + i * 3]);
            return s / 25f;
        }
        int Rebote(int a, int n) { a %= 2 * n; return a < n ? a : 2 * n - 1 - a; }
        for (int y = 0; y < piso; y++)
            for (int x = 0; x < w; x++)
            {
                if (!hueco[y * w + x]) continue;
                float u = Mathf.Clamp((x + 0.5f) / f - 0.5f, 0f, cw - 1.001f), v = Mathf.Clamp((y + 0.5f) / f - 0.5f, 0f, ch - 1.001f);
                int i = (int)u, j = (int)v;
                Color t = Color.Lerp(Color.Lerp(tono[j * cw + i], tono[j * cw + i + 1], u - i),
                                     Color.Lerp(tono[(j + 1) * cw + i], tono[(j + 1) * cw + i + 1], u - i), v - j);
                int px = gx + Rebote(x, gw), py = gy + Rebote(y, gh);
                float grano = Gris(src[py * w + px]) - Media(px, py);
                dst[y * w + x] = new Color(t.r + grano, t.g + grano, t.b + grano, 1f);
            }

        for (int y = 0; y < h; y++) System.Array.Copy(dst, y * w, crudo, (h - 1 - y) * w, w);
        chica.SetPixels(crudo);
        File.WriteAllBytes(Limpio, chica.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(chica);
        AssetDatabase.ImportAsset(Limpio);
        var ti = (TextureImporter)AssetImporter.GetAtPath(Limpio);
        ti.textureType = TextureImporterType.Default;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
    }

    private static bool Dentro(Vector2[] p, Vector2 q, float margen)
    {
        bool d = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
        {
            if ((p[i].y > q.y) != (p[j].y > q.y) && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) d = !d;
            Vector2 ab = p[j] - p[i];
            float t = Mathf.Clamp01(Vector2.Dot(q - p[i], ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            if ((p[i] + ab * t - q).sqrMagnitude <= margen * margen) return true;
        }
        return d;
    }

    // ---------- Campos privados ----------

    private static void Poner(Object o, string campo, object valor)
    {
        var so = new SerializedObject(o);
        var p = so.FindProperty(campo);
        if (p == null) throw new System.Exception($"{o.GetType().Name} no tiene el campo {campo}");
        switch (valor)
        {
            case float f: p.floatValue = f; break;
            case int i: p.intValue = i; break;
            case Vector3 v: p.vector3Value = v; break;
            case Vector2 v2: p.vector2Value = v2; break;
            case string s: p.stringValue = s; break;
            case string[] lista:
                p.arraySize = lista.Length;
                for (int k = 0; k < lista.Length; k++) p.GetArrayElementAtIndex(k).stringValue = lista[k];
                break;
            default: p.objectReferenceValue = valor as Object; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
