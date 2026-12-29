using System.Linq;
using Terror;
using Terror.Prueba3D;
using Terror.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// La cadena del cuarto 1 en 3D: velador (fósforos), foto del campo y agenda (pared 3),
/// neceser con 1987 (pared 2), llave, cajón del armario y lata. El candado, la cerradura,
/// la lata y la pantalla final son los del juego 2D.
/// </summary>
public static partial class ConstruirPrueba3D
{
    private static PartidaPrueba3D partida;
    private static CandadoNumerico neceser;
    private static Cerradura cajonDelJuego, lataDelJuego;
    private static RectTransform chisteLata;

    private static T Recurso<T>(string ruta) where T : Object
    {
        var r = AssetDatabase.LoadAssetAtPath<T>("Assets/Recursos/" + ruta);
        if (r == null) Debug.LogError("[Prueba3D] Falta " + ruta);
        return r;
    }

    private static void SacarAcertijo(Scene juego, Scene destino, GameObject interfaz)
    {
        var todo = juego.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
            .Concat(interfaz.GetComponentsInChildren<Transform>(true)).ToList();
        GameObject Buscar(string nombre) => todo.First(t => t != null && t.name == nombre).gameObject;

        // El candado del neceser: se abre como una tarjeta sobre la pantalla.
        var go = Buscar("Neceser");
        go.transform.SetParent(null, false);
        SceneManager.MoveGameObjectToScene(go, destino);
        Object.DestroyImmediate(go.GetComponent<ObjetoEnPrimerPlano>());
        Object.DestroyImmediate(go.GetComponent<EtiquetaObjeto>());
        neceser = go.GetComponent<CandadoNumerico>();

        cajonDelJuego = Buscar("Cajon").GetComponent<Cerradura>();

        // La lata y su chiste pasan a la interfaz, apagados hasta que se toque la de 3D.
        var lata = Buscar("LataGalletas");
        foreach (var tipo in new[] { typeof(ObjetoEnPrimerPlano), typeof(EtiquetaObjeto), typeof(SpriteIluminado) })
            foreach (var c in lata.GetComponents(tipo)) Object.DestroyImmediate(c);
        var rt = (RectTransform)lata.transform;
        rt.SetParent(interfaz.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -200f);
        rt.sizeDelta = new Vector2(220f, 220f);
        rt.SetAsLastSibling();
        lata.GetComponent<UnityEngine.UI.Image>().color = Color.white; // el tono era para el cuarto a oscuras
        lata.SetActive(false);
        lataDelJuego = lata.GetComponent<Cerradura>();

        var chiste = (RectTransform)Buscar("TextoChisteLata").transform;
        chiste.SetParent(interfaz.transform, false);
        chiste.anchorMin = chiste.anchorMax = new Vector2(0.5f, 0.5f);
        chiste.anchoredPosition = new Vector2(0f, -360f);
        chisteLata = chiste;
        var secuencia = lata.GetComponent<SecuenciaAperturaLata>();
        Poner(secuencia, "subirAlAbrir", 200f);
        Poner(secuencia, "esperaAntesDeGanar", 4f);
        Poner(secuencia, "ocultarAlGanar", true); // si no, los textos del final caen encima
    }

