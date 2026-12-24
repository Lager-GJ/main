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
}
