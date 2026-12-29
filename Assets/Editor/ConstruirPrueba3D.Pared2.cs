using System.Linq;
using UnityEngine;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// Pared 2: ventana con juguetes, cortina, tocador y banquito. El tocador y el banquito tienen
/// patas, así que son recortes planos del dibujo a su profundidad (la sombra sale con la forma
/// exacta). La ventana y la barra de la cortina quedan pintadas.
/// </summary>
public static partial class ConstruirPrueba3D
{
    // Profundidades: salen de dónde toca el piso cada cosa en el dibujo.
    private const float ZBanco = 5.16f, ZTocador = 5.44f, ZAdorno = 5.6f, ZCortina = 5.8f,
        ZPatasAtras = 5.85f, ZJuguetes = 5.88f, ZEspejo = 5.9f;

    private static readonly (string nombre, float z, Vector2[] p)[] Siluetas2 =
    {
        ("Muneca", ZJuguetes, M(302,339, 304,310, 308,301, 305,291, 314,286, 320,291, 318,301, 324,310, 326,339)),
        ("Cruz", ZJuguetes, M(330,260, 339,260, 339,269, 351,269, 351,278, 339,278, 339,324, 346,324, 346,332, 326,332, 326,324, 330,324, 330,278, 318,278, 318,269, 330,269)),
        ("Carrito", ZJuguetes, M(353,319, 361,318, 375,304, 402,304, 411,318, 420,319, 420,328, 405,328, 404,335, 395,336, 392,328, 380,328, 378,335, 369,335, 368,328, 353,326)),
        ("Monstruo", ZJuguetes, M(428,285, 435,280, 442,268, 434,261, 434,256, 444,248, 452,250, 465,260, 475,275, 484,290, 482,310, 490,324, 500,322, 502,310, 505,328, 492,332, 475,325, 465,324, 460,330, 442,331, 442,324, 449,322, 442,309, 444,286, 431,289)),
        ("Muneco", ZJuguetes, M(502,302, 515,302, 522,295, 522,287, 529,285, 531,294, 542,295, 545,286, 550,287, 548,298, 533,305, 532,314, 536,332, 529,332, 525,318, 520,332, 514,332, 518,325, 522,310, 515,306, 505,306)),
        ("Cortina", ZCortina, M(488,88, 495,84, 605,86, 661,90, 659,108, 652,175, 652,225, 650,310, 659,308, 658,315, 650,325, 650,335, 671,478, 655,478, 650,480, 640,490, 642,499, 626,499, 612,485, 601,482, 594,500, 569,490, 605,395, 614,338, 611,322, 575,285, 538,235, 508,191, 502,170, 490,108, 484,102)),
        ("Espejo", ZEspejo, M(880,335, 880,195, 890,172, 905,155, 925,140, 945,133, 955,118, 968,115, 975,128, 985,118, 1000,130, 1015,140, 1030,155, 1045,172, 1055,195, 1055,335)),
        ("Florero", ZAdorno, M(732,268, 755,260, 738,240, 768,248, 765,237, 782,240, 757,198, 785,207, 783,185, 792,185, 797,240, 805,227, 818,227, 815,180, 835,190, 840,187, 838,210, 857,193, 858,210, 872,206, 872,217, 880,223, 892,210, 890,230, 877,247, 878,263, 865,287, 848,287, 847,303, 855,313, 852,330, 842,338, 825,340, 812,333, 805,320, 808,303, 817,295, 802,293, 802,273, 788,283, 778,295, 775,280, 758,283, 760,268)),
        ("CajitaIzq", ZAdorno, M(808,345, 820,329, 905,329, 922,347, 922,375, 820,375, 820,345)),
        ("CajitaDer", ZAdorno, M(1025,330, 1118,330, 1145,345, 1128,374, 1037,374, 1037,340)),
        ("Frascos", ZAdorno, M(918,358, 918,317, 923,313, 923,305, 930,305, 931,313, 936,317, 940,313, 941,307, 948,307, 948,313, 953,318, 958,320, 968,313, 969,308, 978,308, 978,317, 988,322, 992,320, 992,300, 1012,300, 1012,360, 1002,363, 992,357, 960,357, 955,355, 945,362, 937,358, 925,360)),
        ("Dosificador", ZAdorno, M(1072,332, 1072,275, 1085,268, 1085,258, 1098,256, 1092,262, 1108,275, 1108,332)),
        ("Perfume", ZAdorno, M(1101,340, 1101,312, 1108,305, 1108,293, 1116,293, 1117,306, 1124,314, 1122,340)),
        ("Vaso", 5.49f, M(1115,347, 1146,347, 1141,382, 1120,382)),
        ("PatasAtrasIzq", ZPatasAtras, M(771,425, 790,398, 804,398, 782,430, 784,450, 800,480, 790,498, 808,530, 800,568, 784,571, 785,565, 795,555, 800,535, 771,462)),
        ("PatasAtrasDer", ZPatasAtras, M(1140,461, 1160,480, 1155,485, 1140,520, 1132,540, 1138,568, 1122,571, 1115,510, 1130,480)),
    };

