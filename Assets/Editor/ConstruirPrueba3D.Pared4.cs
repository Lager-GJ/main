using System.Collections.Generic;
using System.Linq;
using Terror.Prueba3D;
using UnityEditor.Events;
using UnityEngine;
using C = Terror.Prueba3D.CamaraPared3D;

public static partial class ConstruirPrueba3D
{
    private const float ZArmario = 5.305f, ZRepisa1 = 5.59f, ZRepisa2 = 5.415f;
    private static readonly (string nombre, float z, Vector2[] p)[] Siluetas4 =
    {
        ("Frazadas", 5.6f, Arriba(566,38, 570,27, 590,24, 640,24, 664,30, 667,38, 660,43, 671,50, 671,60, 664,66, 568,66, 562,58, 566,48)),
        ("Canasto", 5.6f, Arriba(697,32, 706,28, 748,28, 751,36, 745,42, 750,52, 741,66, 706,66, 698,52, 703,42)),
        ("Caja", 5.6f, Arriba(768,31, 776,29, 852,29, 854,42, 851,66, 771,66, 771,42)),
        ("Vela1", 5.72f, Rep(203,372, 206,332, 190,324, 192,318, 203,316, 203,222, 213,204, 224,218, 226,316, 238,318, 238,324, 224,332, 224,372)),
        ("Jarron", 5.75f, Rep(228,200, 250,155, 252,125, 270,118, 272,103, 304,95, 304,82, 295,65, 322,29, 347,65, 332,82, 332,96, 372,108, 392,128, 392,160, 428,222, 428,376, 278,376, 278,340, 226,290)),
        ("Gato", 5.68f, Rep(370,378, 372,300, 358,290, 355,240, 372,250, 395,250, 412,238, 416,268, 432,290, 460,330, 472,360, 466,376)),
        ("Tarro", 5.75f, Rep(470,374, 470,270, 459,262, 459,222, 504,212, 506,202, 524,202, 526,212, 571,225, 570,264, 560,272, 560,374)),
        ("Diploma", 5.88f, Rep(556,181, 784,181, 784,366, 582,366, 556,340)),
        ("Bol", 5.7f, Rep(605,376, 605,345, 628,305, 690,297, 766,318, 768,340, 781,350, 772,379)),
        ("Vela2", 5.75f, Rep(780,374, 775,238, 798,232, 800,220, 806,232, 826,240, 834,368, 812,376)),
        ("Mantel", 5.57f, Rep(150,383, 482,383, 285,549, 262,547)),
        ("Planta", 5.68f, Rep(172,712, 172,650, 140,650, 110,642, 130,600, 75,618, 58,608, 95,583, 95,548, 140,553, 116,510, 116,472, 163,490, 185,495, 232,515, 232,545, 330,539, 318,572, 292,574, 366,560, 362,602, 340,606, 292,606, 272,716, 180,714)),
        ("Frascos", 5.62f, Rep(372,710, 372,622, 402,618, 406,640, 418,640, 420,620, 428,618, 426,590, 466,592, 468,612, 490,612, 492,708)),
        ("Frasquito", 5.6f, Rep(293,692, 305,665, 312,648, 350,648, 354,664, 370,690, 356,713, 308,715)),
        ("Globo", 5.6f, Rep(504,610, 520,575, 565,560, 611,568, 628,605, 625,640, 610,672, 612,706, 590,717, 524,712, 520,672, 504,645)),
        ("Marco", 5.85f, Rep(730,487, 852,490, 810,688, 690,682)),
        ("Angel", 5.68f, Rep(590,478, 640,478, 666,518, 685,485, 715,476, 734,490, 736,525, 799,556, 775,581, 742,562, 736,612, 716,622, 714,668, 720,680, 716,708, 614,710, 614,680, 650,668, 654,610, 638,570, 654,540, 618,520)),
        ("Espejo", 5.92f, Arriba(424,140, 432,134, 455,130, 472,119, 490,130, 513,134, 522,140, 522,250, 513,257, 490,260, 472,267, 455,260, 432,257, 424,250)),
    };

