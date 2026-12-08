using System.Collections;
using TMPro;
using Terror; // GameStateManager y GameState
using Terror.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Terror.UI.UIRuntime;

/// <summary>
/// Pantalla de derrota («FREGASTE»). Al perder prende el panel del jumpscare y, después
/// de una pausa corta para que se vea y suene, agrega el botón de papel «Intentar de nuevo»
/// (Fase 3.1 de PLAN_CUARTO1_PULIDO.md, 2026-12-07): reinicia el cuarto sin pasar por la
/// intro ni repetir el tutorial (el jugador arranca con la caja de fósforos en la mano).
/// </summary>
public class PantallaDerrota : MonoBehaviour
{
    [Tooltip("Arrastra aquí el panel o imagen que contiene tu jumpscare")]
    public GameObject panelJumpscare;

    [Header("Intentar de nuevo")]
    [Tooltip("Segundos (tiempo real) entre el jumpscare y la aparición del botón.")]
    [SerializeField] private float esperaBoton = 1.5f;
    [SerializeField] private string textoReintentar = "Intentar de nuevo";
    [Tooltip("Posición del botón en el panel (centro = 0,0; 1920×1080).")]
    [SerializeField] private Vector2 posicionBoton = new Vector2(0f, -360f);
    [Tooltip("Si se deja vacío, usa la fuente por defecto de TextMeshPro.")]
    [SerializeField] private TMP_FontAsset fuente;

    private bool reintentando;

    private void Start()
    {
        // Aseguramos que el panel inicie apagado
        if (panelJumpscare != null)
            panelJumpscare.SetActive(false);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStateChanged += ManejarCambioEstado;
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStateChanged -= ManejarCambioEstado;
    }

    private void ManejarCambioEstado(GameState estado)
    {
        if (estado != GameState.Derrota || panelJumpscare == null) return;
        panelJumpscare.SetActive(true);
        StartCoroutine(MostrarBoton());
    }

    private IEnumerator MostrarBoton()
    {
        if (esperaBoton > 0f) yield return new WaitForSecondsRealtime(esperaBoton);

        var marco = NuevaImagen("BotonReintentar", panelJumpscare.transform, posicionBoton, new Vector2(440f, 180f), null);
        ArteUI.PonerPapel(marco); // botón de papel: hover y presionado vienen del arte
        BotonPlano(marco.gameObject, Reintentar);
        var t = NuevoTexto("Texto", marco.transform, Vector2.zero, new Vector2(380f, 120f), 44f, FontStyles.Normal, fuente);
        t.text = textoReintentar;
        t.color = ArteUI.Tinta;

        var grupo = marco.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        yield return Animar(0.5f, p => grupo.alpha = p);
    }

    /// <summary>Reinicia el cuarto 1 sin intro ni tutorial. También se puede conectar a un Button.</summary>
    public void Reintentar()
    {
        if (reintentando) return;
        reintentando = true;

        // La bandera vale para una sola carga: InicioCuarto la apaga al leerla.
        InicioCuarto.OmitirTutorial = true;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.Reiniciar(); // también deja timeScale en 1
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
