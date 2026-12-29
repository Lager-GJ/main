using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Terror.Prueba3D
{
    /// <summary>
    /// PRUEBA 3D (2026-12-21, pedido de David). Luis camina por el piso en las dos direcciones:
    /// A/D (o las flechas) de lado y W/S (o arriba/abajo) hacia el fondo o hacia la cámara.
    /// También camina solo hasta donde se hizo clic (IrA). Los muebles le cierran el paso: no
    /// atraviesa ningún collider (los del armario y los invisibles debajo de las repisas).
    /// El dibujo sigue siendo de costado: NinoController queda en "control externo" y este
    /// script le avisa si camina y hacia dónde mira, así AspectoLuis elige el cuadro como siempre.
    /// </summary>
    public class MovimientoLuis3D : MonoBehaviour
    {
        [SerializeField] private NinoController nino;
        [SerializeField] private CamaraPared3D camara;
        [Tooltip("Metros por segundo de lado (en JUEGO: 1000 unidades por segundo).")]
        [SerializeField] private float velocidad = 1.42f;
        [Tooltip("Hacia el fondo se camina un poco más lento: en pantalla el piso se ve corto.")]
        [SerializeField] private float factorProfundidad = 0.8f;
        [SerializeField] private Vector2 limitesX = new Vector2(-1.95f, 1.95f);
        [Tooltip("Distancia a la cámara: de lo más cerca (los pies todavía a la vista) a lo más al fondo.")]
        [SerializeField] private Vector2 limitesZ = new Vector2(4.35f, 5.8f);
        [Tooltip("Lo que ocupan los pies de Luis para chocar con los muebles.")]
        [SerializeField] private float radioPies = 0.15f;
        [Tooltip("Medio ancho del dibujo de Luis, en metros.")]
        [SerializeField] private float medioLuis = 0.32f;

        [Tooltip("Distancia a la cámara del paso libre delante de los muebles, para rodearlos.")]
        [SerializeField] private float pasillo = 4.5f;

        private Vector2? destino;
        private readonly Queue<Vector2> despues = new Queue<Vector2>(); // lo que falta del rodeo
        private Action alLlegar;
        private float sinAvanzar;

        /// <summary>Dónde está Luis en el piso: x de lado, y = distancia a la cámara.</summary>
        public Vector2 Posicion => new Vector2(transform.position.x, transform.position.z);

        public Vector2 LimitesX => Lados(Posicion.y);

        /// <summary>Las teclas apretadas si algo no lo deja avanzar en este cuadro; si no, cero.</summary>
        public Vector2 TeclasTrabadas { get; private set; }

        /// <summary>Se está caminando (o intentando) con las teclas.</summary>
        public bool ConTeclas { get; private set; }

        /// <summary>No atiende: pausa, tarjeta, primer plano...</summary>
        public bool Quieto { get; private set; }

        // De cerca se ve menos cuarto a los lados: el límite depende de la distancia, para que
        // Luis no salga cortado (medio ancho visible del dibujo menos medio Luis).
        private Vector2 Lados(float z)
        {
            float visible = 0.47f * CamaraPared3D.Ancho * z / CamaraPared3D.Focal - medioLuis;
            return new Vector2(Mathf.Max(limitesX.x, -visible), Mathf.Min(limitesX.y, visible));
        }

        /// <summary>Pone a Luis en otro x (al entrar a otra pared), delante de lo que haya ahí.</summary>
        public void Teletransportar(float x)
        {
            Detener();
            Physics.SyncTransforms(); // los muebles de la pared recién activada
            Vector2 p = LugarLibre(Limitar(new Vector2(x, Posicion.y)));
            transform.position = new Vector3(p.x, transform.position.y, p.y);
        }

        private void Awake()
        {
            if (nino == null) nino = GetComponent<NinoController>();
            nino.ControlExterno = true;
            if (camara != null) gameObject.AddComponent<FlechaDeSalida3D>().Configurar(this, camara);
        }

        /// <summary>Camina solo hasta ese punto del piso y al llegar llama a alLlegar.</summary>
        public void IrA(Vector2 punto, Action llegar = null)
        {
            // Si el punto cae dentro de un mueble (clic detrás del armario), va al lugar libre
            // más cercano hacia la cámara: frente al mueble.
            Vector2 fin = LugarLibre(Limitar(punto));
            despues.Clear();
            if (Tapado(Posicion, fin))
            {
                // Sale al pasillo, camina hasta quedar de frente y recién entonces entra.
                destino = new Vector2(Posicion.x, pasillo);
                despues.Enqueue(new Vector2(fin.x, pasillo));
                despues.Enqueue(fin);
            }
            else destino = fin;
            alLlegar = llegar;
            sinAvanzar = 0f;
        }

        public void Detener()
        {
            destino = null;
            despues.Clear();
            alLlegar = null;
        }

        public void MirarHacia(float x)
        {
            if (Mathf.Abs(x - transform.position.x) > 0.02f)
                nino.IndicarMovimiento(false, x > transform.position.x ? 1 : -1);
        }

        private void Update()
        {
            var fm = FosforoManager.Instance;
            bool quieto = (PartidaPrueba3D.Ocupado && (camara == null || !camara.Enfocada)) || (fm != null && fm.PausadoPorInspeccion) || (camara != null && camara.Enfocada);
            Quieto = quieto;
            TeclasTrabadas = Vector2.zero;
            ConTeclas = false;
            if (quieto)
            {
                Detener();
                nino.IndicarMovimiento(false, 0);
                return;
            }

            Vector2 teclas = LeerTeclas();
            if (teclas != Vector2.zero)
            {
                Detener(); // las teclas mandan sobre el clic
                ConTeclas = true;
                Vector2 andado = Mover(teclas.normalized * (velocidad * Time.deltaTime), teclas.x);
                if (andado.sqrMagnitude < 1e-8f) TeclasTrabadas = teclas;
                return;
            }

            if (destino == null)
            {
                nino.IndicarMovimiento(false, 0);
                return;
            }

            Vector2 falta = destino.Value - Posicion;
            float distancia = falta.magnitude;
            if (distancia < 0.03f) { Llegar(); return; }

            float paso = Mathf.Min(distancia, velocidad * Time.deltaTime);
            Vector2 hecho = Mover(falta / distancia * paso, falta.x);

            // Algo le cierra el paso: si ya está cerca, cuenta como que llegó; si no, se queda.
            if (hecho.sqrMagnitude < 1e-8f)
            {
                sinAvanzar += Time.deltaTime;
                if (sinAvanzar > 0.2f)
                {
                    if (distancia < 0.8f) Llegar();
                    else Detener();
                }
            }
            else sinAvanzar = 0f;
        }

        private void Llegar()
        {
            if (despues.Count > 0)
            {
                destino = despues.Dequeue();
                sinAvanzar = 0f;
                return;
            }

            var accion = alLlegar;
            Detener();
            nino.IndicarMovimiento(false, 0);
            accion?.Invoke();
        }

        private static Vector2 LeerTeclas()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = 0f, z = 0f;
            if (Controles.Mantenida(Accion.Izquierda)) x -= 1f;
            if (Controles.Mantenida(Accion.Derecha)) x += 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) z += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) z -= 1f;
            return new Vector2(x, z);
        }

        // Mueve con choque: si el paso entero choca, prueba solo de lado y solo de fondo (así se
        // desliza a lo largo del mueble en lugar de frenar en seco), y al final en diagonal: el
        // costado de la cama se abre hacia la cámara y a su derecha quedaba encerrado (29/12).
        private Vector2 Mover(Vector2 delta, float haciaX)
        {
            delta.y *= factorProfundidad;
            Vector2 antes = Posicion;
            Vector2[] intentos = { antes + delta, new Vector2(antes.x + delta.x, antes.y), new Vector2(antes.x, antes.y + delta.y),
                antes + new Vector2(delta.x - delta.y, delta.y + delta.x) * 0.5f, antes + new Vector2(delta.x + delta.y, delta.y - delta.x) * 0.5f };
            for (int i = 0; i < intentos.Length; i++)
            {
                Vector2 q = Limitar(intentos[i]);
                if (i > 2 && q != intentos[i]) continue; // contra el borde del cuarto no se desliza
                if ((q - antes).sqrMagnitude < 1e-10f || !Libre(q)) continue;
                transform.position = new Vector3(q.x, transform.position.y, q.y);
                break;
            }

            Vector2 hecho = Posicion - antes;
            int mirando = Mathf.Abs(haciaX) > 0.001f ? (haciaX > 0f ? 1 : -1) : 0;
            nino.IndicarMovimiento(hecho.sqrMagnitude > 1e-8f, mirando);
            return hecho;
        }

        // ¿Hay un mueble en la línea recta entre los dos puntos?
        private bool Tapado(Vector2 desde, Vector2 hasta)
        {
            int pasos = Mathf.CeilToInt(Vector2.Distance(desde, hasta) / 0.05f);
            for (int i = 1; i <= pasos; i++)
                if (!Libre(Vector2.Lerp(desde, hasta, i / (float)pasos))) return true;
            return false;
        }

        /// <summary>
        /// Un mueble le cierra el paso hacia 'quiere' (una sola dirección): ¿hacia qué costado hay
        /// que caminar para rodearlo? False si el paso está libre, si es el borde del cuarto o si
        /// no hay salida cerca.
        /// </summary>
        public bool BuscarSalida(Vector2 quiere, out Vector2 salida)
        {
            const float paso = 0.05f, hastaDonde = 1.6f;
            salida = Vector2.zero;
            Vector2 p = Posicion;
            if (EnElBorde(p, quiere) || PasoLibre(p, quiere, 0.1f)) return false;

            float mejor = float.MaxValue;
            Vector2 costado = quiere.x != 0f ? Vector2.down : Vector2.right; // al empatar, hacia la cámara
            foreach (Vector2 lado in new[] { costado, -costado })
            {
                Vector2 q = p;
                for (float d = paso; d <= hastaDonde && d < mejor; d += paso)
                {
                    if (EnElBorde(q, lado)) break;
                    // Por un costado inclinado se desliza, igual que Mover.
                    if (Libre(Limitar(q + lado * paso))) q += lado * paso;
                    else if (Libre(Limitar(q + (lado - quiere) * (paso * 0.5f)))) q += (lado - quiere) * (paso * 0.5f);
                    else break;
                    if (EnElBorde(q, quiere) || !PasoLibre(q, quiere, 0.3f)) continue;
                    mejor = d;
                    salida = lado;
                }
            }
            return salida != Vector2.zero;
        }

        private bool EnElBorde(Vector2 p, Vector2 hacia) => Vector2.Dot(Limitar(p + hacia * 0.05f) - p, hacia) < 0.01f;

        private bool PasoLibre(Vector2 desde, Vector2 hacia, float largo)
        {
            for (float s = 0.05f; s <= largo + 0.001f; s += 0.05f)
                if (!Libre(Limitar(desde + hacia * s))) return false;
            return true;
        }

        private Vector2 LugarLibre(Vector2 p)
        {
            for (float z = p.y; z >= limitesZ.x; z -= 0.05f)
            {
                var q = new Vector2(p.x, z);
                if (Libre(q)) return q;
            }
            return p;
        }

        private Vector2 Limitar(Vector2 p)
        {
            float z = Mathf.Clamp(p.y, limitesZ.x, limitesZ.y);
            Vector2 lados = Lados(z);
            return new Vector2(Mathf.Clamp(p.x, lados.x, lados.y), z);
        }

        private bool Libre(Vector2 p) =>
            !Physics.CheckSphere(new Vector3(p.x, radioPies + 0.05f, p.y), radioPies, Physics.AllLayers, QueryTriggerInteraction.Ignore);
    }
}
