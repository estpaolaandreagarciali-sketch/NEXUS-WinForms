using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace NexusV2.Mundo;

// ============================================================
//  MAPA: convierte el plano de texto en una MATRIZ de casillas,
//  revisa choques con paredes y pinta el fondo del mundo.
//
//  El fondo se pinta UNA vez en un Bitmap grande; en cada cuadro
//  solo se copia la parte que ve la cámara (es mucho más rápido).
// ============================================================
public class Mapa
{
    public const int Tam = 48; // tamaño de cada casilla en píxeles

    public readonly int Columnas;
    public readonly int Filas;
    public readonly DatosMundo Datos;
    public readonly bool[,] Explorado;   // niebla del minimapa
    public Bitmap Fondo { get; private set; }
    public bool MiniMapaCambio = true;

    private readonly char[,] celdas;

    // Puntos especiales leídos del plano
    public PointF Inicio, PosicionNPC, PosicionJefe;
    public readonly List<PointF> EnemigosPrincipales = new List<PointF>();
    public readonly List<PointF> EnemigosSecundarios = new List<PointF>();
    public readonly List<PointF> Gemas = new List<PointF>();
    public readonly List<PointF> Corazones = new List<PointF>();
    public readonly List<PointF> Pociones = new List<PointF>();
    public readonly List<PointF> Luces = new List<PointF>();

    public float AnchoPx { get { return Columnas * Tam; } }
    public float AltoPx { get { return Filas * Tam; } }

    public Mapa(DatosMundo datos)
    {
        Datos = datos;
        Filas = datos.Plano.Length;
        Columnas = datos.Plano[0].Length;
        celdas = new char[Columnas, Filas];
        Explorado = new bool[Columnas, Filas];

        // Ciclos anidados: recorremos el plano fila por fila.
        for (int f = 0; f < Filas; f++)
        {
            for (int c = 0; c < Columnas; c++)
            {
                char simbolo = datos.Plano[f][c];
                PointF centro = Centro(c, f);

                // Los símbolos de personajes y objetos se guardan aparte
                // y en el mapa queda suelo normal.
                switch (simbolo)
                {
                    case 'S': Inicio = centro; simbolo = '.'; break;
                    case 'N': PosicionNPC = centro; simbolo = '.'; break;
                    case 'B': PosicionJefe = centro; simbolo = '.'; break;
                    case 'e': EnemigosPrincipales.Add(centro); simbolo = '.'; break;
                    case 'f': EnemigosSecundarios.Add(centro); simbolo = '.'; break;
                    case 'g': Gemas.Add(centro); simbolo = '.'; break;
                    case 'h': Corazones.Add(centro); simbolo = '.'; break;
                    case 'p': Pociones.Add(centro); simbolo = '.'; break;
                    case 'T': if (datos.TieneLuces) Luces.Add(centro); break;
                }
                celdas[c, f] = simbolo;
            }
        }

        PintarFondo();
    }

    // ---------------- CONSULTAS ----------------
    public static PointF Centro(int columna, int fila)
    {
        return new PointF(columna * Tam + Tam / 2f, fila * Tam + Tam / 2f);
    }

    public char Celda(int columna, int fila)
    {
        if (columna < 0 || fila < 0 || columna >= Columnas || fila >= Filas) return '#';
        return celdas[columna, fila];
    }

    public char CeldaEn(float x, float y)
    {
        return Celda((int)MathF.Floor(x / Tam), (int)MathF.Floor(y / Tam));
    }

    // ¿Esta casilla impide caminar?
    public static bool BloqueaCaminar(char s)
    {
        return s == '#' || s == 'T' || s == '~' || s == 'D' || s == 'C' || s == 'K' || s == 'c';
    }

    // ¿Esta casilla detiene un proyectil? (el agua no lo detiene)
    public static bool BloqueaDisparo(char s)
    {
        return s == '#' || s == 'T' || s == 'D' || s == 'C' || s == 'K' || s == 'c';
    }

