using System.Linq;
using Terror;
using Terror.Prueba3D;
using Terror.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>El collar de cuarzo y las apariciones del Cuco en el cuarto 3D.</summary>
public static partial class ConstruirPrueba3D
{
    private static void Cuco(Scene juego, GameObject pared1, GameObject pared3, GameObject pared4, ArmarioPrueba3D armario)
    {
        T DelJuegoUno<T>() where T : Component =>
            juego.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).First();

        string ruta = $"{Carpeta}/Sprites_SinLuz.mat";
        var sinLuz = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (sinLuz == null)
        {
            sinLuz = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(sinLuz, ruta);
        }

        var luis = Object.FindFirstObjectByType<MovimientoLuis3D>(FindObjectsInactive.Include);
        var camara = Object.FindFirstObjectByType<C>(FindObjectsInactive.Include);
        var cambio = Object.FindFirstObjectByType<CambioPared3D>(FindObjectsInactive.Include);

        var collar = luis.gameObject.AddComponent<CollarCuarzo>();
        EditorUtility.CopySerialized(DelJuegoUno<CollarCuarzo>(), collar);
        Poner(collar, "material", sinLuz);
        CollarEnElCajon(pared1, collar);

        var raiz = new GameObject("Cuco");
        var vista = raiz.AddComponent<VistaCuco3D>();
        raiz.AddComponent<AparicionesCuco>();
        Poner(vista, "cambio", cambio);
        Poner(vista, "camara", camara);
        Poner(vista, "luis", luis.transform);
        Poner(vista, "material", sinLuz);
        Poner(vista, "puertaArmario",
            armario.GetComponentsInChildren<PiezaQueAbre3D>(true).First(p => p.name == "Puerta_Derecha"));

        // Desde el segundo fósforo Luis ya no comenta lo que pasa: se ve y se oye (30/12).
        var presencia = new SerializedObject(Object.FindFirstObjectByType<EfectosPresencia>(FindObjectsInactive.Include));
        var niveles = presencia.FindProperty("niveles");
        for (int i = 1; i < niveles.arraySize; i++)
            niveles.GetArrayElementAtIndex(i).FindPropertyRelative("pensamiento").stringValue = "";
        presencia.ApplyModifiedPropertiesWithoutUndo();

        // La foto familiar, dada vuelta (pared 1).
        const float zf = 5.985f;
        var foto = Lamina("Foto_Volteada", pared1.transform, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Cuco/foto_volteada.png"),
            C.Punto(505f, 146f, zf), C.Punto(592f, 146f, zf), C.Punto(592f, 214f, zf), C.Punto(505f, 214f, zf));
        Object.DestroyImmediate(foto.GetComponent<Collider>());
        foto.SetActive(false);
        Poner(vista, "fotoVolteada", foto);

        // TE VEO, en el espejo (pared 4).
        var texto = new GameObject("Cuco_MensajeEspejo").AddComponent<TextMeshPro>();
        texto.transform.SetParent(pared4.transform, false);
        const float ze = 5.9f;
        texto.transform.position = C.Punto(472f, 187f, ze);
        texto.transform.rotation = Quaternion.Euler(0f, 0f, 6f);
        texto.rectTransform.sizeDelta = new Vector2(69f, 79f) * (ze / C.Focal);
        texto.font = fuente;
        texto.text = "TE\nVEO";
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontStyle = FontStyles.Bold;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 0.1f;
        texto.fontSizeMax = 20f;
        texto.color = new Color(0.85f, 0.1f, 0.08f, 1f);
        texto.gameObject.SetActive(false);
        Poner(vista, "mensajeEspejo", texto);
        Poner(vista, "revisarEspejo", pared4.GetComponentsInChildren<Interactuable3D>(true).First(i => i.Etiqueta == "Mirar el espejo"));

        // La tele (pared 3): la estática y el reflejo del juego 2D.
        var tele = DelJuegoUno<TeleEmbrujada>();
        var datos = new SerializedObject(tele);
        var cuadros = datos.FindProperty("estatica");
        Poner(vista, "estatica", Enumerable.Range(0, cuadros.arraySize)
            .Select(i => (Sprite)cuadros.GetArrayElementAtIndex(i).objectReferenceValue).ToArray());
        foreach (var campo in new[] { "reflejo", "sonidoEstatica", "sonidoGolpe" })
            Poner(vista, campo, datos.FindProperty(campo).objectReferenceValue);

        var zona = new Rect(704f, 198f, 92f, 93f);
        float zt = ZTele - 0.01f;
        var pantalla = new GameObject("Cuco_Tele").AddComponent<SpriteRenderer>();
        pantalla.transform.SetParent(pared3.transform, false);
        pantalla.transform.position = C.Punto(zona.center.x, zona.center.y, zt);
        pantalla.sharedMaterial = sinLuz;
        var goLuz = new GameObject("LuzTele");
        goLuz.transform.SetParent(pared3.transform, false);
        goLuz.transform.position = C.Punto(zona.center.x, zona.center.y, zt - 0.35f);
        var luz = goLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 2.5f;
        luz.intensity = 1.6f;
        luz.color = new Color(0.6f, 0.72f, 1f);
        luz.enabled = false;
        pantalla.gameObject.SetActive(false);
        Poner(vista, "pantallaTele", pantalla);
        Poner(vista, "luzTele", luz);
        Poner(vista, "revisarTele", pared3.GetComponentsInChildren<Interactuable3D>(true).First(i => i.Etiqueta == "Mirar la tele"));
        Poner(vista, "pixelTele", zona.center);
        Poner(vista, "tamanoTele", zona.size);
    }

    private static void CollarEnElCajon(GameObject pared1, CollarCuarzo collar)
    {
        var velador = pared1.GetComponentInChildren<VeladorPrueba3D>(true);
        var cajon = pared1.GetComponentsInChildren<PiezaQueAbre3D>(true).First(p => p.name == "Cajon_Velador");
        var caja = cajon.transform.Find("Caja_Fosforos");
        var go = Parada("Collar_Cajon", cajon.transform, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Cuco/collar.png"),
            caja.position + new Vector3(0.15f, -0.015f, -0.01f), 0.15f);
        var it = Revisable(go, "Tomar el collar", LadoDelVelador, null);
        Poner(it, "sinLuz", true);
        UnityEventTools.AddPersistentListener(EventoDe(it), velador.TomarCollar);
        Poner(velador, "collar", collar);
        Poner(velador, "collarEnCajon", go);
    }
}
