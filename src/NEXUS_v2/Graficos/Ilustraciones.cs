using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace NexusV2.Graficos;

// ============================================================
//  ILUSTRACIONES: fondos grandes que se pintan UNA sola vez
//  (al pedirlos por primera vez) y se guardan en memoria.
//  Así el juego no los vuelve a pintar en cada cuadro.
// ============================================================
public static class Ilustraciones
{
    private static Bitmap fondoMenu;
    private static readonly Bitmap[] mundos = new Bitmap[4];

    private static Bitmap NuevoBitmap(int ancho, int alto)
    {
        return new Bitmap(ancho, alto, PixelFormat.Format32bppPArgb);
    }

    private static void Cielo(Graphics g, int ancho, int alto, Color arriba, Color abajo)
    {
        using LinearGradientBrush cielo = new LinearGradientBrush(new Rectangle(0, 0, ancho, alto), arriba, abajo, 90f);
        g.FillRectangle(cielo, 0, 0, ancho, alto);
    }

    private static void Estrellas(Graphics g, Random r, int ancho, int alto, int cantidad)
    {
        using SolidBrush pincel = new SolidBrush(Color.White);
        for (int i = 0; i < cantidad; i++)
        {
            pincel.Color = Color.FromArgb(r.Next(40, 200), 230, 220, 255);
            float tam = (float)r.NextDouble() * 2f + 0.5f;
            g.FillEllipse(pincel, r.Next(ancho), r.Next(alto), tam, tam);
        }
    }

    // Un árbol delgado y oscuro con algunas ramas.
    private static void Arbol(Graphics g, Random r, float x, float suelo, float alto, Color color)
    {
        float grosor = 8 + (float)r.NextDouble() * 16;
        PointF[] tronco =
        {
            new PointF(x - grosor, suelo), new PointF(x - grosor * 0.35f, suelo - alto),
            new PointF(x + grosor * 0.35f, suelo - alto), new PointF(x + grosor, suelo)
        };
        using (SolidBrush pincel = new SolidBrush(color))
        {
            g.FillPolygon(pincel, tronco);
        }
        using Pen rama = new Pen(color, grosor * 0.35f);
        rama.EndCap = LineCap.Round;
        for (int i = 0; i < 4; i++)
        {
            float y = suelo - alto * (0.45f + i * 0.13f);
            float lado = (i % 2 == 0) ? 1 : -1;
            g.DrawLine(rama, x, y, x + lado * (30 + r.Next(50)), y - 30 - r.Next(40));
        }
    }

    // ============================================================
    //  FONDO DEL MENÚ: bosque mágico morado (1280 x 720)
    // ============================================================
    public static Bitmap FondoMenu()
    {
        if (fondoMenu != null) return fondoMenu;

        int ancho = 1280, alto = 720;
        Bitmap bmp = NuevoBitmap(ancho, alto);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Random r = new Random(7);

        Cielo(g, ancho, alto, Color.FromArgb(44, 24, 104), Color.FromArgb(8, 4, 24));
        Dibujo.Resplandor(g, 880, 210, 460, Color.FromArgb(120, 90, 255), 95);
        Dibujo.Resplandor(g, 240, 520, 300, Color.FromArgb(90, 120, 255), 50);
        Estrellas(g, r, ancho, 460, 170);

        // Tres capas de árboles: las de atrás son más claras (efecto de profundidad).
        for (int capa = 0; capa < 3; capa++)
        {
            Color color = Dibujo.Mezclar(Color.FromArgb(56, 36, 124), Color.FromArgb(12, 6, 30), capa / 2f);
            float suelo = 560 + capa * 50;
            for (int i = 0; i < 9 - capa * 2; i++)
            {
                float x = r.Next(-40, ancho + 40);
                Arbol(g, r, x, suelo, 300 + r.Next(220) + capa * 60, color);
            }
        }

        // Colinas del suelo
        PointF[] suelo1 = new PointF[34];
        for (int i = 0; i < 32; i++)
        {
            suelo1[i] = new PointF(i * 42, 640 + MathF.Sin(i * 0.7f) * 14 + r.Next(10));
        }
        suelo1[32] = new PointF(ancho, alto);
        suelo1[33] = new PointF(0, alto);
        using (SolidBrush pincelSuelo = new SolidBrush(Color.FromArgb(14, 8, 34)))
        {
            g.FillPolygon(pincelSuelo, suelo1);
        }

        // Roca donde está parado el héroe
        PointF[] roca =
        {
            new PointF(150, 720), new PointF(190, 640), new PointF(250, 600), new PointF(330, 588),
            new PointF(420, 596), new PointF(480, 628), new PointF(540, 720)
        };
        using (LinearGradientBrush pincelRoca = new LinearGradientBrush(new PointF(0, 585), new PointF(0, 720),
                   Color.FromArgb(52, 38, 100), Color.FromArgb(10, 6, 24)))
        {
            g.FillPolygon(pincelRoca, roca);
        }
        using (Pen bordeRoca = new Pen(Color.FromArgb(90, 170, 150, 255), 2))
        {
            g.DrawLines(bordeRoca, new PointF[] { new PointF(190, 640), new PointF(250, 600), new PointF(330, 588), new PointF(420, 596), new PointF(480, 628) });
        }

        // Hongos brillantes en el suelo
        for (int i = 0; i < 14; i++)
        {
            float x = r.Next(20, ancho - 20);
            float y = 650 + r.Next(60);
            float tam = 6 + r.Next(12);
            Color color = (i % 2 == 0) ? Color.FromArgb(170, 120, 255) : Color.FromArgb(110, 220, 255);
            Dibujo.Resplandor(g, x, y - tam, tam * 3, color, 90);
            using SolidBrush tallo = new SolidBrush(Color.FromArgb(200, 190, 230));
            g.FillRectangle(tallo, x - tam * 0.15f, y - tam, tam * 0.3f, tam);
            using SolidBrush sombrero = new SolidBrush(color);
            g.FillPie(sombrero, x - tam * 0.7f, y - tam * 1.6f, tam * 1.4f, tam * 1.3f, 180, 180);
        }

        // Ramas que cuelgan arriba a la izquierda
        using (Pen enredadera = new Pen(Color.FromArgb(10, 6, 26), 10))
        {
            g.DrawBezier(enredadera, -20, 60, 120, 120, 200, 20, 360, 0);
            g.DrawBezier(enredadera, -20, 160, 80, 140, 120, 260, 60, 340);
        }

        fondoMenu = bmp;
        return bmp;
    }