    // Revisa las 4 esquinas del cuadrado que rodea al personaje.
    public bool Choca(float x, float y, float radio)
    {
        return BloqueaCaminar(CeldaEn(x - radio, y - radio))
            || BloqueaCaminar(CeldaEn(x + radio, y - radio))
            || BloqueaCaminar(CeldaEn(x - radio, y + radio))
            || BloqueaCaminar(CeldaEn(x + radio, y + radio));
    }

    // Mueve un personaje sin atravesar paredes.
    // Se mueve en pasitos de 6 px y por separado en X y en Y,
    // así puede "deslizarse" pegado a una pared.
    public void Mover(ref float x, ref float y, float dx, float dy, float radio)
    {
        int pasos = (int)MathF.Ceiling(MathF.Max(MathF.Abs(dx), MathF.Abs(dy)) / 6f);
        if (pasos < 1) pasos = 1;
        float pasoX = dx / pasos;
        float pasoY = dy / pasos;

        for (int i = 0; i < pasos; i++)
        {
            if (!Choca(x + pasoX, y, radio)) x += pasoX;
            if (!Choca(x, y + pasoY, radio)) y += pasoY;
        }
    }

    // Marca como exploradas las casillas cercanas (para el minimapa).
    public void Explorar(float x, float y, int radio)
    {
        int cc = (int)(x / Tam);
        int ff = (int)(y / Tam);
        for (int f = ff - radio; f <= ff + radio; f++)
        {
            for (int c = cc - radio; c <= cc + radio; c++)
            {
                if (c < 0 || f < 0 || c >= Columnas || f >= Filas) continue;
                if ((c - cc) * (c - cc) + (f - ff) * (f - ff) > radio * radio) continue;
                if (!Explorado[c, f])
                {
                    Explorado[c, f] = true;
                    MiniMapaCambio = true;
                }
            }
        }
    }

    // Cambia una casilla (abrir cofre, abrir puerta) y la vuelve a pintar.
    public void Cambiar(int columna, int fila, char nuevo)
    {
        celdas[columna, fila] = nuevo;
        using Graphics g = Graphics.FromImage(Fondo);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        PintarCelda(g, columna, fila);
        MiniMapaCambio = true;
    }

    // ============================================================
    //  MINIMAPA: un cuadrito de color por casilla explorada.
    // ============================================================
    public Bitmap CrearMiniMapa(int tam)
    {
        Bitmap bmp = new Bitmap(Columnas * tam, Filas * tam, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.FromArgb(170, 4, 2, 12));
        using SolidBrush pincel = new SolidBrush(Color.White);

        Color suelo = Graficos.Dibujo.Mezclar(Datos.ColorSuelo, Color.White, 0.3f);
        Color pared = Graficos.Dibujo.Mezclar(Datos.ColorParedFrente, Color.Black, 0.3f);

        for (int f = 0; f < Filas; f++)
        {
            for (int c = 0; c < Columnas; c++)
            {
                if (!Explorado[c, f]) continue;
                switch (celdas[c, f])
                {
                    case '#': pincel.Color = pared; break;
                    case '~': pincel.Color = Graficos.Dibujo.Mezclar(Datos.ColorLiquido, Color.White, 0.15f); break;
                    case 'T': pincel.Color = Graficos.Dibujo.Mezclar(suelo, Color.Black, 0.45f); break;
                    case 'C':
                    case 'K': pincel.Color = Color.FromArgb(255, 214, 120); break;
                    case 'c': pincel.Color = Color.FromArgb(130, 110, 80); break;
                    case 'D': pincel.Color = Color.FromArgb(255, 70, 90); break;
                    case 'd': pincel.Color = Datos.Acento; break;
                    case '^': pincel.Color = Color.FromArgb(150, 40, 60); break;
                    default: pincel.Color = suelo; break;
                }
                g.FillRectangle(pincel, c * tam, f * tam, tam, tam);
            }
        }
        return bmp;
    }