    private static GameObject Pared4(out ArmarioPrueba3D armario)
    {
        var huecos = Siluetas4.Select(s => (s.p, 5f)).Concat(new[]
        {
            (Arriba(555, 62, 884, 62, 884, 445, 555, 445), 2f),
            (Arriba(880, 70, 890, 70, 936, 398, 880, 398), 2f), // su sombra pintada: ahora la hace la luz
            (Rep(71, 383, 175, 363, 975, 363, 975, 445, 71, 445), 3f),
            (Rep(74, 727, 200, 660, 970, 660, 970, 785, 74, 785), 3f),
        });
        var pared = NuevaPared(4, new Vector2(576f, 250f), huecos, new Rect(405f, 285f, 120f, 90f));
        var t = pared.transform;
        Armario(t, out armario);
        Repisas(t);
        var objetos = new GameObject("Objetos").transform;
        objetos.SetParent(t, false);
        foreach (var s in Siluetas4) Recorte(s.nombre, objetos, s.p, s.z);
        // Las repisas están a la altura de la cabeza de Luis: no se mete debajo.
        Vector3 a = C.Punto(Rep(71f, 0f)[0].x, 300f, ZRepisa2), b = C.Punto(Rep(899f, 0f)[0].x, 300f, ZRepisa2);
        Obstaculo(t, "Bajo_Repisas", a.x - 0.05f, b.x + 0.05f, ZRepisa2, C.Fondo);

        // Lo que se puede revisar. Textos provisionales.
        var armarioRevisable = Revisable(armario.gameObject, "Revisar el armario", new Vector2(1.05f, 5.15f), null);
        UnityEventTools.AddPersistentListener(EventoDe(armarioRevisable), armario.Entrar);
        Revisable(objetos.Find("Espejo").gameObject, "Mirar el espejo", new Vector2(-0.15f, 5.65f),
            new[] { "Casi no me veo... está todo muy oscuro.", "Por un momento me pareció que había alguien atrás." });
        Revisable(objetos.Find("Diploma").gameObject, "Mirar el diploma", new Vector2(-0.9f, 5.2f),
            new[] { "Un diploma viejo. El nombre ya no se lee." });
        Revisable(objetos.Find("Frascos").gameObject, "Mirar los frascos", new Vector2(-1.3f, 5.2f),
            new[] { "Frascos con hierbas secas. Huelen a la abuelita." });
        return pared;
    }

    // ---------- Armario ----------

    private static void Armario(Transform pared, out ArmarioPrueba3D control)
    {
        var raiz = new GameObject("Armario");
        raiz.transform.SetParent(pared, false);
        control = raiz.AddComponent<ArmarioPrueba3D>();
        Transform t = raiz.transform;
        const float x0 = 571.4f, x1 = 879.7f, y0 = 64.5f, y1 = 442f, z = ZArmario;
        const float puerta0 = 682f, puertaM = 773.7f, puerta1 = 868.7f;
        const float p0 = 74.2f, p1 = 340.6f, c0 = 346.4f, c1 = 381f, c2 = 387f, c3 = 430f;

        // Frente fijo: la puerta de la izquierda y el marco. Quedan huecos para lo que se abre.
        Frente("Frente_Izquierda", t, x0, y0, puerta0, y1, z);
        Frente("Frente_Derecha", t, puerta1, y0, x1, y1, z);
        Frente("Marco_Arriba", t, puerta0, y0, puerta1, p0, z);
        Frente("Marco_Medio", t, puerta0, p1, puerta1, c0, z);
        Frente("Marco_Cajones", t, puerta0, c1, puerta1, c2, z);
        Frente("Marco_Abajo", t, puerta0, c3, puerta1, y1, z);

        // Costado izquierdo: es el que se ve en el dibujo.
        Vector3 f0 = C.Punto(x0, y0, z), f1 = C.Punto(x0, y1, z), b0 = C.Punto(558f, 68.5f, 5.99f);
        Rejilla("Costado_Izquierdo", t, mDibujo, b0, f0, f1, new Vector3(b0.x, 0f, 5.99f), 24, 12);
        // Lados que no se dibujaron: madera oscura lisa.
        Vector3 d0 = C.Punto(x1, y0, z), d1 = C.Punto(x1, y1, z);
        Liso("Costado_Derecho", t, d0, Atras(d0), Atras(d1), d1);
        Liso("Techo", t, Atras(f0), Atras(d0), d0, f0);
        // Por dentro.
        Vector3 i0 = C.Punto(puerta0, p0, z), i1 = C.Punto(puerta0, c3, z), j0 = C.Punto(puerta1, p0, z), j1 = C.Punto(puerta1, c3, z);
        Liso("Dentro_Fondo", t, Atras(i0), Atras(j0), Atras(j1), Atras(i1));
        Liso("Dentro_Izquierda", t, i0, Atras(i0), Atras(i1), i1);
        Liso("Dentro_Derecha", t, Atras(j0), j0, j1, Atras(j1));
        Vector3 e0 = C.Punto(puerta0, p1, z), e1 = C.Punto(puerta1, p1, z);
        Liso("Dentro_Estante", t, Atras(e0), Atras(e1), e1, e0);

        Caja("Puerta_Izquierda", t, puerta0, p0, puertaM, p1, z, 0.03f, true, new Vector3(0f, 105f, 0f), Vector3.zero);
        Caja("Puerta_Derecha", t, puertaM, p0, puerta1, p1, z, 0.03f, false, new Vector3(0f, -105f, 0f), Vector3.zero);
        Caja("Cajon_Arriba", t, puerta0, c0, puerta1, c1, z, 0.45f, true, Vector3.zero, new Vector3(0f, 0f, -0.32f));
        Caja("Cajon_Abajo", t, puerta0, c2, puerta1, c3, z, 0.45f, true, Vector3.zero, new Vector3(0f, 0f, -0.32f));

        // Para el clic: el cuerpo entero, apenas detrás de las puertas y los cajones.
        var col = raiz.AddComponent<BoxCollider>();
        Vector3 min = new Vector3(f0.x, 0f, z + 0.05f), max = new Vector3(d0.x, f0.y, 5.98f);
        col.center = (min + max) * 0.5f;
        col.size = max - min;
    }