    // ============================================================
    //  ILUSTRACIONES DE LOS 4 MUNDOS (tarjetas de selección)
    // ============================================================
    public static Bitmap TarjetaMundo(int indice, int ancho, int alto)
    {
        if (mundos[indice] != null) return mundos[indice];

        Bitmap bmp = NuevoBitmap(ancho, alto);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Random r = new Random(100 + indice);

        switch (indice)
        {
            case 0: PintarReino(g, r, ancho, alto); break;
            case 1: PintarCueva(g, r, ancho, alto); break;
            case 2: PintarBosque(g, r, ancho, alto); break;
            default: PintarAbismo(g, r, ancho, alto); break;
        }

        mundos[indice] = bmp;
        return bmp;
    }

    private static void PintarReino(Graphics g, Random r, int ancho, int alto)
    {
        Cielo(g, ancho, alto, Color.FromArgb(34, 56, 100), Color.FromArgb(10, 14, 34));
        Estrellas(g, r, ancho, alto / 2, 60);
        float cx = ancho / 2f;

        // Haz de luz azul
        Dibujo.Resplandor(g, cx, alto * 0.45f, alto * 0.75f, Color.FromArgb(110, 180, 255), 120);
        using (LinearGradientBrush haz = new LinearGradientBrush(new RectangleF(cx - 22, 0, 44, alto), Color.FromArgb(0, 150, 220, 255), Color.FromArgb(0, 150, 220, 255), 0f))
        {
            ColorBlend mezcla = new ColorBlend(3);
            mezcla.Colors = new Color[] { Color.FromArgb(0, 150, 220, 255), Color.FromArgb(170, 190, 240, 255), Color.FromArgb(0, 150, 220, 255) };
            mezcla.Positions = new float[] { 0f, 0.5f, 1f };
            haz.InterpolationColors = mezcla;
            g.FillRectangle(haz, cx - 22, 0, 44, alto * 0.75f);
        }

        // Castillo: torre central y dos torres a los lados
        Color piedra = Color.FromArgb(26, 32, 58);
        using (SolidBrush pincel = new SolidBrush(piedra))
        {
            g.FillRectangle(pincel, cx - 70, alto * 0.32f, 140, alto * 0.7f);
            float[] torres = { cx - 150, cx + 110, cx - 230, cx + 190 };
            for (int i = 0; i < torres.Length; i++)
            {
                float alturaTorre = alto * (i < 2 ? 0.22f : 0.38f);
                g.FillRectangle(pincel, torres[i], alturaTorre, 40, alto);
                PointF[] techo = { new PointF(torres[i] - 6, alturaTorre), new PointF(torres[i] + 20, alturaTorre - 45), new PointF(torres[i] + 46, alturaTorre) };
                g.FillPolygon(pincel, techo);
            }
            PointF[] aguja = { new PointF(cx - 40, alto * 0.32f), new PointF(cx, alto * 0.05f), new PointF(cx + 40, alto * 0.32f) };
            g.FillPolygon(pincel, aguja);
        }
        // Ventanas que brillan
        using (SolidBrush ventana = new SolidBrush(Color.FromArgb(170, 210, 255)))
        {
            for (int i = 0; i < 14; i++)
            {
                float x = cx - 230 + r.Next(460);
                float y = alto * 0.3f + r.Next((int)(alto * 0.4f));
                g.FillRectangle(ventana, x, y, 4, 8);
            }
        }
        // Ruinas en primer plano
        using (SolidBrush ruina = new SolidBrush(Color.FromArgb(12, 14, 28)))
        {
            PointF[] izquierda = { new PointF(0, alto), new PointF(0, alto * 0.45f), new PointF(50, alto * 0.42f), new PointF(60, alto * 0.6f), new PointF(110, alto * 0.62f), new PointF(140, alto) };
            PointF[] derecha = { new PointF(ancho, alto), new PointF(ancho, alto * 0.5f), new PointF(ancho - 40, alto * 0.48f), new PointF(ancho - 70, alto * 0.7f), new PointF(ancho - 150, alto) };
            g.FillPolygon(ruina, izquierda);
            g.FillPolygon(ruina, derecha);
            g.FillRectangle(ruina, 0, alto * 0.88f, ancho, alto * 0.12f);
        }
    }