    // ============================================================
    //  PINTAR EL FONDO DEL MUNDO
    // ============================================================
    private void PintarFondo()
    {
        Fondo = new Bitmap(Columnas * Tam, Filas * Tam, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(Fondo);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Datos.ColorPared);

        for (int f = 0; f < Filas; f++)
        {
            for (int c = 0; c < Columnas; c++)
            {
                PintarCelda(g, c, f);
            }
        }
    }

    private void PintarCelda(Graphics g, int c, int f)
    {
        // Mismo "azar" siempre para la misma casilla: el mapa no cambia al repintar.
        Random r = new Random(c * 131 + f * 71 + Datos.Indice * 997);
        char s = celdas[c, f];
        RectangleF rect = new RectangleF(c * Tam, f * Tam, Tam, Tam);

        if (s == '#')
        {
            PintarPared(g, rect, c, f, r);
            return;
        }

        PintarSuelo(g, rect, c, f, r);
        switch (s)
        {
            case ',': PintarDecoracion(g, rect, r); break;
            case '~': PintarLiquido(g, rect, r); break;
            case 'T': PintarObstaculo(g, rect, r); break;
            case '^': PintarTrampa(g, rect); break;
            case 'C':
            case 'K': PintarCofre(g, rect, false, s == 'K'); break;
            case 'c': PintarCofre(g, rect, true, false); break;
            case 'D': PintarPuerta(g, rect); break;
            case 'd': PintarPuertaAbierta(g, rect); break;
        }
    }

    private void PintarPared(Graphics g, RectangleF rect, int c, int f, Random r)
    {
        using SolidBrush pincel = new SolidBrush(Datos.ColorPared);
        g.FillRectangle(pincel, rect);

        if (Datos.Indice == 3)
        {
            // En el Abismo las "paredes" son vacío con estrellas.
            for (int i = 0; i < 3; i++)
            {
                pincel.Color = Color.FromArgb(r.Next(60, 200), 160, 230, 255);
                g.FillEllipse(pincel, rect.X + r.Next(44), rect.Y + r.Next(44), 2, 2);
            }
            return;
        }

        // Puntos de textura arriba
        pincel.Color = Graficos.Dibujo.Mezclar(Datos.ColorPared, Color.White, 0.06f);
        for (int i = 0; i < 4; i++)
        {
            g.FillRectangle(pincel, rect.X + r.Next(44), rect.Y + r.Next(30), 3, 3);
        }

        // Si abajo hay suelo, se ve la "cara" del muro (efecto 3D).
        if (!EsParedSinCara(c, f + 1))
        {
            RectangleF cara = new RectangleF(rect.X, rect.Bottom - 18, Tam, 18);
            using (LinearGradientBrush degradado = new LinearGradientBrush(cara,
                       Graficos.Dibujo.Mezclar(Datos.ColorParedFrente, Color.White, 0.12f), Datos.ColorParedFrente, 90f))
            {
                g.FillRectangle(degradado, cara);
            }
            using Pen linea = new Pen(Graficos.Dibujo.Mezclar(Datos.ColorParedFrente, Color.Black, 0.4f), 1.5f);
            if (Datos.Indice == 0)
            {
                // Ladrillos en el Reino
                g.DrawLine(linea, cara.X, cara.Y + 9, cara.Right, cara.Y + 9);
                float corrido = (c % 2 == 0) ? 0 : 12;
                g.DrawLine(linea, cara.X + 12 + corrido, cara.Y, cara.X + 12 + corrido, cara.Y + 9);
                g.DrawLine(linea, cara.X + 36 - corrido, cara.Y + 9, cara.X + 36 - corrido, cara.Bottom);
            }
            else
            {
                g.DrawLine(linea, cara.X + r.Next(10, 40), cara.Y + 3, cara.X + r.Next(10, 40), cara.Bottom - 2);
            }
            using Pen borde = new Pen(Graficos.Dibujo.ConAlfa(Datos.Acento, 90), 1.5f);
            g.DrawLine(borde, cara.X, cara.Y, cara.Right, cara.Y);
        }
    }