    private static readonly Vector2[] FrenteTocador = M(806,388, 1180,386, 1180,396, 1169,398, 1168,451, 1175,475, 1195,502, 1175,540, 1160,565, 1168,590, 1182,608, 1158,608, 1138,565, 1142,540, 1160,502, 1148,470, 1135,461, 1105,450, 900,450, 850,461, 828,479, 825,502, 834,530, 844,565, 836,582, 825,606, 804,608, 802,602, 819,591, 824,570, 808,530, 790,498, 800,480, 819,450, 819,400, 808,395);
    private static readonly Vector2[] Banquito = M(894,489, 902,486, 1060,486, 1070,491, 1096,519, 1096,560, 1090,568, 1092,580, 1090,592, 1096,635, 1080,635, 1076,608, 1072,580, 1065,568, 932,568, 925,580, 919,600, 922,636, 905,638, 901,630, 908,595, 908,568, 900,562, 894,550);

    private static GameObject Pared2()
    {
        var huecos = Siluetas2.Select(s => (s.p, 5f)).Concat(new[]
        {
            (FrenteTocador, 6f), (Banquito, 6f),
            (M(792,349, 1130,349, 1180,385, 806,386), 4f), // la tapa del tocador
        });
        var pared = NuevaPared(2, new Vector2(607f, 300f), huecos, new Rect(90f, 130f, 60f, 120f));
        var t = pared.transform;

        Transform Grupo(string nombre, params string[] piezas)
        {
            var go = new GameObject(nombre).transform;
            go.SetParent(t, false);
            foreach (var s in Siluetas2.Where(s => piezas.Contains(s.nombre))) Recorte(s.nombre, go, s.p, s.z);
            return go;
        }

        var juguetes = Grupo("Juguetes", "Muneca", "Cruz", "Carrito", "Monstruo", "Muneco");
        var cortina = Grupo("Cortina", "Cortina");
        var espejo = Grupo("Espejo", "Espejo");
        var tocador = Grupo("Tocador", "Florero", "CajitaIzq", "CajitaDer", "Frascos", "Dosificador", "Perfume", "Vaso", "PatasAtrasIzq", "PatasAtrasDer");
        Mueble(tocador, FrenteTocador, ZTocador, M(806,385, 1180,385), M(792,349, 1130,349), false);
        var banco = Grupo("Banquito");
        Recorte("Banco", banco, Banquito, ZBanco);

        float X(float px, float z) => C.Punto(px / 1.4f, 0f, z).x;
        Obstaculo(t, "Tocador", X(810f, ZTocador), X(1175f, ZTocador), ZTocador, C.Fondo);
        Obstaculo(t, "Banquito", X(900f, ZBanco), X(1092f, ZBanco), ZBanco, ZTocador);
        Obstaculo(t, "Cortina", X(640f, ZCortina), X(830f, ZCortina), ZCortina - 0.05f, C.Fondo);

        // Lo que se puede revisar. Textos provisionales.
        Revisable(juguetes.gameObject, "Mirar los juguetes", new Vector2(-1.1f, 5.45f),
            new[] { "Los juguetes de cuando mamá era chica." });
        Revisable(cortina.gameObject, "Mirar detrás de la cortina", new Vector2(-0.05f, 5.4f),
            new[] { "No hay nadie. Solo la noche." });
        Revisable(tocador.gameObject, "Revisar el tocador", new Vector2(0.2f, 5.3f),
            new[] { "Los frascos de la abuelita. Todo huele a ella." });
        var conLlave = tocador.GetComponent<Terror.Prueba3D.Interactuable3D>();
        Poner(conLlave, "idConObjeto", "llave_armario");
        Poner(conLlave, "textoConObjeto", "La llave no entra aquí. Es la del armario.");
        Revisable(espejo.gameObject, "Mirar el espejo", new Vector2(1.85f, 5.3f),
            new[] { "El espejo está muy oscuro." });
        return pared;
    }
}