    private static void PintarCueva(Graphics g, Random r, int ancho, int alto)
    {
        Cielo(g, ancho, alto, Color.FromArgb(20, 36, 96), Color.FromArgb(6, 8, 30));
        Dibujo.Resplandor(g, ancho / 2f, -20, alto * 1.1f, Color.FromArgb(120, 200, 255), 130);

        // Estalactitas
        using (SolidBrush roca = new SolidBrush(Color.FromArgb(8, 12, 36)))
        {
            for (int i = 0; i < 18; i++)
            {
                float x = r.Next(ancho);
                float largo = 20 + r.Next(70);
                PointF[] punta = { new PointF(x - 14, 0), new PointF(x, largo), new PointF(x + 14, 0) };
                g.FillPolygon(roca, punta);
            }
        }

        // Camino de piedras brillantes hacia el centro
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            float x = ancho / 2f + MathF.Sin(t * 5f) * 40 * (1 - t);
            float y = alto - 10 - t * alto * 0.5f;
            float tam = 34 * (1 - t * 0.75f);
            Dibujo.Resplandor(g, x, y, tam * 1.4f, Color.FromArgb(90, 220, 255), 90);
            using SolidBrush piedra = new SolidBrush(Color.FromArgb(150, 190, 240, 255));
            g.FillEllipse(piedra, x - tam / 2, y - tam / 5, tam, tam / 2.5f);
        }