    private bool EsParedSinCara(int c, int f)
    {
        return Celda(c, f) == '#';
    }

    private void PintarSuelo(Graphics g, RectangleF rect, int c, int f, Random r)
    {
        Color baseColor = Graficos.Dibujo.Mezclar(Datos.ColorSuelo, Datos.ColorSuelo2, (float)r.NextDouble());
        using SolidBrush pincel = new SolidBrush(baseColor);
        g.FillRectangle(pincel, rect);

        switch (Datos.Indice)
        {
            case 0: // baldosas de piedra
                using (Pen junta = new Pen(Graficos.Dibujo.Mezclar(baseColor, Color.Black, 0.3f), 1.5f))
                {
                    g.DrawRectangle(junta, rect.X + 1, rect.Y + 1, Tam - 2, Tam - 2);
                    if (r.Next(4) == 0) g.DrawLine(junta, rect.X + r.Next(10, 30), rect.Y + 6, rect.X + r.Next(14, 40), rect.Y + 30);
                }
                break;
            case 1: // puntitos de cristal
                pincel.Color = Color.FromArgb(60, 140, 200, 255);
                for (int i = 0; i < 4; i++) g.FillEllipse(pincel, rect.X + r.Next(44), rect.Y + r.Next(44), 3, 3);
                break;
            case 2: // pasto
                using (Pen pasto = new Pen(Graficos.Dibujo.Mezclar(baseColor, Color.FromArgb(90, 200, 150), 0.35f), 1.5f))
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float x = rect.X + r.Next(4, 44);
                        float y = rect.Y + r.Next(10, 46);
                        g.DrawLine(pasto, x, y, x + r.Next(-3, 4), y - 6);
                    }
                }
                break;
            default: // roca agrietada del abismo
                using (Pen grieta = new Pen(Graficos.Dibujo.Mezclar(baseColor, Color.Black, 0.35f), 1.2f))
                {
                    g.DrawLine(grieta, rect.X + r.Next(48), rect.Y + r.Next(48), rect.X + r.Next(48), rect.Y + r.Next(48));
                }
                break;
        }

        // Sombra suave junto a las paredes de arriba y de la izquierda
        using SolidBrush sombra = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
        if (Celda(c, f - 1) == '#') g.FillRectangle(sombra, rect.X, rect.Y, Tam, 8);
        if (Celda(c - 1, f) == '#') g.FillRectangle(sombra, rect.X, rect.Y, 6, Tam);

        // En el Abismo, el borde de la roca brilla en cian sobre el vacío
        if (Datos.Indice == 3)
        {
            using Pen brillo = new Pen(Color.FromArgb(150, 90, 230, 240), 2f);
            if (Celda(c, f - 1) == '#') g.DrawLine(brillo, rect.X, rect.Y + 1, rect.Right, rect.Y + 1);
            if (Celda(c, f + 1) == '#') g.DrawLine(brillo, rect.X, rect.Bottom - 1, rect.Right, rect.Bottom - 1);
            if (Celda(c - 1, f) == '#') g.DrawLine(brillo, rect.X + 1, rect.Y, rect.X + 1, rect.Bottom);
            if (Celda(c + 1, f) == '#') g.DrawLine(brillo, rect.Right - 1, rect.Y, rect.Right - 1, rect.Bottom);
        }
    }

    private void PintarDecoracion(Graphics g, RectangleF rect, Random r)
    {
        using SolidBrush pincel = new SolidBrush(Color.White);
        for (int i = 0; i < 3; i++)
        {
            float x = rect.X + 8 + r.Next(30);
            float y = rect.Y + 8 + r.Next(30);
            switch (Datos.Indice)
            {
                case 0: // piedritas
                    pincel.Color = Color.FromArgb(90, 96, 128);
                    g.FillEllipse(pincel, x, y, 5 + r.Next(5), 4 + r.Next(3));
                    break;
                case 1: // cristalitos
                    pincel.Color = (i % 2 == 0) ? Color.FromArgb(200, 120, 230, 255) : Color.FromArgb(200, 170, 120, 255);
                    PointF[] cristal = { new PointF(x, y + 8), new PointF(x + 3, y - 4), new PointF(x + 6, y + 8) };
                    g.FillPolygon(pincel, cristal);
                    break;
                case 2: // flores
                    pincel.Color = (i % 2 == 0) ? Color.FromArgb(230, 150, 255) : Color.FromArgb(150, 240, 255);
                    g.FillEllipse(pincel, x, y, 5, 5);
                    pincel.Color = Color.FromArgb(255, 240, 160);
                    g.FillEllipse(pincel, x + 1.5f, y + 1.5f, 2, 2);
                    break;
                default: // grietas con luz
                    using (Pen luz = new Pen(Color.FromArgb(160, 90, 230, 240), 1.5f))
                    {
                        g.DrawLine(luz, x, y, x + r.Next(-10, 10), y + r.Next(-10, 10));
                    }
                    break;
            }
        }
    }

    private void PintarLiquido(Graphics g, RectangleF rect, Random r)
    {
        if (Datos.Indice == 3)
        {
            using SolidBrush vacio = new SolidBrush(Datos.ColorLiquido);
            g.FillRectangle(vacio, rect);
            vacio.Color = Color.FromArgb(160, 160, 230, 255);
            for (int i = 0; i < 3; i++) g.FillEllipse(vacio, rect.X + r.Next(44), rect.Y + r.Next(44), 2, 2);
            return;
        }
        using (LinearGradientBrush agua = new LinearGradientBrush(rect, Graficos.Dibujo.Mezclar(Datos.ColorLiquido, Color.White, 0.15f),
                   Graficos.Dibujo.Mezclar(Datos.ColorLiquido, Color.Black, 0.3f), 90f))
        {
            g.FillRectangle(agua, rect);
        }
        using Pen onda = new Pen(Color.FromArgb(90, 255, 255, 255), 1.5f);
        float y = rect.Y + 12 + r.Next(20);
        g.DrawArc(onda, rect.X + 6, y, 16, 6, 200, 140);
        g.DrawArc(onda, rect.X + 24, y + 10, 16, 6, 200, 140);
    }

    private void PintarObstaculo(Graphics g, RectangleF rect, Random r)
    {
        float cx = rect.X + Tam / 2f;
        float abajo = rect.Bottom - 4;
        using (SolidBrush sombra = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
        {
            g.FillEllipse(sombra, cx - 18, abajo - 8, 36, 12);
        }

        switch (Datos.Indice)
        {
            case 0: // columna de piedra
                {
                    RectangleF fuste = new RectangleF(cx - 11, rect.Y - 6, 22, Tam - 2);
                    using (LinearGradientBrush piedra = new LinearGradientBrush(fuste, Color.FromArgb(120, 126, 160), Color.FromArgb(52, 56, 84), 0f))
                    {
                        g.FillRectangle(piedra, fuste);
                    }
                    using SolidBrush capitel = new SolidBrush(Color.FromArgb(140, 146, 180));
                    g.FillRectangle(capitel, cx - 15, rect.Y - 10, 30, 7);
                    g.FillRectangle(capitel, cx - 15, abajo - 8, 30, 6);
                    using Pen grieta = new Pen(Color.FromArgb(60, 64, 92), 1.5f);
                    g.DrawLine(grieta, cx - 3, rect.Y + 4, cx + 4, rect.Y + 20);
                    break;
                }
            case 1: // racimo de cristales
                {
                    Color[] colores = { Color.FromArgb(130, 220, 255), Color.FromArgb(170, 120, 255), Color.FromArgb(110, 160, 255) };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = cx - 12 + i * 12;
                        float alto = 22 + r.Next(18);
                        PointF[] cristal =
                        {
                            new PointF(x - 7, abajo), new PointF(x - 6, abajo - alto * 0.7f), new PointF(x, abajo - alto),
                            new PointF(x + 6, abajo - alto * 0.7f), new PointF(x + 7, abajo)
                        };
                        Color color = colores[(i + r.Next(3)) % 3];
                        using LinearGradientBrush pincel = new LinearGradientBrush(new PointF(x, abajo - alto), new PointF(x, abajo),
                            Graficos.Dibujo.Mezclar(color, Color.White, 0.5f), Graficos.Dibujo.Mezclar(color, Color.Black, 0.3f));
                        g.FillPolygon(pincel, cristal);
                        using Pen faceta = new Pen(Color.FromArgb(120, 255, 255, 255), 1f);
                        g.DrawLine(faceta, x, abajo - alto, x, abajo);
                    }
                    break;
                }
            case 2: // hongo grande
                {
                    using (SolidBrush tallo = new SolidBrush(Color.FromArgb(220, 210, 235)))
                    {
                        g.FillRectangle(tallo, cx - 6, abajo - 24, 12, 24);
                    }
                    RectangleF sombrero = new RectangleF(cx - 22, abajo - 44, 44, 44);
                    using (LinearGradientBrush pincel = new LinearGradientBrush(sombrero, Color.FromArgb(190, 110, 255), Color.FromArgb(70, 24, 130), 90f))
                    {
                        g.FillPie(pincel, sombrero.X, sombrero.Y, sombrero.Width, sombrero.Height, 180, 180);
                    }
                    using SolidBrush punto = new SolidBrush(Color.FromArgb(220, 180, 255, 250));
                    g.FillEllipse(punto, cx - 12, abajo - 36, 6, 5);
                    g.FillEllipse(punto, cx + 4, abajo - 39, 7, 5);
                    g.FillEllipse(punto, cx + 12, abajo - 30, 4, 4);
                    break;
                }
            default: // pilar de roca con runa
                {
                    PointF[] roca =
                    {
                        new PointF(cx - 16, abajo), new PointF(cx - 13, rect.Y + 2), new PointF(cx - 2, rect.Y - 8),
                        new PointF(cx + 12, rect.Y + 1), new PointF(cx + 16, abajo)
                    };
                    using (LinearGradientBrush pincel = new LinearGradientBrush(new PointF(cx - 16, 0), new PointF(cx + 16, 0),
                               Color.FromArgb(70, 80, 96), Color.FromArgb(24, 28, 36)))
                    {
                        g.FillPolygon(pincel, roca);
                    }
                    using Pen runa = new Pen(Color.FromArgb(220, 90, 230, 240), 2f);
                    g.DrawLine(runa, cx - 4, rect.Y + 10, cx + 4, rect.Y + 22);
                    g.DrawLine(runa, cx + 4, rect.Y + 10, cx - 4, rect.Y + 22);
                    break;
                }
        }
    }

    private void PintarTrampa(Graphics g, RectangleF rect)
    {
        if (Datos.Indice == 3)
        {
            // grieta roja del vacío
            using SolidBrush fondo = new SolidBrush(Color.FromArgb(40, 8, 18));
            g.FillEllipse(fondo, rect.X + 6, rect.Y + 12, Tam - 12, Tam - 24);
            using Pen grieta = new Pen(Color.FromArgb(255, 70, 100), 2.5f);
            g.DrawLines(grieta, new PointF[]
            {
                new PointF(rect.X + 10, rect.Y + 24), new PointF(rect.X + 20, rect.Y + 18),
                new PointF(rect.X + 28, rect.Y + 28), new PointF(rect.X + 38, rect.Y + 22)
            });
            return;
        }
        // pinchos de metal
        using (SolidBrush placa = new SolidBrush(Color.FromArgb(34, 34, 48)))
        {
            g.FillRectangle(placa, rect.X + 5, rect.Y + 5, Tam - 10, Tam - 10);
        }
        using SolidBrush metal = new SolidBrush(Color.FromArgb(190, 196, 220));
        for (int i = 0; i < 3; i++)
        {
            for (int k = 0; k < 3; k++)
            {
                float x = rect.X + 10 + i * 12;
                float y = rect.Y + 12 + k * 12;
                PointF[] pincho = { new PointF(x, y + 8), new PointF(x + 4, y - 2), new PointF(x + 8, y + 8) };
                g.FillPolygon(metal, pincho);
            }
        }
    }

    private void PintarCofre(Graphics g, RectangleF rect, bool abierto, bool especial)
    {
        float x = rect.X + 8, y = rect.Y + 14;
        float ancho = Tam - 16, alto = Tam - 22;
        Color madera = especial ? Color.FromArgb(110, 60, 170) : Color.FromArgb(130, 80, 40);
        Color banda = Color.FromArgb(240, 200, 100);

        using (SolidBrush sombra = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
        {
            g.FillEllipse(sombra, x - 2, y + alto - 4, ancho + 4, 10);
        }
        using SolidBrush pincel = new SolidBrush(madera);
        g.FillRectangle(pincel, x, y + 8, ancho, alto - 8);
        if (abierto)
        {
            pincel.Color = Color.FromArgb(30, 16, 10);
            g.FillRectangle(pincel, x + 3, y + 8, ancho - 6, 6);
            pincel.Color = Graficos.Dibujo.Mezclar(madera, Color.Black, 0.25f);
            g.FillRectangle(pincel, x, y - 6, ancho, 10); // tapa levantada
        }
        else
        {
            pincel.Color = Graficos.Dibujo.Mezclar(madera, Color.White, 0.15f);
            g.FillRectangle(pincel, x, y, ancho, 10);
        }
        using Pen lapiz = new Pen(banda, 2.5f);
        g.DrawRectangle(lapiz, x, y + (abierto ? 8 : 0), ancho, alto - (abierto ? 8 : 0));
        pincel.Color = banda;
        g.FillRectangle(pincel, x + ancho / 2 - 3, y + 7, 6, 8);
        if (especial && !abierto)
        {
            pincel.Color = Color.FromArgb(220, 190, 255);
            g.FillEllipse(pincel, x + ancho / 2 - 4, y + 8, 8, 8);
        }
    }

    private void PintarPuerta(Graphics g, RectangleF rect)
    {
        using (SolidBrush fondo = new SolidBrush(Color.FromArgb(30, 14, 46)))
        {
            g.FillRectangle(fondo, rect);
        }
        using Pen barra = new Pen(Color.FromArgb(150, 110, 255), 4f);
        for (int i = 0; i < 4; i++)
        {
            float x = rect.X + 7 + i * 11;
            g.DrawLine(barra, x, rect.Y + 2, x, rect.Bottom - 2);
        }
        using Pen runa = new Pen(Color.FromArgb(255, 90, 120), 2.5f);
        g.DrawEllipse(runa, rect.X + 12, rect.Y + 12, Tam - 24, Tam - 24);
        g.DrawLine(runa, rect.X + 24, rect.Y + 14, rect.X + 24, rect.Bottom - 14);
    }

    private void PintarPuertaAbierta(Graphics g, RectangleF rect)
    {
        using Pen resto = new Pen(Color.FromArgb(90, 70, 150), 3f);
        g.DrawLine(resto, rect.X + 4, rect.Y + 4, rect.X + 4, rect.Y + 16);
        g.DrawLine(resto, rect.Right - 4, rect.Bottom - 16, rect.Right - 4, rect.Bottom - 4);
        using SolidBrush brillo = new SolidBrush(Graficos.Dibujo.ConAlfa(Datos.Acento, 60));
        g.FillEllipse(brillo, rect.X + 10, rect.Y + 10, Tam - 20, Tam - 20);
    }
}
