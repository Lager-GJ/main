using System.Linq;
using Terror;
using Terror.Prueba3D;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// La partida: se traen de JUEGO.unity, tal como están configurados, los fósforos, la
/// Presencia, el inventario, la pausa, el tutorial, el sonido y las pantallas. Se mueven
/// juntos para que sigan enlazados entre sí; lo que era del cuarto 2D se descarta.
/// </summary>
public static partial class ConstruirPrueba3D
{
    private static readonly string[] DelJuego =
    {
        "GameGanarPerderManager", "FosforoManager", "GestorDeAudio", "ControladorGeneral", "EventSystem",
        "Inventario", "PauseManager", "ManagerDerrota", "ManagerDeVictoria", "GameManager", "Mesita",
        "Object", // tiene el Scriptcambio al que apunta el botón "Volver" de la derrota
    };

    // Cosas del cuarto 2D que viven dentro de la interfaz.
    private static readonly string[] SoloDel2D = { "OSCURO", "PanelArmarioPrimerPlano", "PanelNarrativa", "PanelVictoria" };

    private static void TraerPartida(Scene juego, Scene destino)
    {
        var raices = juego.GetRootGameObjects().Where(g => DelJuego.Contains(g.name)).ToList();
        foreach (var falta in DelJuego.Where(n => raices.All(g => g.name != n)))
            Debug.LogError("[Prueba3D] No está en JUEGO: " + falta);
        foreach (var g in raices) SceneManager.MoveGameObjectToScene(g, destino);
        GameObject Raiz(string nombre) => raices.First(g => g.name == nombre);

        var interfaz = Raiz("ControladorGeneral");
        SacarAcertijo(juego, destino, interfaz); // antes de descartar lo del 2D
        foreach (Transform hijo in interfaz.transform.Cast<Transform>().ToList())
            if (SoloDel2D.Contains(hijo.name)) Object.DestroyImmediate(hijo.gameObject);
        interfaz.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; // su cámara era la del 2D

        Object.DestroyImmediate(Raiz("Inventario").GetComponent<Terror.UI.ResaltadorInteractuables>());
        Poner(Raiz("FosforoManager").GetComponent<FosforoManager>(), "luzFosforo", null);

        // La mesita solo sirve para entregar la caja de fósforos: sin dibujo ni clic.
        var mesita = Raiz("Mesita");
        // En este orden: el parpadeo y el clic exigen el dibujo y el collider.
        foreach (var tipo in new[] { typeof(Terror.UI.ResaltadoParpadeo), typeof(ClicEnObjeto), typeof(SpriteRenderer), typeof(Collider2D) })
            foreach (var c in mesita.GetComponents(tipo)) Object.DestroyImmediate(c);

        TextosDelCuarto(Raiz("Inventario").GetComponent<Inventario>());
        AvisoDeMovimiento(interfaz.transform);

        var derrota = Raiz("ManagerDerrota").GetComponentInChildren<PantallaDerrota>(true);
        Poner(derrota, "fuente", fuente);
        Poner(derrota, "posicionBoton", new Vector2(-470f, -440f)); // a los lados: en el centro tapaba los colmillos
        Poner(derrota, "botonVolver", derrota.panelJumpscare.transform.Find("Volver").GetComponent<UnityEngine.UI.Button>());

        partida = new GameObject("Partida").AddComponent<PartidaPrueba3D>();
        Poner(partida, "fosforos", mesita.GetComponent<ObjetoRecogible>());

        // "Intentar de nuevo" recarga la escena por su número: tiene que estar en la lista.
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.All(s => s.path != Escena))
        {
            escenas.Add(new EditorBuildSettingsScene(Escena, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }
    }

    // Lo que no se entendió en la primera prueba con alguien nuevo (24/12).
    private static void TextosDelCuarto(Inventario inventario)
    {
        var so = new SerializedObject(inventario);
        var catalogo = so.FindProperty("catalogo");
        for (int i = 0; i < catalogo.arraySize; i++)
        {
            var objeto = catalogo.GetArrayElementAtIndex(i);
            var textos = objeto.FindPropertyRelative("textos");
            switch (objeto.FindPropertyRelative("id").stringValue)
            {
                case "foto_campo":
                    textos.GetArrayElementAtIndex(0).stringValue = "Una foto vieja de una casa en el campo. Tiene algo escrito atrás.";
                    break;
                case "agenda":
                    objeto.FindPropertyRelative("textosLibro").GetArrayElementAtIndex(1).stringValue =
                        "«Neceser: el mejor viaje de mi vida». Arrancaron el año... ¿Cuándo fue ese viaje?";
                    break;
                case "llave_armario":
                    textos.arraySize = 1;
                    textos.GetArrayElementAtIndex(0).stringValue = "La llave del armario. Abre el cajón de arriba: se usa sola al tocarlo.";
                    break;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Una línea abajo, en vez del cartel grande sobre Luis.
    private static void AvisoDeMovimiento(Transform interfaz)
    {
        var panel = interfaz.GetComponentsInChildren<Transform>(true).First(t => t.name == "PanelAD");
        foreach (var tecla in new[] { "ImageA", "ImageD" }) Object.DestroyImmediate(panel.Find(tecla).gameObject);
        var texto = panel.Find("TextoMovimiento").GetComponent<TMPro.TMP_Text>();
        texto.text = "Camina con<space=30><link=tecla>A</link><space=30>y<space=30><link=tecla>D</link><space=30>o haz clic en el piso";
        texto.enableAutoSizing = false;
        texto.fontSize = 42f;
        texto.margin = Vector4.zero;
        texto.alignment = TMPro.TextAlignmentOptions.Center;
        texto.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        var rt = texto.rectTransform;
        rt.localScale = Vector3.one;
        rt.sizeDelta = new Vector2(1200f, 70f);
        rt.anchoredPosition = new Vector2(0f, -455f);
        if (texto.GetComponent<Terror.UI.MarcoTeclas>() == null) texto.gameObject.AddComponent<Terror.UI.MarcoTeclas>();
    }
}