        // Cristales a los lados
        for (int i = 0; i < 12; i++)
        {
            bool izquierda = i < 6;
            float x = izquierda ? 20 + r.Next(150) : ancho - 170 + r.Next(150);
            float y = alto * 0.55f + r.Next((int)(alto * 0.4f));
            float tam = 18 + r.Next(30);
            Color color = (i % 3 == 0) ? Color.FromArgb(120, 220, 255) : Color.FromArgb(170, 110, 255);
            Dibujo.Resplandor(g, x, y - tam, tam * 2.4f, color, 110);
            Artistas.DibujarFragmento(g, x, y - tam, tam, color, -15 + r.Next(30), false);
        }
    }

    private static void PintarBosque(Graphics g, Random r, int ancho, int alto)
    {
        Cielo(g, ancho, alto, Color.FromArgb(18, 76, 96), Color.FromArgb(6, 22, 34));
        Dibujo.Resplandor(g, ancho / 2f, alto * 0.4f, alto, Color.FromArgb(80, 220, 210), 80);

        // Troncos del fondo
        for (int i = 0; i < 8; i++)
        {
            Arbol(g, r, r.Next(ancho), alto, alto * 0.9f, Color.FromArgb(10, 46, 56));
        }

        // Hongo gigante
        float cx = ancho / 2f;
        RectangleF tallo = new RectangleF(cx - 28, alto * 0.42f, 56, alto * 0.6f);
        using (LinearGradientBrush pincelTallo = new LinearGradientBrush(tallo, Color.FromArgb(170, 150, 220), Color.FromArgb(60, 40, 110), 0f))
        {
            g.FillRectangle(pincelTallo, tallo);
        }
        Dibujo.Resplandor(g, cx, alto * 0.32f, alto * 0.55f, Color.FromArgb(180, 90, 255), 120);
        RectangleF sombrero = new RectangleF(cx - ancho * 0.28f, alto * 0.12f, ancho * 0.56f, alto * 0.62f);
        using (LinearGradientBrush pincelSombrero = new LinearGradientBrush(sombrero, Color.FromArgb(170, 90, 240), Color.FromArgb(50, 16, 100), 90f))
        {
            g.FillPie(pincelSombrero, sombrero.X, sombrero.Y, sombrero.Width, sombrero.Height, 180, 180);
        }
        // Puntos que brillan en el sombrero y hilos de luz
        using (SolidBrush punto = new SolidBrush(Color.FromArgb(200, 160, 250, 255)))
        {
            for (int i = 0; i < 26; i++)
            {
                float a = MathF.PI + (float)r.NextDouble() * MathF.PI;
                float d = (float)r.NextDouble() * 0.9f;
                float px = cx + MathF.Cos(a) * sombrero.Width / 2 * d;
                float py = alto * 0.43f + MathF.Sin(a) * sombrero.Height / 2 * d;
                g.FillEllipse(punto, px - 2, py - 2, 4, 4);
            }
        }
        using (Pen hilo = new Pen(Color.FromArgb(110, 140, 240, 255), 1.5f))
        {
            for (int i = 0; i < 10; i++)
            {
                float x = cx - ancho * 0.24f + i * ancho * 0.053f;
                g.DrawLine(hilo, x, alto * 0.43f, x, alto * 0.43f + 20 + r.Next(50));
            }
        }

        // Hongos pequeños y luciérnagas
        for (int i = 0; i < 6; i++)
        {
            float x = (i < 3) ? 40 + i * 50 : ancho - 60 - (i - 3) * 50;
            float tam = 16 + r.Next(14);
            float y = alto - 8;
            Dibujo.Resplandor(g, x, y - tam, tam * 2, Color.FromArgb(200, 110, 255), 100);
            using SolidBrush pie = new SolidBrush(Color.FromArgb(200, 190, 230));
            g.FillRectangle(pie, x - 3, y - tam, 6, tam);
            using SolidBrush cabeza = new SolidBrush(Color.FromArgb(160, 80, 230));
            g.FillPie(cabeza, x - tam * 0.8f, y - tam * 1.6f, tam * 1.6f, tam * 1.4f, 180, 180);
        }
        for (int i = 0; i < 30; i++)
        {
            float x = r.Next(ancho), y = r.Next(alto);
            Dibujo.Resplandor(g, x, y, 6, Color.FromArgb(200, 255, 150), 160);
        }
    }

    private static void PintarAbismo(Graphics g, Random r, int ancho, int alto)
    {
        Cielo(g, ancho, alto, Color.FromArgb(14, 40, 52), Color.FromArgb(2, 6, 12));
        Dibujo.Resplandor(g, ancho / 2f, alto + 40, alto * 1.1f, Color.FromArgb(60, 230, 240), 150);

        // Rocas flotantes
        for (int i = 0; i < 9; i++)
        {
            float cx = 30 + r.Next(ancho - 60);
            float cy = 20 + r.Next(alto - 60);
            float tam = 20 + r.Next(60);
            PointF[] roca = new PointF[7];
            for (int k = 0; k < 7; k++)
            {
                float a = k * MathF.PI * 2 / 7f;
                float radio = tam * (0.7f + (float)r.NextDouble() * 0.4f);
                float estirar = MathF.Sin(a) > 0 ? 1.4f : 0.6f; // puntiaguda hacia abajo
                roca[k] = new PointF(cx + MathF.Cos(a) * radio, cy + MathF.Sin(a) * radio * estirar);
            }
            // Cascada que cae de la roca
            if (i % 2 == 0)
            {
                using LinearGradientBrush cascada = new LinearGradientBrush(new RectangleF(cx - 6, cy, 12, alto), Color.FromArgb(170, 200, 255, 255), Color.FromArgb(0, 120, 255, 255), 90f);
                g.FillRectangle(cascada, cx - 6, cy, 12, alto - cy);
            }
            using (SolidBrush pincel = new SolidBrush(Color.FromArgb(28, 36, 46)))
            {
                g.FillPolygon(pincel, roca);
            }
            using Pen borde = new Pen(Color.FromArgb(140, 90, 230, 240), 2f);
            g.DrawPolygon(borde, roca);
        }

        // Neblina
        using SolidBrush neblina = new SolidBrush(Color.FromArgb(30, 160, 240, 255));
        for (int i = 0; i < 6; i++)
        {
            g.FillEllipse(neblina, r.Next(-100, ancho), alto * 0.6f + r.Next(60), 260, 60);
        }
    }
}
