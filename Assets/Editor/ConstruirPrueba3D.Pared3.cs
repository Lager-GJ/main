using System.Linq;
using UnityEngine;
using C = Terror.Prueba3D.CamaraPared3D;

/// <summary>
/// Pared 3: canasta, máquina de coser, silla y mueble de la tele. La máquina y la silla se arman
/// con varios recortes (para que se vea a través de los huecos); el mueble de la tele es una caja.
/// </summary>
public static partial class ConstruirPrueba3D
{
    // Profundidades: salen de dónde toca el piso cada cosa en el dibujo.
    private const float ZCanasta = 5.4f, ZTele = 5.4f, ZMueble = 5.41f, ZMesaCostura = 5.49f, ZSilla = 5.53f,
        ZCostura = 5.62f, ZSobreTele = 5.6f, ZHierro = 5.62f, ZRespaldo = 5.78f, ZPatasCostura = 5.9f;

    private static readonly (string nombre, float z, Vector2[] p)[] Siluetas3 =
    {
        ("Canasta", ZCanasta, M(204,500, 230,468, 232,458, 242,456, 250,462, 258,456, 278,454, 280,449, 310,455, 315,464, 326,465, 322,454, 338,452, 340,465, 326,478, 322,535, 318,598, 285,610, 250,610, 230,598, 224,530, 215,531)),
        ("Maquina", ZCostura, M(395,290, 398,268, 410,255, 422,251, 430,260, 445,276, 465,284, 488,278, 490,258, 508,258, 508,275, 520,278, 525,268, 538,270, 541,295, 532,322, 522,325, 522,350, 468,351, 488,332, 488,310, 480,298, 442,300, 420,316, 401,315, 401,300, 392,286)),
        ("Alfiletero", ZCostura, M(556,312, 568,308, 590,306, 599,315, 595,325, 596,348, 586,351, 560,348, 557,325)),
        ("Tapa", ZMesaCostura, M(309,356, 605,356, 602,365, 309,364)),
        ("Cajoncito", ZMesaCostura, M(309,364, 360,364, 360,392, 309,392)),
        ("PataIzq", ZMesaCostura, M(372,364, 383,364, 383,590, 386,594, 385,599, 378,601, 370,598, 369,591, 372,588)),
        ("PataDer", ZMesaCostura, M(542,364, 556,364, 556,574, 560,578, 559,582, 551,585, 552,596, 548,602, 539,601, 536,594, 542,588)),
        ("Hierro1", ZHierro, M(383,374, 421,399, 446,437, 437,439, 414,404, 383,386)),
        ("Hierro2", ZHierro, M(533,365, 542,365, 542,375, 505,399, 490,446, 479,442, 491,399)),
        ("Hierro3", ZHierro, M(542,389, 542,399, 525,402, 500,450, 490,446, 516,399)),
        ("HierroCentro", ZHierro, M(435,438, 485,439, 495,456, 430,456)),
        ("Hierro4", ZHierro, M(430,450, 445,456, 415,480, 383,492, 383,474, 405,472)),
        ("Hierro5", ZHierro, M(475,452, 495,448, 542,490, 542,520, 525,510, 508,520, 515,500, 535,492)),
        ("Hierro6", ZHierro, M(383,528, 415,479, 418,490, 383,540)),
        ("Pedal", ZHierro, M(418,528, 524,529, 515,574, 402,574)),
        ("PatasAtrasCostura", ZPatasCostura, M(409,365, 417,365, 417,540, 409,540)),
        ("PosteIzq", ZRespaldo, M(682,268, 702,268, 702,427, 682,427)),
        ("PosteDer", ZRespaldo, M(800,268, 807,267, 819,278, 819,427, 800,427)),
        ("Travesano1", ZRespaldo, M(702,268, 800,268, 800,339, 702,339)),
        ("Travesano2", ZRespaldo, M(702,358, 800,358, 800,389, 702,389)),
        ("Travesano3", ZRespaldo, M(702,418, 800,418, 800,427, 702,427)),
        ("PataAtrasSilla", ZRespaldo, M(796,483, 807,483, 807,542, 800,542)),
        ("Tele", ZTele, M(932,249, 1145,272, 1145,424, 954,424, 932,405)),
        ("Antena", ZSobreTele, M(958,235, 965,218, 975,209, 998,208, 1008,220, 1010,234, 990,236)),
        ("Varilla1", ZSobreTele, M(960,94, 963,94, 988,209, 984,209)),
        ("Varilla2", ZSobreTele, M(980,88, 983,88, 989,209, 986,209)),
        ("Piedra", ZSobreTele, M(1029,235, 1032,225, 1040,206, 1036,191, 1050,184, 1071,191, 1065,206, 1068,224, 1074,230, 1068,236)),
        ("Planta", ZSobreTele, M(1106,172, 1090,200, 1098,182, 1072,195, 1082,175, 1071,160, 1092,150, 1088,128, 1110,130, 1102,108, 1122,118, 1140,115, 1155,90, 1168,89, 1152,120, 1182,119, 1155,138, 1178,160, 1162,160, 1180,200, 1162,180, 1162,235, 1150,239, 1115,238, 1106,230)),
    };

