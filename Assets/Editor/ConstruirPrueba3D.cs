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
/// PRUEBA 3D (2026-12-21). Arma Prueba3D_Cuarto.unity a partir de los dibujos de las paredes:
/// formas simples (piso, paredes, muebles) con el dibujo proyectado encima desde la cámara con
/// la que se dibujó. Cada pared es su propio escenario bajo una raíz "ParedN"; CambioPared3D
/// deja una sola activa. Lo común está acá; cada pared, en ConstruirPrueba3D.ParedN.cs. Se puede volver a correr: reemplaza la escena y sus piezas.
///
/// Todas las medidas están en píxeles del dibujo (1000 x 562,5) más una profundidad en metros.
/// Con eso el resultado calza exacto con el dibujo cuando la cámara está en su sitio.
/// </summary>
public static partial class ConstruirPrueba3D
{
    private const string Carpeta = "Assets/Prueba3D";
    private const string Escena = "Assets/Scenes/Prueba3D_Cuarto.unity";

    private const float MedioCuarto = 2.5f; // metros del centro a cada pared lateral
    private static Vector2 Oscuro; // un punto de madera oscura del dibujo, para los lados que no se dibujaron

    private static Material mDibujo, mLimpio;
    private static readonly Dictionary<int, (Material, Vector2)> dibujos = new Dictionary<int, (Material, Vector2)>();

    // Para sumarle piezas a una pared que ya se armó: cada una tiene su dibujo.
    private static void VolverA(int pared) => (mDibujo, Oscuro) = dibujos[pared];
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

    // Prepara los materiales de una pared: su dibujo y su copia sin muebles.
    private static GameObject NuevaPared(int n, Vector2 oscuro, IEnumerable<(Vector2[], float)> huecos, Rect grano)
    {
        string dibujo = $"Assets/Recursos/Paredes/LUMBRE_FONDO_0{n}.png", limpio = $"{Carpeta}/Pared{n}_Limpia.png";
        PintarLimpio(dibujo, limpio, huecos, grano);
        mDibujo = MaterialSimple($"Pared{n}_Dibujo", AssetDatabase.LoadAssetAtPath<Texture2D>(dibujo), Color.white);
        mLimpio = MaterialSimple($"Pared{n}_Limpia", AssetDatabase.LoadAssetAtPath<Texture2D>(limpio), Color.white);
        Oscuro = oscuro;
        dibujos[n] = (mDibujo, Oscuro);
        var pared = new GameObject("Pared" + n);
        Cuarto(pared.transform);
        return pared;
    }

    // ---------- Entrada ----------

    [MenuItem("Lumbre/Prueba 3D/Construir el cuarto")]
    public static void Construir()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets", "Prueba3D");
        mallas.Clear();
        int indice = PrepararRender();