    // Un dibujo suelto (con transparencia) sobre cuatro puntos del mundo.
    private static GameObject Lamina(string nombre, Transform padre, Texture2D tex, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        string ruta = $"{Carpeta}/{nombre}.mat";
        var mat = MaterialSimple(nombre, tex, Color.white);
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", 0.5f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;

        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = (a + c) * 0.5f;
        Vector3 o = go.transform.position;
        var malla = new Mesh { name = nombre, vertices = new[] { a - o, b - o, c - o, d - o },
            uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        mallas.Add(malla);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        var col = go.AddComponent<BoxCollider>(); // algo más grande que el dibujo: cuesta menos apuntar
        col.center = malla.bounds.center;
        col.size = malla.bounds.size + Vector3.one * 0.04f;
        return go;
    }

    private static GameObject Parada(string nombre, Transform padre, Texture2D tex, Vector3 centro, float lado)
    {
        float m = lado * 0.5f;
        return Lamina(nombre, padre, tex, centro + new Vector3(-m, m, 0), centro + new Vector3(m, m, 0),
            centro + new Vector3(m, -m, 0), centro + new Vector3(-m, -m, 0));
    }

    private static void Acertijo(GameObject pared1, GameObject pared2, GameObject pared3, ArmarioPrueba3D armario)
    {
        VolverA(1);
        Velador(pared1.transform);

        // Foto del campo: en el piso, entre la silla y la tele.
        Vector3 Piso(float px, float py)
        {
            float z = C.AlturaOjo * C.Focal / (py - C.FugaY);
            return new Vector3((px - C.FugaX) * z / C.Focal, 0.006f, z);
        }
        var foto = Lamina("Foto_Campo", pared3.transform, Recurso<Texture2D>("Acertijos/Foto_Campo_Piso.png"),
            Piso(685, 467), Piso(753, 467), Piso(753, 495), Piso(685, 495));
        Guardable(foto, "Levantar la foto", new Vector2(0.55f, 4.75f), "foto_campo", "Una foto del campo. Tiene algo escrito atrás.");

        // Agenda: sobre la mesa de coser.
        var agenda = Parada("Agenda", pared3.transform, Recurso<Texture2D>("Acertijos/Agenda_Abuela.png"),
            C.Punto(245f, 236f, ZMesaCostura - 0.02f), 0.34f);
        Guardable(agenda, "Tomar la agenda", new Vector2(-1.25f, 5.15f), "agenda", "La agenda de la abuelita. La guardé en la bolsa.");

        // Neceser: el panel de cuadros del frente del tocador.
        VolverA(2);
        var cuadros = new GameObject("Neceser_Cuadros");
        cuadros.transform.SetParent(pared2.transform, false);
        Recorte("Neceser_Dibujo", cuadros.transform, M(836, 411, 924, 411, 924, 436, 836, 436), ZTocador - 0.01f);
        var candado = Revisable(cuadros, "Abrir el neceser", new Vector2(0.2f, 5.25f), null); // al lado: no tapa el neceser
        UnityEventTools.AddPersistentListener(EventoDe(candado), neceser.Mostrar);

        // Al acertar, la llave cae al piso y se recoge con un clic.
        var llave = LlaveEnElPiso(pared2.transform, new Vector3(0.5f, 0.008f, 5.2f), 0.34f, 62f);
        var cae = llave.AddComponent<LlaveQueCae>();
        Poner(cae, "salida", C.Punto(628f, 302f, ZTocador - 0.06f));
        Guardable(llave, "Recoger la llave", new Vector2(0.1f, 5f), "llave_armario", "La llave del armario. Abre el cajón de arriba.");
        llave.SetActive(false);
        Poner(neceser, "textoAcierto", "¡Clic! El neceser se abrió... Algo cayó al piso.");
        var alSoltar = (UnityEngine.Events.UnityEvent)typeof(CandadoNumerico)
            .GetField("alSoltarLlave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(neceser);
        UnityEventTools.AddPersistentListener(alSoltar, cae.Caer);

        // Cajón de arriba del armario, con llave, y la lata adentro.
        var pieza = armario.GetComponentsInChildren<PiezaQueAbre3D>(true).First(p => p.name == "Cajon_Arriba");
        var cerradura = pieza.gameObject.AddComponent<Cerradura>();
        EditorUtility.CopySerialized(cajonDelJuego, cerradura);
        Poner(cerradura, "vista", null);
        var so = new SerializedObject(cerradura);
        so.FindProperty("alAbrir.m_PersistentCalls.m_Calls").arraySize = 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        var alAbrir = (UnityEngine.Events.UnityEvent)typeof(Cerradura)
            .GetField("alAbrir", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(cerradura);
        UnityEventTools.AddPersistentListener(alAbrir, pieza.Abrir);

        var caja = Volumen(pieza.GetComponent<BoxCollider>());
        var lata = Parada("Lata", pieza.transform, Recurso<Texture2D>("Acertijos/Galletas_Cerradas_.png"),
            new Vector3(caja.center.x, caja.max.y + 0.03f, caja.min.z + 0.1f), 0.36f);
        var lata3D = lata.AddComponent<LataPrueba3D>();
        Poner(lata3D, "lataEnPantalla", lataDelJuego);
        Poner(lata3D, "chiste", chisteLata);
    }

    // Acostada en el piso, girada para que no quede derecha. Es fina: la zona del clic es más grande.
    private static GameObject LlaveEnElPiso(Transform padre, Vector3 centro, float lado, float giro)
    {
        Vector3 Esquina(float x, float z) => centro + Quaternion.Euler(0f, giro, 0f) * new Vector3(x, 0f, z) * (lado * 0.5f);
        var go = Lamina("Llave_Piso", padre, Recurso<Texture2D>("Acertijos/Llave.png"),
            Esquina(-1f, 1f), Esquina(1f, 1f), Esquina(1f, -1f), Esquina(-1f, -1f));
        var mat = go.GetComponent<MeshRenderer>().sharedMaterial;
        mat.SetColor("_BaseColor", new Color(1.15f, 0.8f, 0.5f)); // apenas dorada: gris se perdía en la madera
        EditorUtility.SetDirty(mat);
        var zona = go.GetComponent<BoxCollider>();
        zona.center = new Vector3(0f, 0.04f, 0f);
        zona.size = new Vector3(Mathf.Max(lado, 0.36f), 0.08f, Mathf.Max(lado * 0.7f, 0.26f));
        return go;
    }

    // collider.bounds todavía no está al día en un objeto recién armado.
    private static Bounds Volumen(BoxCollider c) => new Bounds(c.transform.position + c.center, c.size);

    private static void Guardable(GameObject go, string etiqueta, Vector2 llegada, string id, string alGuardar)
    {
        var tomar = go.AddComponent<TomarPrueba3D>();
        Poner(tomar, "idObjeto", id);
        Poner(tomar, "textoGuardado", alGuardar);
        Poner(tomar, "sonido", Recurso<AudioClip>("Audio/sfx_explorar_objeto.wav"));
        var it = Revisable(go, etiqueta, llegada, null);
        UnityEventTools.AddPersistentListener(EventoDe(it), tomar.Tomar);
    }

    private static void Velador(Transform pared)
    {
        var mueble = pared.GetComponentsInChildren<Interactuable3D>(true).First(i => i.name == "Velador_Izquierdo");
        const float z = ZVelador - 0.004f;
        const float x0 = 447.5f, x1 = 515f, y0 = 323f, y1 = 359.3f; // el cajón de arriba, en el dibujo
        // El hueco oscuro que queda al salir, y el cajón.
        Liso("Hueco_Cajon", pared, C.Punto(x0, y0, z), C.Punto(x1, y0, z), C.Punto(x1, y1, z), C.Punto(x0, y1, z));
        Caja("Cajon_Velador", pared, x0, y0, x1, y1, z - 0.004f, 0.3f, true, Vector3.zero, new Vector3(0f, 0f, -0.26f));
        var cajon = pared.Find("Cajon_Velador").GetComponent<PiezaQueAbre3D>();
        var bounds = Volumen(cajon.GetComponent<BoxCollider>());
        Object.DestroyImmediate(cajon.GetComponent<BoxCollider>()); // el clic es para el velador

        var caja = Parada("Caja_Fosforos", cajon.transform, Recurso<Texture2D>("Nueva_caja.png"),
            new Vector3(bounds.center.x - 0.05f, bounds.max.y + 0.03f, bounds.min.z + 0.08f), 0.22f);
        Object.DestroyImmediate(caja.GetComponent<BoxCollider>());

        var goLuz = new GameObject("LuzPuerta");
        goLuz.transform.SetParent(pared, false);
        goLuz.transform.position = new Vector3(-1.75f, 1.5f, 5.2f);
        var luz = goLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 4.5f;
        luz.intensity = 3.5f;
        luz.color = new Color(0.8f, 0.86f, 1f);

        var velador = mueble.gameObject.AddComponent<VeladorPrueba3D>();
        Poner(velador, "partida", partida);
        Poner(velador, "cajon", cajon);
        Poner(velador, "caja", caja);
        Poner(velador, "luzPuerta", luz);
        Poner(velador, "fuente", fuente);
        Poner(velador, "sonidoCajon", Recurso<AudioClip>("Audio/sfx_cajon_cerrar.wav"));
        Poner(velador, "sonidoFosforos", Recurso<AudioClip>("Audio/sfx_tomar_cerillos.wav"));
        Poner(velador, "sonidoPortazo", Recurso<AudioClip>("Audio/sfx_puerta_cerrar.wav"));
        UnityEventTools.AddPersistentListener(EventoDe(mueble), velador.Revisar);
    }
}
