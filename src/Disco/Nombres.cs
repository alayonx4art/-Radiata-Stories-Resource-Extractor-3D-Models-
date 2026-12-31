namespace RadiataTools;

// Quién es quién. Cada persona tiene un número fijo en el juego y en su recurso están todos sus modelos.
// El orden del Libro de Amigos sale de las fichas de personaje (recurso 18: 305 fichas de 572 bytes;
// el byte 85 es el gremio y el 87 el lugar dentro del gremio) y se revisó con las biografías del recurso 204.
public static class Nombres
{
    // página del Libro de Amigos -> número de la persona y nombre
    static readonly (int persona, string nombre)[] Libro =
    {
        (1, "Jack Russell"),
        (2, "Ganz Rothschild"),
        (3, "Ridley Silverlake"),
        (301, "Dynas Stone"),
        (93, "Natalie Nanette"),
        (95, "Charlie Green"),
        (94, "Nina Harlin"),
        (96, "Leonard Ford"),
        (287, "Patrick Davis"),
        (288, "Putt Menzel"),
        (10, "Gawain Rothschild"),
        (12, "Elwen"),
        (13, "Gerald Nixon"),
        (14, "Caesar Wallace"),
        (15, "Alicia Allen"),
        (16, "Dennis Tenet"),
        (17, "Gareth Walker"),
        (18, "Gregory Julia"),
        (19, "Walter Stokes"),
        (20, "Jarvis Mondale"),
        (22, "Aldo Winner"),
        (23, "Gordon Napier"),
        (24, "Bruce Agard"),
        (25, "David Gore"),
        (26, "Conrad Jefferson"),
        (27, "Rolec Cheney"),
        (28, "Daniel Arthur"),
        (29, "Carlos Monroe"),
        (30, "Gene Madison"),
        (32, "Thanos Baines"),
        (33, "Curtis Agnew"),
        (34, "Cecil Welles"),
        (8, "Genius Weissheit"),
        (35, "Morgan Humphrey"),
        (36, "Felix Hayes"),
        (37, "Jill Kazan"),
        (38, "Ursula Cameron"),
        (39, "Derek Quayle"),
        (40, "Christoph"),
        (41, "Claudia Hamilton"),
        (42, "Ardoph Rockefeller"),
        (43, "Dimitri Lucas"),
        (233, "Leona Weissheit"),
        (44, "Aidan Welles"),
        (45, "Cornelia Griffith"),
        (46, "Faraus Buchanan"),
        (47, "Marietta Sturges"),
        (48, "Ernest Smight"),
        (49, "Franklin DeMille"),
        (50, "Johan Pierce"),
        (53, "Kain Garfield"),
        (54, "Fernando McKinley"),
        (55, "Anastasia Ryan"),
        (56, "Dwight Hill"),
        (57, "Godwin Hyams"),
        (9, "Rocky Mayvern"),
        (58, "Achilles Johnson"),
        (59, "Flora Penn"),
        (60, "Elena Richter"),
        (61, "Alvin Moore"),
        (62, "Vitas Young"),
        (63, "Cosmo Doyle"),
        (64, "Grant Altman"),
        (65, "Adina Richter"),
        (66, "Miranda Neame"),
        (67, "Edgar Dante"),
        (68, "Clive Parker"),
        (69, "Lulu Ritchie"),
        (70, "Eugene Edwards"),
        (71, "Nyx Crowe"),
        (72, "Ortoroz Taft"),
        (73, "Sonata Fourier"),
        (74, "Iris Anderson"),
        (75, "Nocturne Reiner"),
        (76, "Herz Ashby"),
        (4, "Rynka Quince"),
        (77, "Alba Redford"),
        (78, "Lily Milius"),
        (5, "Flau"),
        (79, "Jared Carter"),
        (80, "Pinky Frears"),
        (81, "Interlude Rodriguez"),
        (82, "Solo Frankl"),
        (83, "Joaquel Rieman"),
        (84, "Eon Herek"),
        (85, "Elmo"),
        (6, "Star Etoile Stern"),
        (7, "Sebastian"),
        (280, "Adele Russell"),
        (103, "Paul Studd"),
        (110, "Giske Terestat"),
        (118, "Lyle Jefferson"),
        (122, "Morfinn Martinez"),
        (123, "Bligh Hinds"),
        (128, "Dan Tyler"),
        (137, "Elef Bordor"),
        (138, "Ryan Blan"),
        (139, "Hip Dyke"),
        (140, "Nick Agard"),
        (143, "Golye Bartle"),
        (144, "Butch Necker"),
        (145, "Sarval Fulton"),
        (146, "Sunset Fulton"),
        (148, "Keaton Schmidt"),
        (149, "Tarkin Schmidt"),
        (150, "Gonber Nanashiino"),
        (151, "Leban Morrison"),
        (152, "Mook Harris"),
        (153, "Wal Irving"),
        (154, "Wyze Meyer"),
        (155, "Zeranium Prester"),
        (281, "Howard Rogers"),
        (283, "Astor Bostwick"),
        (285, "Synelia Bell"),
        (286, "Tony Basil"),
        (293, "Bran Farmer"),
        (294, "Stefan Neill"),
        (297, "Yack Jones"),
        (300, "Garcia Rooney"),
        (168, "Grigory"),
        (173, "Naom"),
        (170, "Dyvad"),
        (179, "Gil"),
        (180, "Shin"),
        (181, "Fan"),
        (182, "Row"),
        (183, "Pitt"),
        (184, "Few"),
        (185, "Alan"),
        (186, "Keane"),
        (188, "Clarence"),
        (189, "Serva"),
        (190, "Hyann"),
        (191, "Chatt"),
        (192, "Zida"),
        (193, "Franz"),
        (194, "Romaria"),
        (195, "Marsha"),
        (196, "Lufa"),
        (197, "Coco"),
        (198, "Martinez"),
        (199, "Santos"),
        (200, "Rika"),
        (201, "Mikey"),
        (207, "Gobrey"),
        (202, "Gob"),
        (203, "Lin"),
        (204, "Brie"),
        (205, "Gonn"),
        (206, "Golly"),
        (208, "Den"),
        (209, "Ben"),
        (210, "Aesop"),
        (211, "Monki"),
        (212, "Gabe"),
        (213, "Mason"),
        (214, "Goo"),
        (215, "Donkey"),
        (218, "Gruel"),
        (216, "Ricky"),
        (217, "Drew"),
        (219, "Doppio"),
        (220, "Pietro"),
        (221, "Jan"),
        (222, "Marco"),
        (223, "Niko"),
        (224, "Danny"),
        (225, "Dominic"),
        (226, "Bosso"),
        (227, "Georgio"),
        (228, "Luka"),
        (229, "Sonny"),
        (230, "Giovanni"),
        (231, "Polpo"),
        (232, "JJ"),
        (247, "Galvados"),
        (238, "Valkyrie"),
    };