        // Lo que se reutiliza del juego sale de JUEGO.unity tal como está configurado.
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var juego = EditorSceneManager.OpenScene("Assets/Scenes/JUEGO.unity", OpenSceneMode.Additive);
        EditorSceneManager.SetActiveScene(escena);
        T Del<T>() where T : Component => juego.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).First();

        AmbienteDelCuarto();
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Recursos/IMFellEnglish-Regular SDF.asset");
        var pared1 = Pared1();
        var pared2 = Pared2();
        var pared3 = Pared3();
        var pared4 = Pared4(out var armario);
        pared3.SetActive(false);
        pared2.SetActive(false);
        pared4.SetActive(false);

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
        var cambio = new GameObject("CambioDePared").AddComponent<CambioPared3D>();
        Poner(cambio, "luis", luis.GetComponent<MovimientoLuis3D>());
        Poner(cambio, "camara", camara);
        var so = new SerializedObject(cambio);
        var lista = so.FindProperty("paredes"); // en el orden en que se recorren
        var enOrden = new[] { pared1, pared2, pared3, pared4 };
        lista.arraySize = enOrden.Length;
        for (int i = 0; i < enOrden.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = enOrden[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Poner(armario, "camara", camara);
        var raton = goCam.AddComponent<RatonPrueba3D>();
        Poner(raton, "luis", luis.GetComponent<MovimientoLuis3D>());
        Poner(raton, "camara", camara);
        Poner(raton, "fuente", fuente);

        var goLuz = new GameObject("LuzFosforo3D");
        goLuz.transform.position = new Vector3(0f, 1f, 4f);
        var luz = goLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 2.8f; // solo alrededor de Luis: el resto queda negro (30/12; antes 7)
        luz.shadows = LightShadows.Soft;
        luz.shadowStrength = 0.92f;
        luz.shadowNearPlane = 0.1f;
        Poner(goLuz.AddComponent<UniversalAdditionalLightData>(), "m_AdditionalLightsShadowResolutionTier", 1); // media
        var llama = goLuz.AddComponent<LuzFosforo3D>();
        Poner(llama, "punta", punta);
        Poner(new GameObject("Medidor").AddComponent<MedidorPrueba3D>(), "luz", luz);

        // Las mallas van a un solo archivo.
        string rutaMallas = Carpeta + "/Cuarto_Mallas.asset";
        AssetDatabase.DeleteAsset(rutaMallas);
        AssetDatabase.CreateAsset(mallas[0], rutaMallas);
        foreach (var m in mallas.Skip(1)) AssetDatabase.AddObjectToAsset(m, rutaMallas);

        TraerPartida(juego, escena);
        Acertijo(pared1, pared2, pared3, armario);
        Cuco(juego, pared1, pared3, pared4, armario);
        Sombras(enOrden, luis, camara, cambio);
        EditorSceneManager.CloseScene(juego, true);
        EditorSceneManager.SaveScene(escena, Escena);
        Menu(pared1, luis, llama, camara);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Prueba3D] Escena lista: {Escena}, {mallas.Count} mallas.");
    }

    private static void AmbienteDelCuarto()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.48f);
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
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

    private static void Cuarto(Transform pared)
    {
        var raiz = new GameObject("Cuarto").transform;
        raiz.SetParent(pared, false);
        const float cerca = 3.6f, techo = 2.7f;
        float x = MedioCuarto, f = C.Fondo;
        Rejilla("ParedFondo", raiz, mLimpio, new Vector3(-x, techo, f), new Vector3(x, techo, f), new Vector3(x, 0, f), new Vector3(-x, 0, f), 1, 1);
        Rejilla("Piso", raiz, mLimpio, new Vector3(-x, 0, f), new Vector3(x, 0, f), new Vector3(x, 0, cerca), new Vector3(-x, 0, cerca), 40, 40);
        Rejilla("ParedIzquierda", raiz, mLimpio, new Vector3(-x, techo, cerca), new Vector3(-x, techo, f), new Vector3(-x, 0, f), new Vector3(-x, 0, cerca), 40, 12);
        Rejilla("ParedDerecha", raiz, mLimpio, new Vector3(x, techo, f), new Vector3(x, techo, cerca), new Vector3(x, 0, cerca), new Vector3(x, 0, f), 40, 12);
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
        const float z = 4.7f, metrosPorUnidad = z / C.Focal / 3.171f;
        float escala = Mathf.Abs(nino.transform.localScale.x) * metrosPorUnidad;
        var go = new GameObject("Luis");
        luis = go.transform;
        float y = C.Punto(0f, 281.25f + (-708f - nino.transform.position.y) / 3.171f, z).y;
        luis.position = new Vector3(-1.1f, y, z);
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
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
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

    // Caja invisible que Luis no puede atravesar. Va en Ignore Raycast: así no le quita los
    // clics a lo que está detrás.
    private static void Obstaculo(Transform padre, string nombre, float x0, float x1, float z0, float z1)
    {
        var go = new GameObject("Obstaculo_" + nombre) { layer = 2 };
        go.transform.SetParent(padre, false);
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3((x0 + x1) * 0.5f, 1f, (z0 + z1) * 0.5f);
        col.size = new Vector3(x1 - x0, 2f, z1 - z0);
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
    // 'huecos' = siluetas a borrar; 'grano' = rectángulo de pared vacía (x, y, ancho, alto).
    private static void PintarLimpio(string dibujo, string salida, IEnumerable<(Vector2[] p, float margen)> huecos, Rect zona)
    {
        const int w = 1920, h = 1080;
        const float k = w / C.Ancho;
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(dibujo));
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
        foreach (var hueco1 in huecos) Marcar(hueco1.p, hueco1.margen);

        // Piso: las tablas van de lado a lado, así que se copia el mismo renglón de más a la izquierda.
        int piso = (int)(394f * k), salto = (int)(97f * k);
        var dst = (Color[])src.Clone();
        for (int y = piso; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!hueco[y * w + x]) continue;
                int q = x;
                while (q - salto >= 0 && hueco[y * w + q]) q -= salto;
                while (q + salto < w && hueco[y * w + q]) q += salto;
                dst[y * w + x] = src[y * w + q];
            }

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

        int gx = (int)(zona.x * k), gy = (int)(zona.y * k), gw = (int)(zona.width * k), gh = (int)(zona.height * k);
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
        File.WriteAllBytes(salida, chica.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(chica);
        AssetDatabase.ImportAsset(salida);
        var ti = (TextureImporter)AssetImporter.GetAtPath(salida);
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
            case bool b: p.boolValue = b; break;
            case Sprite[] dibujos3:
                p.arraySize = dibujos3.Length;
                for (int k = 0; k < dibujos3.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = dibujos3[k];
                break;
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
