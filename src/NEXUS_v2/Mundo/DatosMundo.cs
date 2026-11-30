using NexusV2.Entidades;

namespace NexusV2.Mundo;

// ============================================================
//  DATOS DE CADA MUNDO: nombre, colores, enemigos, diálogos y
//  el PLANO del mapa escrito como texto (una fila por línea).
//
//  Símbolos del plano:
//   #  pared                .  suelo              ,  decoración
//   T  obstáculo (columna, cristal, hongo, roca)  ~  agua o vacío
//   ^  trampa (hace daño)   S  inicio del jugador
//   C  cofre                K  cofre con la LLAVE DEL SELLO
//   D  puerta sellada       B  jefe               N  IRIS (guía)
//   e  enemigo principal    f  enemigo secundario
//   g  gema                 h  corazón            p  poción
// ============================================================
public class DatosMundo
{
    public int Indice;
    public string Nombre;
    public string Descripcion;
    public int Peligro;                 // 1 a 4 (se muestra con diamantes)

    public string NombreJefe;           // "EL REY OLVIDADO" (para el cartel)
    public string JefeCorto;            // "el Rey Olvidado" (para el objetivo)
    public TipoEnemigo TipoJefe;
    public Color ColorJefe;

    public TipoEnemigo TipoPrincipal;
    public string NombrePrincipal;
    public Color ColorPrincipal;
    public TipoEnemigo TipoSecundario;
    public string NombreSecundario;
    public Color ColorSecundario;

    // Colores del mapa
    public Color ColorSuelo, ColorSuelo2, ColorPared, ColorParedFrente, ColorLiquido, Acento, ColorLuz;
    public int Oscuridad;               // 0 = sin oscuridad, 255 = negro total
    public bool TieneLuces;             // los obstáculos brillan (cristales, hongos)

    public string[] Dialogo;
    public string[] Plano;

    public static readonly DatosMundo[] Todos = Crear();

