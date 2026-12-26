using System.Linq;
using Terror.Prueba3D;
using UnityEngine;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// Pared 1: puerta, veladores, cama y lo que tienen encima. Las siluetas están medidas sobre
/// el dibujo a 1400 px de ancho (M las pasa a los 1000 px que usa la cámara). Lo colgado en
/// la pared (cuadros, cruz, calendario, plantas) queda pintado.
/// </summary>
public static partial class ConstruirPrueba3D
{
    private static Vector2[] M(params float[] n) => Pares(n, 0f, 0f, 1.4f);

    // Profundidades: salen de dónde tocan el piso en el dibujo.
    // Al costado: parado enfrente tapaba el cajón con la caja de fósforos (video del 24/12).
    private static readonly Vector2 LadoDelVelador = new Vector2(-0.68f, 5.2f);
    private const float ZVelador = 5.45f, ZEncima = 5.6f, ZCama = 4.92f, ZFondo = 5.97f;

    private static readonly (string nombre, float z, Vector2[] p)[] Siluetas1 =
    {
        ("Respaldo", 5.93f, M(758,340, 1030,340, 1030,450, 758,450)),
        ("Almohadas", 5.75f, M(791,450, 797,405, 830,395, 875,390, 915,394, 918,408, 975,395, 1014,385, 1016,402, 1031,428, 1025,446, 925,454, 905,452, 800,448)),
        ("Lampara", ZEncima, M(640,312, 668,312, 690,374, 655,378, 652,396, 658,405, 650,412, 653,421, 640,421, 642,412, 636,402, 645,396, 646,378, 618,372)),
        ("Reloj", ZEncima, M(611,415, 632,412, 638,430, 628,434, 611,431)),
        ("Portarretrato", ZEncima, M(674,381, 705,381, 705,433, 674,433)),
        ("Taza", ZEncima, M(715,397, 724,391, 738,391, 741,398, 753,398, 754,414, 741,419, 740,431, 731,434, 716,431)),
        ("Virgen", ZEncima, M(1063,298, 1074,296, 1085,325, 1097,350, 1096,365, 1090,372, 1083,400, 1087,415, 1085,425, 1055,425, 1052,413, 1056,403, 1044,382, 1046,360, 1050,345, 1047,338, 1058,310)),
        ("Joyero", ZEncima, M(1093,385, 1105,375, 1130,374, 1141,386, 1140,400, 1127,405, 1140,410, 1148,420, 1138,435, 1100,436, 1091,420, 1103,405, 1093,398)),
        ("Florero", ZEncima, M(1141,301, 1149,301, 1157,318, 1165,325, 1177,320, 1190,335, 1186,348, 1172,357, 1156,357, 1153,366, 1167,375, 1175,388, 1173,428, 1165,432, 1150,432, 1143,428, 1143,388, 1148,373, 1147,364, 1130,367, 1121,350, 1121,338, 1132,332, 1123,318, 1141,318)),
    };

    private static readonly Vector2[] FrenteVeladorIzq = M(602,437, 757,437, 757,455, 748,456, 748,603, 730,603, 727,596, 630,596, 627,603, 613,603, 613,456, 602,455);
    private static readonly Vector2[] FrenteVeladorDer = M(1067,436, 1204,436, 1204,445, 1196,446, 1196,603, 1070,603, 1070,445, 1067,444);
    private static readonly Vector2[] PieCama = M(750,600, 777,576, 1043,573, 1111,577, 1111,663, 1087,663, 1076,650, 1076,627, 787,627, 787,663, 752,663);
    private static readonly Vector2[] Colcha = M(750,455, 760,432, 778,425, 1035,425, 1048,447, 1115,505, 1134,586, 1043,575, 777,578, 743,605, 743,470);

