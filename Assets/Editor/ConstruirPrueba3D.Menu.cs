using System.Linq;
using Terror;
using Terror.Prueba3D;
using Terror.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// El fondo del menú de inicio (Intro.unity): una copia de la pared 1, Luis, la luz y la cámara
/// del cuarto, sin nada del juego. Se rehace junto con el cuarto porque comparte sus mallas.
/// </summary>
public static partial class ConstruirPrueba3D
{
    private const string EscenaMenu = "Assets/Scenes/Intro.unity";

    private static void Menu(GameObject pared1, Transform luisDelJuego, LuzFosforo3D luzDelJuego, C camaraDelJuego)
    {
        var volver = SceneManager.GetActiveScene();
        var menu = EditorSceneManager.OpenScene(EscenaMenu, OpenSceneMode.Additive);
        EditorSceneManager.SetActiveScene(menu);
        AmbienteDelCuarto();

        // Queda la música y lo de los clics; el resto se arma de nuevo.
        foreach (var raiz in menu.GetRootGameObjects().Where(g => g.name != "Audio" && g.name != "EventSystem"))
            Object.DestroyImmediate(raiz);

        var fondo = new GameObject("Fondo3D").transform;
        T Copia<T>(T original) where T : Component
        {
            var copia = Object.Instantiate(original, fondo);
            copia.name = original.name;
            return copia;
        }

        var pared = Copia(pared1.transform).gameObject;
        foreach (var s in pared.GetComponentsInChildren<SombraConCara3D>(true)) Object.DestroyImmediate(s.gameObject);
        SoloLoQueSeVe(pared);

        // Luis a la derecha, mirando hacia los botones con el fósforo encendido.
        var luis = Copia(luisDelJuego);
        var aspecto = new SerializedObject(luis.GetComponent<AspectoLuis>());
        var dibujo = (Sprite)aspecto.FindProperty("conFosforo.reposoIzquierda").objectReferenceValue;
        Vector2 llama = aspecto.FindProperty("puntaIzquierda").GetArrayElementAtIndex(4).vector2Value;
        SoloLoQueSeVe(luis.gameObject, typeof(LuisEnPlano3D));
        luis.GetComponent<SpriteRenderer>().sprite = dibujo;
        luis.position = new Vector3(1.25f, luis.position.y, luis.position.z);
        var punta = luis.Find("Punta");
        punta.localPosition = llama;

        var vaiven = new GameObject("Vaiven").transform;
        vaiven.SetParent(fondo, false);
        var camara = Copia(camaraDelJuego);
        Object.DestroyImmediate(camara.GetComponent<RatonPrueba3D>());
        Poner(camara, "luis", vaiven);
        var luisEnPlano = luis.GetComponent<LuisEnPlano3D>();
        Poner(luisEnPlano, "camara", camara);
        var luz = Copia(luzDelJuego);
        Poner(luz, "punta", punta);

        const float zOjos = 4.2f;
        var ojos = new GameObject("Ojos").AddComponent<SpriteRenderer>();
        ojos.transform.SetParent(fondo, false);
        ojos.sprite = Resources.Load<Sprite>("Cuco/ojos");
        ojos.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Carpeta}/Sprites_SinLuz.mat");
        ojos.transform.position = C.Punto(505f, 190f, zOjos);
        ojos.transform.localScale = Vector3.one * (70f * zOjos / C.Focal / ojos.sprite.bounds.size.x);

        var lienzo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        lienzo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = lienzo.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;
        var inicio = lienzo.AddComponent<MenuInicio>();
        Poner(inicio, "fuente", fuente);
        Poner(inicio, "logo", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Recursos/Game_logo.png"));
        Poner(inicio, "candado", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Recursos/Niveles/Candado.png"));
        Poner(inicio, "catalogo", AssetDatabase.LoadAssetAtPath<CatalogoLeyendas>("Assets/Datos/CatalogoLeyendas.asset"));
        Poner(inicio, "luz", luz);
        Poner(inicio, "luis", luisEnPlano);
        Poner(inicio, "vaiven", vaiven);
        Poner(inicio, "ojos", ojos);

        EditorSceneManager.SaveScene(menu);
        EditorSceneManager.SetActiveScene(volver);
        EditorSceneManager.CloseScene(menu, true);
    }

    // Quita clics, choques y scripts del juego. En varias vueltas: unos exigen a otros.
    private static void SoloLoQueSeVe(GameObject copia, params System.Type[] quedan)
    {
        for (int vuelta = 0; vuelta < 5; vuelta++)
            foreach (var s in copia.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
                if (!quedan.Contains(s.GetType()) && !AlgunoLoExige(s)) Object.DestroyImmediate(s);
        foreach (var c in copia.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
    }

    private static bool AlgunoLoExige(MonoBehaviour s) => s.GetComponents<MonoBehaviour>().Any(otro => otro != s &&
        otro.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>()
            .Any(r => new[] { r.m_Type0, r.m_Type1, r.m_Type2 }.Any(t => t != null && t.IsInstanceOfType(s))));
}