    private static readonly Vector2[] FrenteSilla = M(681,461, 835,460, 835,596, 814,596, 813,483, 702,483, 702,597, 681,597);
    private static readonly Vector2[] FrenteMueble = M(926,240, 1188,240, 1188,608, 926,608);

    private static GameObject Pared3()
    {
        var huecos = Siluetas3.Select(s => (s.p, 5f)).Concat(new[]
        {
            (FrenteSilla, 6f), (FrenteMueble, 6f),
            (M(345,333, 614,334, 605,357, 309,357), 4f),  // tapa de la mesa de coser
            (M(682,427, 819,427, 835,462, 681,462), 4f),    // asiento
            (M(904,229, 1168,229, 1188,241, 926,241), 4f),     // tapa del mueble
            (M(904,229, 927,240, 927,608, 904,562), 4f),      // costado del mueble
        });
        var pared = NuevaPared(3, new Vector2(534f, 218f), huecos, new Rect(110f, 80f, 100f, 70f));
        var t = pared.transform;

        Transform Grupo(string nombre, params string[] piezas)
        {
            var go = new GameObject(nombre).transform;
            go.SetParent(t, false);
            foreach (var s in Siluetas3.Where(s => piezas.Contains(s.nombre))) Recorte(s.nombre, go, s.p, s.z);
            return go;
        }

        var canasta = Grupo("Canasta", "Canasta");
        var costura = Grupo("Costura", "Maquina", "Alfiletero", "Tapa", "Cajoncito", "PataIzq", "PataDer",
            "Hierro1", "Hierro2", "Hierro3", "HierroCentro", "Hierro4", "Hierro5", "Hierro6", "Pedal", "PatasAtrasCostura");
        Tapa(costura, ZMesaCostura, M(309,356, 605,356), M(345,333, 614,334));
        var silla = Grupo("Silla", "PosteIzq", "PosteDer", "Travesano1", "Travesano2", "Travesano3", "PataAtrasSilla");
        Mueble(silla, FrenteSilla, ZSilla, M(681,461, 835,460), M(682,428, 819,428), false);

        var mueble = Grupo("MuebleTele", "Antena", "Varilla1", "Varilla2", "Piedra", "Planta");
        Mueble(mueble, FrenteMueble, ZMueble, M(926,240, 1188,240), M(904,229, 1168,229), false);
        // El costado izquierdo está dibujado.
        var canto = M(904,229, 926,240, 926,608, 904,562);
        Vector3 d = C.Punto(canto[1].x, canto[1].y, ZMueble);
        Vector3 a = new Vector3(C.Punto(canto[0].x, 0f, ZFondo).x, d.y, ZFondo);
        Rejilla("Costado", mueble, mDibujo, a, d, new Vector3(d.x, 0f, d.z), new Vector3(a.x, 0f, a.z), 16, 16);
        var tele = Grupo("Televisor", "Tele");

        float X(float px, float z) => C.Punto(px / 1.4f, 0f, z).x;
        Obstaculo(t, "Canasta", X(224f, ZCanasta), X(326f, ZCanasta), ZCanasta, C.Fondo);
        Obstaculo(t, "Costura", X(310f, ZMesaCostura), X(604f, ZMesaCostura), ZMesaCostura, C.Fondo);
        Obstaculo(t, "Silla", X(682f, ZSilla), X(834f, ZSilla), ZSilla, C.Fondo);
        Obstaculo(t, "MuebleTele", X(905f, ZMueble), X(1186f, ZMueble), ZMueble, C.Fondo);

        // Lo que se puede revisar. Textos provisionales.
        Revisable(canasta.gameObject, "Revisar la canasta", new Vector2(-1.5f, 5.1f),
            new[] { "Ropa sin doblar. Nada más." });
        Revisable(costura.gameObject, "Mirar la máquina de coser", new Vector2(-0.8f, 5.2f),
            new[] { "La abuelita cosía aquí hasta tarde." });
        Revisable(silla.gameObject, "Mirar la silla", new Vector2(0.2f, 5.25f),
            new[] { "La silla quedó mirando al cuarto." });
        Revisable(tele.gameObject, "Mirar la tele", new Vector2(1.1f, 5.1f),
            new[] { "Está apagada. Me veo en el vidrio." });
        return pared;
    }

    // La tapa de una mesa: del borde de adelante a la pared.
    private static void Tapa(Transform padre, float z, Vector2[] bordeFrente, Vector2[] bordeFondo)
    {
        Vector3 d = C.Punto(bordeFrente[0].x, bordeFrente[0].y, z), c = C.Punto(bordeFrente[1].x, bordeFrente[1].y, z);
        Vector3 a = new Vector3(C.Punto(bordeFondo[0].x, 0f, ZFondo).x, d.y, ZFondo);
        Vector3 b = new Vector3(C.Punto(bordeFondo[1].x, 0f, ZFondo).x, c.y, ZFondo);
        Rejilla("Tablero", padre, mDibujo, a, b, c, d, 8, 8);
    }
}