    private static GameObject Pared1()
    {
        var huecos = Siluetas1.Select(s => (s.p, 5f)).Concat(new[]
        {
            (FrenteVeladorIzq, 6f), (FrenteVeladorDer, 6f), (PieCama, 6f), (Colcha, 6f),
            (M(602,437, 610,413, 752,413, 757,437), 4f), (M(1038,416, 1185,418, 1204,437, 1067,437), 4f),
        });
        var pared = NuevaPared(1, new Vector2(437f, 357f), huecos, new Rect(300f, 240f, 50f, 100f));
        var t = pared.transform;

        Transform Grupo(string nombre)
        {
            var go = new GameObject(nombre).transform;
            go.SetParent(t, false);
            return go;
        }

        var veladorIzq = Grupo("Velador_Izquierdo");
        Mueble(veladorIzq, FrenteVeladorIzq, ZVelador, M(602,437, 757,437), M(610,413, 752,413));
        var veladorDer = Grupo("Velador_Derecho");
        Mueble(veladorDer, FrenteVeladorDer, ZVelador, M(1067,436, 1204,436), M(1039,416, 1185,418));

        var cama = Grupo("Cama");
        Recorte("Pie", cama, PieCama, ZCama);
        ColchaInclinada(cama);

        var objetos = Grupo("Objetos");
        foreach (var s in Siluetas1) Recorte(s.nombre, objetos, s.p, s.z);
        // La puerta es parte de la pared: se recorta apenas delante para poder marcarla.
        Recorte("Puerta", objetos, M(108,32, 381,32, 381,562, 108,562), 5.99f);

        float X(float px, float z) => C.Punto(px / 1.4f, 0f, z).x;
        Obstaculo(t, "VeladorIzq", X(605f, ZVelador), X(752f, ZVelador), ZVelador, C.Fondo);
        Obstaculo(t, "VeladorDer", X(1070f, ZVelador), X(1200f, ZVelador), ZVelador, C.Fondo);
        Obstaculo(t, "Cama", X(750f, ZCama), X(1125f, ZCama), ZCama, C.Fondo);

        // Lo que se puede revisar. Textos provisionales.
        Revisable(veladorIzq.gameObject, "Revisar el velador", LadoDelVelador, null); // lo completa Acertijo
        Revisable(objetos.Find("Virgen").gameObject, "Mirar la virgen", new Vector2(1.75f, 5.2f),
            new[] { "La abuelita le reza todas las noches." });
        Revisable(cama.gameObject, "Mirar la cama", new Vector2(0.7f, 4.6f),
            new[] { "La cama está hecha. Nadie durmió aquí." });
        Revisable(objetos.Find("Puerta").gameObject, "Probar la puerta", new Vector2(-1.5f, 5.7f),
            new[] { "Está cerrada. No abre." });
        return pared;
    }

    // Un mueble contra la pared: el frente recortado del dibujo, la tapa hasta el fondo y los costados.
    private static void Mueble(Transform padre, Vector2[] frente, float z, Vector2[] bordeFrente, Vector2[] bordeFondo, bool costados = true)
    {
        Recorte("Frente", padre, frente, z);
        Vector3 d = C.Punto(bordeFrente[0].x, bordeFrente[0].y, z), c = C.Punto(bordeFrente[1].x, bordeFrente[1].y, z);
        Vector3 a = new Vector3(C.Punto(bordeFondo[0].x, 0f, ZFondo).x, d.y, ZFondo);
        Vector3 b = new Vector3(C.Punto(bordeFondo[1].x, 0f, ZFondo).x, c.y, ZFondo);
        Rejilla("Tapa", padre, mDibujo, a, b, c, d, 8, 8);
        if (!costados) return;
        Vector3 Piso(Vector3 p) => new Vector3(p.x, 0f, p.z);
        Rejilla("Costado_Izquierdo", padre, mDibujo, a, d, Piso(d), Piso(a), 8, 8, Oscuro);
        Rejilla("Costado_Derecho", padre, mDibujo, c, b, Piso(b), Piso(c), 8, 8, Oscuro);
    }

    // La colcha sube del pie de la cama hacia las almohadas: cada punto del contorno se lleva a
    // ese plano inclinado, así desde la cámara se ve igual al dibujo.
    private static void ColchaInclinada(Transform padre)
    {
        const float zFrente = ZCama, zAtras = ZFondo;
        float yFrente = C.Punto(0f, 577f / 1.4f, zFrente).y, yAtras = C.Punto(0f, 425f / 1.4f, zAtras).y;
        float sube = (yAtras - yFrente) / (zAtras - zFrente);

        var go = new GameObject("Colcha");
        go.transform.SetParent(padre, false);
        var m = new Constructor();
        foreach (var p in Colcha)
        {
            float caida = (p.y - C.FugaY) / C.Focal;
            float z = Mathf.Min(ZFondo, (C.AlturaOjo - yFrente + sube * zFrente) / (caida + sube));
            m.Vertice(C.Punto(p.x, p.y, z), Vector3.up, null);
        }
        m.t.AddRange(Triangular(Colcha));
        m.Poner(go, "Colcha", mDibujo, Vector3.zero);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
    }
}