    private static DatosMundo[] Crear()
    {
        DatosMundo reino = new DatosMundo
        {
            Indice = 0,
            Nombre = "Reino olvidado",
            Descripcion = "Ruinas, castillos y secretos.",
            Peligro = 1,
            NombreJefe = "EL REY OLVIDADO",
            JefeCorto = "el Rey Olvidado",
            TipoJefe = TipoEnemigo.Espectro,
            ColorJefe = Color.FromArgb(150, 200, 255),
            TipoPrincipal = TipoEnemigo.Espectro,
            NombrePrincipal = "Espectro errante",
            ColorPrincipal = Color.FromArgb(170, 205, 255),
            TipoSecundario = TipoEnemigo.Golem,
            NombreSecundario = "Guardia de piedra",
            ColorSecundario = Color.FromArgb(120, 130, 170),
            ColorSuelo = Color.FromArgb(64, 68, 96),
            ColorSuelo2 = Color.FromArgb(52, 56, 82),
            ColorPared = Color.FromArgb(22, 22, 40),
            ColorParedFrente = Color.FromArgb(50, 52, 78),
            ColorLiquido = Color.FromArgb(40, 90, 170),
            Acento = Color.FromArgb(120, 175, 255),
            ColorLuz = Color.FromArgb(130, 180, 255),
            Oscuridad = 95,
            TieneLuces = false,
            Dialogo = new[]
            {
                "¡Por fin despiertas, {nombre}! Soy IRIS, el espíritu guardián del Nexus.",
                "El Nexus se rompió en cuatro fragmentos. Uno de ellos está aquí, en el Reino olvidado.",
                "Muévete con W A S D o las flechas. Golpea con ESPACIO o con clic izquierdo.",
                "Lanza orbes de luz con K o clic derecho (gastan maná). Esquiva rápido con SHIFT.",
                "El fragmento está tras una puerta sellada. Busca el cofre con la Llave del Sello y ábrelo con E."
            },
            Plano = new[]
            {
                "########################################",
                "#,.......,###,.....g..f....###.......e,#",
                "#.....N,..###..T..,^g......###.,.....C,#",
                "#,.S..,........,.....e...,.###.....T...#",
                "#..........g..........,...,.,..g^f.....#",
                "#.........###..T.......h,.....g..,.,...#",
                "#......g^.###...........T,.###..T......#",
                "#..,,.....###.........,.,..###p.,......#",
                "####..#######,g..........g.###,.h..,...#",
                "####..############..##########.........#",
                "####g.############..#############,e#####",
                "#...g......##............########..#####",
                "#....p.....##.T...,gg..Ce########DD#####",
                "#.....e....##......,ee...###,..........#",
                "#.......g........~~~~....###e..........#",
                "#h.g..........,..~~~~....###.....T.....#",
                "#.e........##..,.~~~~^...###........,..#",
                "#.C..,.....##.....g,.....###...T....eT.#",
                "#....^.....##.,T.,e......###...........#",
                "#####..######.........g..###..T..B.....#",
                "#####..#######..############.......,...#",
                "#,.,.f..^....#..############.......,.T.#",
                "#.......,....,..############...........#",
                "#..T......K.....############..,..T.....#",
                "#............###############...,.......#",
                "########################################"
            }
        };

        DatosMundo cueva = new DatosMundo
        {
            Indice = 1,
            Nombre = "Cueva cristalina",
            Descripcion = "Cristales luminosos y caminos ocultos.",
            Peligro = 2,
            NombreJefe = "EL COLOSO DE CUARZO",
            JefeCorto = "el Coloso de Cuarzo",
            TipoJefe = TipoEnemigo.Golem,
            ColorJefe = Color.FromArgb(170, 120, 255),
            TipoPrincipal = TipoEnemigo.Golem,
            NombrePrincipal = "Gólem de cristal",
            ColorPrincipal = Color.FromArgb(130, 150, 255),
            TipoSecundario = TipoEnemigo.Espectro,
            NombreSecundario = "Eco de cristal",
            ColorSecundario = Color.FromArgb(120, 235, 255),
            ColorSuelo = Color.FromArgb(36, 42, 82),
            ColorSuelo2 = Color.FromArgb(28, 32, 68),
            ColorPared = Color.FromArgb(12, 12, 34),
            ColorParedFrente = Color.FromArgb(38, 36, 84),
            ColorLiquido = Color.FromArgb(40, 190, 230),
            Acento = Color.FromArgb(150, 110, 255),
            ColorLuz = Color.FromArgb(140, 200, 255),
            Oscuridad = 175,
            TieneLuces = true,
            Dialogo = new[]
            {
                "La Cueva cristalina... sus cristales guardan ecos de una luz muy antigua.",
                "Aquí todo está muy oscuro: confía en tu linterna y en el brillo de los cristales.",
                "Los gólems son lentos pero resistentes. Golpea y aléjate con SHIFT.",
                "La Llave del Sello está en algún cofre. El Coloso de Cuarzo protege el fragmento."
            },
            Plano = new[]
            {
                "########################################",
                "#......,..,.################..,........#",
                "#,C..T...,.e##...,......,###.........e.#",
                "#...,...........,......C,###......e.T..#",
                "#.Tge.,.....g.,.T........###...........#",
                "#h.g........##.....,.....###...,.......#",
                "#......,....##...T,g....,###.T...B.,T..#",
                "###..#########....,,gT...###.,........,#",
                "###.,#########..g......e.###.T.T.......#",
                "#.e.....f#####........,g.###...........#",
                "#........#####.e.......,h###..,........#",
                "#.~~.....##########..#######...........#",
                "#.~~...f.......####,.#######...........#",
                "#..............####e.###########DD######",
                "#,.,.....####....,........######g.######",
                "#.....,..####..T...,......######..######",
                "####..#######g.......,.,..######..######",
                "####..#######.g.~~~~,....e##g...e...h..#",
                "##......,..##...~~~~......##.,...,..T..#",
                "##..,g...,.##...~~~~,.....,............#",
                "##..T...N..............g...,....T.,....#",
                "##..........p..g......,.,.##g....e..,.g#",
                "##...S.....##......,.T.gC.##...T,T.,K,.#",
                "##.....T...##...f.g.......##.....e.....#",
                "##.........#################....p......#",
                "########################################"
            }
        };

        DatosMundo bosque = new DatosMundo
        {
            Indice = 2,
            Nombre = "Bosque encantado",
            Descripcion = "Criaturas y naturaleza mágica.",
            Peligro = 3,
            NombreJefe = "LA REINA MICELIA",
            JefeCorto = "la Reina Micelia",
            TipoJefe = TipoEnemigo.Hongo,
            ColorJefe = Color.FromArgb(200, 100, 255),
            TipoPrincipal = TipoEnemigo.Hongo,
            NombrePrincipal = "Hongo saltarín",
            ColorPrincipal = Color.FromArgb(180, 90, 240),
            TipoSecundario = TipoEnemigo.Espectro,
            NombreSecundario = "Espíritu del bosque",
            ColorSecundario = Color.FromArgb(140, 255, 200),
            ColorSuelo = Color.FromArgb(32, 72, 74),
            ColorSuelo2 = Color.FromArgb(26, 60, 64),
            ColorPared = Color.FromArgb(8, 28, 32),
            ColorParedFrente = Color.FromArgb(20, 58, 56),
            ColorLiquido = Color.FromArgb(40, 140, 170),
            Acento = Color.FromArgb(190, 110, 255),
            ColorLuz = Color.FromArgb(190, 120, 255),
            Oscuridad = 120,
            TieneLuces = true,
            Dialogo = new[]
            {
                "El Bosque encantado. Las criaturas de aquí saltan... ¡y muerden!",
                "Usa tus orbes de luz (K o clic derecho) para atacar desde lejos.",
                "Si tu vida baja, bebe una poción con Q. La Reina Micelia custodia el fragmento."
            },
            Plano = new[]
            {
                "########################################",
                "#..e,.h......###.....,...###.,.........#",
                "#.K,T.T.,.g..###.fT......,D...........,#",
                "#.....,.T...e###..,.......D......T.T...#",
                "#.g......g..,###..g......###...........#",
                "#..........ge....##..#######.....B.....#",
                "#.....f...Te...,.##..#######...,......,#",
                "#.g,......,..###,.....,..###.e....T....#",
                "#f.T,......Te###....T..C.###.T.........#",
                "#..p..,g.,...###,...g....###........,..#",
                "#....,,.T,...###....~~...###e,.........#",
                "#...g...p....###,..,~~...###############",
                "#####..#########.....e..,###############",
                "#####..#########..,......###############",
                "#####,.#########.g.......###....e.,....#",
                "#,......g...#######..#######.T,...e....#",
                "#e..,......g#######.,#######........h..#",
                "#..,...,.gT.#######..#######.....gg.,,.#",
                "#...~~~,....###...........##...~~~~,...#",
                "#,..~~~....f###,.N.............~~~~...,#",
                "#gh,~~~,..T........,..,......,.~~~~,.T.#",
                "#................,........##..,........#",
                "#.........e.###..T,.S....,##...T....,..#",
                "#.C.....T...###......,T..,##.T.,...h.C,#",
                "#..g...,....###.......,..,##..,.,..,..g#",
                "########################################"
            }
        };

        DatosMundo abismo = new DatosMundo
        {
            Indice = 3,
            Nombre = "El abismo",
            Descripcion = "Un mundo oscuro lleno de desafíos.",
            Peligro = 4,
            NombreJefe = "EL DEVORADOR DEL VACÍO",
            JefeCorto = "el Devorador del Vacío",
            TipoJefe = TipoEnemigo.Sombra,
            ColorJefe = Color.FromArgb(90, 230, 240),
            TipoPrincipal = TipoEnemigo.Sombra,
            NombrePrincipal = "Sombra del vacío",
            ColorPrincipal = Color.FromArgb(90, 220, 240),
            TipoSecundario = TipoEnemigo.Espectro,
            NombreSecundario = "Alma perdida",
            ColorSecundario = Color.FromArgb(200, 170, 255),
            ColorSuelo = Color.FromArgb(48, 54, 64),
            ColorSuelo2 = Color.FromArgb(38, 43, 53),
            ColorPared = Color.FromArgb(3, 5, 10),
            ColorParedFrente = Color.FromArgb(18, 26, 34),
            ColorLiquido = Color.FromArgb(4, 8, 16),
            Acento = Color.FromArgb(90, 230, 240),
            ColorLuz = Color.FromArgb(90, 230, 240),
            Oscuridad = 200,
            TieneLuces = false,
            Dialogo = new[]
            {
                "El Abismo. Aquí nació la oscuridad que rompió el Nexus.",
                "Cuidado con las grietas rojas del suelo: te hacen daño si las pisas.",
                "Derrota al Devorador del Vacío y el Nexus volverá a brillar. ¡Confío en ti, {nombre}!"
            },
            Plano = new[]
            {
                "########################################",
                "#.....g,.####e..,...e.p####............#",
                "#.....g..####......e.C.####........e...#",
                "#..S.........,...^.....####............#",
                "#.....N..g.,...........####...T........#",
                "#......,,####..e....e,.####............#",
                "#.g......####,.T..f....####..........T.#",
                "####..#######.,........####...T...e....#",
                "####..#######.^........####............#",
                "####..###########..########............#",
                "#...,.....#######..########..T....T....#",
                "#...^.....#######..########.........,..#",
                "#...,,h.,.####.,.,....p.###......B.....#",
                "#,........g....f,.,..,..###....T.......#",
                "#.............f..~~~....###..T....,....#",
                "#.Ce.^f..,####.p.~~~.g.g.,D.......T....#",
                "#.eeg.....####.,,~~~.,.h,,D............#",
                "####.f########..g.....g.###....T.......#",
                "####,^########..,....,..###.....,..T...#",
                "####g,#####################......,.....#",
                "#.ge..,...hg.##############............#",
                "#.T..g.h~~.Cg####.^.e,....#..T.....T.T.#",
                "#....g,.~~,.,....^....,...#..........,.#",
                "#^.^,T......^.......,,g.eK#............#",
                "#.g..........####..,......#........,...#",
                "########################################"
            }
        };

        return new DatosMundo[] { reino, cueva, bosque, abismo };
    }
}