    // personajes que no están en el libro
    static readonly Dictionary<int, string> Otros = new()
    {
        { 86, "Rey Jiorus" },
        { 87, "Reina Sarasenia" },
        { 88, "Belflower" },
        { 104, "Toma" },
        { 105, "Torenia" },
        { 108, "Jorn" },
        { 177, "Zane" },
        { 187, "Nogueira" },
        { 239, "Lezard Valeth" },
        { 241, "Ethereal Queen" },
        { 262, "Cross Ward" },
    };

    public static void Poner(Disco d, List<Entrada> L)
    {
        var tabla = Tabla.Leer(d);
        if (tabla == null)
            return;
        var pagina = new Dictionary<int, int>();
        for (int k = 0; k < Libro.Length; k++)
            pagina[Libro[k].persona] = k + 1;

        var cuenta = new Dictionary<int, int>();
        foreach (var e in L.Where(e => e.Clase is "Personaje" or "Criatura").OrderBy(e => e.Sector))
        {
            // los modelos sueltos se ubican por sector; los de los grupos traen el número en su identificador
            bool suelto = e.Id >= 0x80000000u;
            int p = suelto ? tabla.Persona(e.Sector) : (int)(e.Id & 0xffff);
            string nombre;
            if (pagina.TryGetValue(p, out int pag))
            {
                nombre = Libro[pag - 1].nombre;
                e.Pagina = pag;
            }
            else if (!Otros.TryGetValue(p, out nombre))
                continue;

            int n = suelto ? cuenta[p] = cuenta.GetValueOrDefault(p) + 1 : 1;
            // Jack, Ganz y Ridley tienen muchos trajes: se distinguen mejor por su nombre interno
            if (p <= 3)
                nombre += " " + e.Interno;
            else if (n > 1)
                nombre += " " + n;
            e.Nombre = nombre;
        }
    }
}