    private static Vector3 Atras(Vector3 p) => new Vector3(p.x, p.y, 5.97f);

    private static void Frente(string n, Transform padre, float x0, float y0, float x1, float y1, float z) =>
        Rejilla(n, padre, mDibujo, C.Punto(x0, y0, z), C.Punto(x1, y0, z), C.Punto(x1, y1, z), C.Punto(x0, y1, z), 1, 1);

    private static void Liso(string n, Transform padre, Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
        Rejilla(n, padre, mDibujo, a, b, c, d, 1, 1, Oscuro);

    // Una caja con el dibujo al frente y madera lisa en los demás lados. Gira desde un borde.
    private static void Caja(string nombre, Transform padre, float x0, float y0, float x1, float y1, float z, float fondo,
        bool bordeIzquierdo, Vector3 giro, Vector3 corrida)
    {
        Vector3 a = C.Punto(x0, y0, z), b = C.Punto(x1, y0, z), c = C.Punto(x1, y1, z), d = C.Punto(x0, y1, z);
        Vector3 origen = bordeIzquierdo ? d : c, h = new Vector3(0f, 0f, fondo);
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = origen;

        var malla = new Constructor();
        malla.Cara(a, b, c, d, 1, 1, null);
        malla.Cara(b + h, a + h, d + h, c + h, 1, 1, Oscuro);
        malla.Cara(a + h, a, d, d + h, 1, 1, Oscuro);
        malla.Cara(b, b + h, c + h, c, 1, 1, Oscuro);
        malla.Cara(d, c, c + h, d + h, 1, 1, Oscuro);
        if (fondo < 0.1f) malla.Cara(a + h, b + h, b, a, 1, 1, Oscuro);
        else
        {
            // Un cajón: abierto por arriba, se ven el piso y los lados por dentro.
            Vector3 s = Vector3.up * 0.01f;
            malla.Cara(d + h + s, c + h + s, c + s, d + s, 1, 1, Oscuro);
            malla.Cara(a, a + h, d + h, d, 1, 1, Oscuro);
            malla.Cara(b + h, b, c, c + h, 1, 1, Oscuro);
            malla.Cara(a + h, b + h, c + h, d + h, 1, 1, Oscuro);
        }
        malla.Poner(go, nombre, mDibujo, -origen);

        var col = go.AddComponent<BoxCollider>();
        col.center = (a + c + h) * 0.5f - origen;
        col.size = new Vector3(b.x - a.x, a.y - d.y, fondo);
        var pieza = go.AddComponent<PiezaQueAbre3D>();
        Poner(pieza, "giroAbierta", giro);
        Poner(pieza, "corridaAbierta", corrida);
    }

    // ---------- Repisas y recortes ----------

    private static void Repisas(Transform pared)
    {
        var raiz = new GameObject("Repisas").transform;
        raiz.SetParent(pared, false);
        Repisa("Repisa_Arriba", raiz, Rep(71, 383, 820, 443, 899, 363), ZRepisa1);
        Repisa("Repisa_Abajo", raiz, Rep(74, 727, 822, 783, 898, 665), ZRepisa2);
    }

    // p: esquina de arriba a la izquierda del frente, esquina de abajo a la derecha, y esquina de atrás a la derecha.
    private static void Repisa(string nombre, Transform padre, Vector2[] p, float z)
    {
        Vector3 a = C.Punto(p[0].x, p[0].y, z), c = C.Punto(p[1].x, p[1].y, z);
        Vector3 b = new Vector3(c.x, a.y, z), d = new Vector3(a.x, c.y, z);
        Vector3 At(Vector3 v) => new Vector3(v.x, v.y, C.Fondo - 0.01f);
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var m = new Constructor();
        m.Cara(a, b, c, d, 1, 1, null);                       // frente
        m.Cara(At(a), At(b), b, a, 12, 8, null);              // arriba
        m.Cara(b, At(b), At(c), c, 8, 1, null);               // costado derecho, dibujado
        m.Cara(At(a), a, d, At(d), 1, 1, p[0] + Vector2.one * 5f);
        m.Cara(d, c, At(c), At(d), 1, 1, p[0] + Vector2.one * 5f);
        m.Poner(go, nombre, mDibujo, Vector3.zero);
    }
}
