using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Terror
{
    /// <summary>Lo que cambia en el cuarto y se queda así.</summary>
    public enum CambioCuco { ArmarioAbierto, TeleEncendida, FotoVolteada, MensajeEspejo }

    /// <summary>Lo que pasa una sola vez, con Luis mirando esa pared.</summary>
    public enum AparicionCuco { SombraCuernos, SustoTele }

    /// <summary>Cómo se dibuja el Cuco. Hoy VistaCuco2D; en 3D se cambia solo esto.</summary>
    public interface IVistaCuco
    {
        /// <summary>La pared que se está viendo (0 a 3).</summary>
        int ParedActual { get; }
        /// <summary>Dónde sale la sombra de los cuernos; TodasLasParedes = en la que se esté viendo.</summary>
        int ParedDeLaSombra { get; }
        /// <summary>A mitad de un cambio de pared o con la cámara acercada: no mostrar nada.</summary>
        bool Ocupada { get; }
        void Ojos(int pared);
        void Cambiar(CambioCuco cambio);
        void Aparecer(AparicionCuco aparicion);
        /// <summary>Un sonido desde el lado donde está lo que espera (-1 izquierda, 1 derecha).</summary>
        void Llamar(int lado);
        void Completo();
    }

    /// <summary>
    /// Cuándo pasa cada cosa (plan de la fase 4, 2026-12-22). El Cuco toma forma con cada
    /// fósforo apagado y solo asusta: nada de esto cambia las reglas del juego.
    ///
    /// Los cambios que se quedan pasan "a tus espaldas": si Luis está en esa pared, esperan
    /// a que se vaya. Las apariciones esperan a que entre, y mientras tanto lo llaman con un
    /// sonido. Paredes: 0 = pared 1.
    /// </summary>
    public class AparicionesCuco : MonoBehaviour
    {
        private const float EsperaAntesDeMostrar = 0.9f;
        private const float CadaCuantoLlama = 7f;
        public const int TodasLasParedes = -1; // todas menos la 1, que es demasiado oscura

        private IVistaCuco vista;
        private readonly List<(CambioCuco cambio, int pared)> cambios = new List<(CambioCuco, int)>();
        private readonly List<(AparicionCuco aparicion, int pared)> apariciones = new List<(AparicionCuco, int)>();

        private int paredVista = -1;
        private int ParedActual => vista.ParedActual;

        private void Awake() => vista = GetComponent<IVistaCuco>();

        private void OnEnable()
        {
            GameEvents.OnNivelPresenciaCambiado += AlSubirNivel;
            PresenciaManager.OnDerrotaInminente += AlPerder;
        }

        private void OnDisable()
        {
            GameEvents.OnNivelPresenciaCambiado -= AlSubirNivel;
            PresenciaManager.OnDerrotaInminente -= AlPerder;
        }

        private void Update()
        {
            if (cambios.Count == 0 || ParedActual == paredVista) return;
            paredVista = ParedActual;
            AlCambiarPared(paredVista);
        }

        private void Start()
        {
            StartCoroutine(AtenderApariciones());
        }

        private void AlSubirNivel(int nivel)
        {
            switch (nivel)
            {
                case 1:
                    StartCoroutine(MostrarOjos());
                    Pedir(CambioCuco.ArmarioAbierto, 3);
                    break;
                case 2:
                    Pedir(CambioCuco.TeleEncendida, 2);
                    Pedir(CambioCuco.FotoVolteada, 0);
                    apariciones.Add((AparicionCuco.SombraCuernos, vista.ParedDeLaSombra));
                    break;
                case 3:
                    Pedir(CambioCuco.MensajeEspejo, 3);
                    apariciones.Add((AparicionCuco.SustoTele, 2));
                    break;
            }
        }

        private void Pedir(CambioCuco cambio, int pared)
        {
            cambios.Add((cambio, pared));
            AlCambiarPared(ParedActual);
        }

        private void AlCambiarPared(int actual)
        {
            for (int i = cambios.Count - 1; i >= 0; i--)
            {
                if (cambios[i].pared == actual) continue;
                vista.Cambiar(cambios[i].cambio);
                cambios.RemoveAt(i);
            }
        }

        private void AlPerder()
        {
            StopAllCoroutines();
            apariciones.Clear();
            vista.Completo();
        }

        // Con el juego en pausa, otra cosa en primer plano o a mitad de un fundido no se muestra nada.
        private bool SePuedeMostrar()
        {
            if (Time.timeScale == 0f) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Juego) return false;
            if (vista.Ocupada) return false;
            var panel = PanelInspeccion.Instance;
            return panel == null || (!panel.EstaAbierto && !panel.HayCapaAbierta);
        }

        private IEnumerator MostrarOjos()
        {
            AudioManager.Callar(EsperaAntesDeMostrar + 0.6f);
            yield return new WaitForSeconds(EsperaAntesDeMostrar);
            while (!SePuedeMostrar()) yield return null;
            vista.Ojos(ParedActual);
        }

        private IEnumerator AtenderApariciones()
        {
            float paraLlamar = 2f;
            while (true)
            {
                yield return null;
                if (apariciones.Count == 0 || !SePuedeMostrar()) continue;

                int i = apariciones.FindIndex(a => a.pared == ParedActual || (a.pared == TodasLasParedes && ParedActual != 0));
                if (i >= 0)
                {
                    var (aparicion, pared) = apariciones[i];
                    AudioManager.Callar(EsperaAntesDeMostrar + 0.3f);
                    yield return new WaitForSeconds(EsperaAntesDeMostrar);
                    // Se pudo ir de la pared mientras tanto: se queda esperando.
                    if ((pared == TodasLasParedes ? ParedActual == 0 : ParedActual != pared) || !SePuedeMostrar() || !apariciones.Remove((aparicion, pared))) continue;
                    vista.Aparecer(aparicion);
                    paraLlamar = CadaCuantoLlama;
                    continue;
                }

                paraLlamar -= Time.deltaTime;
                if (paraLlamar > 0f) continue;
                paraLlamar = CadaCuantoLlama;
                // El camino es circular: hasta 2 pasos a la derecha suena a la derecha.
                int pasos = (apariciones[apariciones.Count - 1].pared - ParedActual + 4) % 4;
                vista.Llamar(pasos <= 2 ? 1 : -1);
            }
        }
    }
}
