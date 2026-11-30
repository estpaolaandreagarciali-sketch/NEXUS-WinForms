using System.Drawing.Drawing2D;

namespace NexusV2.Graficos;

// ============================================================
//  DIBUJO: ayudas que se usan en todas las pantallas
//  (paneles redondeados, textos con brillo, barras, resplandores).
// ============================================================
public static class Dibujo
{
    public static readonly StringFormat Centro = new StringFormat
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Near
    };

    public static readonly StringFormat CentroTotal = new StringFormat
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    // ---------------- COLORES ----------------
    public static Color ConAlfa(Color color, int alfa)
    {
        return Color.FromArgb(Math.Clamp(alfa, 0, 255), color.R, color.G, color.B);
    }

    // t = 0 devuelve "a", t = 1 devuelve "b"
    public static Color Mezclar(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    // ---------------- FORMAS ----------------
    public static GraphicsPath Redondeado(RectangleF r, float radio)
    {
        GraphicsPath ruta = new GraphicsPath();
        float d = radio * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d < 1)
        {
            ruta.AddRectangle(r);
            return ruta;
        }
        ruta.AddArc(r.X, r.Y, d, d, 180, 90);
        ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        ruta.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        ruta.CloseFigure();
        return ruta;
    }

    public static void Panel(Graphics g, RectangleF r, float radio, Color relleno, Color borde, float grosor = 1.5f)
    {
        using GraphicsPath ruta = Redondeado(r, radio);
        using (SolidBrush pincel = new SolidBrush(relleno))
        {
            g.FillPath(pincel, ruta);
        }
        if (borde.A > 0)
        {
            using Pen lapiz = new Pen(borde, grosor);
            g.DrawPath(lapiz, ruta);
        }
    }

    public static void PanelDegradado(Graphics g, RectangleF r, float radio, Color arriba, Color abajo, Color borde, float grosor)
    {
        if (r.Width < 1 || r.Height < 1) return;
        using GraphicsPath ruta = Redondeado(r, radio);
        using (LinearGradientBrush pincel = new LinearGradientBrush(r, arriba, abajo, 90f))
        {
            g.FillPath(pincel, ruta);
        }
        if (borde.A > 0)
        {
            using Pen lapiz = new Pen(borde, grosor);
            g.DrawPath(lapiz, ruta);
        }
    }

    // Luz suave y redonda: fuerte en el centro, transparente en el borde.
    public static void Resplandor(Graphics g, float cx, float cy, float radio, Color color, int alfa)
    {
        if (radio < 1 || alfa <= 0) return;
        using GraphicsPath ruta = new GraphicsPath();
        ruta.AddEllipse(cx - radio, cy - radio, radio * 2, radio * 2);
        using PathGradientBrush pincel = new PathGradientBrush(ruta);
        pincel.CenterColor = ConAlfa(color, alfa);
        pincel.SurroundColors = new Color[] { ConAlfa(color, 0) };
        g.FillPath(pincel, ruta);
    }

    // Estrella de 4 puntas (8 vértices alternando largo y corto).
    public static void Estrella(Graphics g, float cx, float cy, float largo, float corto, Color color, float angulo)
    {
        PointF[] puntos = new PointF[8];
        for (int i = 0; i < 8; i++)
        {
            float r = (i % 2 == 0) ? largo : corto;
            float a = angulo + i * MathF.PI / 4f;
            puntos[i] = new PointF(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
        }
        using SolidBrush pincel = new SolidBrush(color);
        g.FillPolygon(pincel, puntos);
    }

    public static void Diamante(Graphics g, float cx, float cy, float tam, Color color)
    {
        PointF[] puntos =
        {
            new PointF(cx, cy - tam),
            new PointF(cx + tam * 0.7f, cy),
            new PointF(cx, cy + tam),
            new PointF(cx - tam * 0.7f, cy)
        };
        using SolidBrush pincel = new SolidBrush(color);
        g.FillPolygon(pincel, puntos);
    }

    // ---------------- TEXTOS ----------------
    public static void TextoCentrado(Graphics g, string texto, Font fuente, Color color, float cx, float y)
    {
        using SolidBrush pincel = new SolidBrush(color);
        g.DrawString(texto, fuente, pincel, new RectangleF(cx - 1000, y, 2000, fuente.Size * 2f), Centro);
    }

    // Texto con borde oscuro: se lee sobre cualquier fondo.
    public static void TextoSombra(Graphics g, string texto, Font fuente, Color color, float cx, float y)
    {
        Color sombra = Color.FromArgb(Math.Min(220, (int)color.A), 0, 0, 0);
        TextoCentrado(g, texto, fuente, sombra, cx + 2, y + 2);
        TextoCentrado(g, texto, fuente, color, cx, y);
    }

    // Texto que brilla (como el logo de NEXUS).
    public static void TextoBrillante(Graphics g, string texto, Font fuente, Color relleno, Color brillo,
                                      float cx, float y, float intensidad)
    {
        using GraphicsPath ruta = new GraphicsPath();
        RectangleF zona = new RectangleF(cx - 1000, y, 2000, fuente.Size * 2f);
        ruta.AddString(texto, fuente.FontFamily, (int)fuente.Style, fuente.Size, zona, Centro);

        for (int i = 4; i >= 1; i--)
        {
            using Pen halo = new Pen(ConAlfa(brillo, (int)(30 * intensidad)), i * 5f);
            halo.LineJoin = LineJoin.Round;
            g.DrawPath(halo, ruta);
        }
        using SolidBrush pincel = new SolidBrush(relleno);
        g.FillPath(pincel, ruta);
    }

    // ---------------- BARRAS ----------------
    public static void Barra(Graphics g, RectangleF r, float porcentaje, Color color)
    {
        porcentaje = Math.Clamp(porcentaje, 0f, 1f);
        Panel(g, r, r.Height / 2, Color.FromArgb(200, 8, 5, 20), Color.FromArgb(60, 255, 255, 255), 1f);

        float ancho = (r.Width - 4) * porcentaje;
        if (ancho < 2) return;
        RectangleF lleno = new RectangleF(r.X + 2, r.Y + 2, ancho, r.Height - 4);
        using GraphicsPath ruta = Redondeado(lleno, lleno.Height / 2);
        using LinearGradientBrush pincel = new LinearGradientBrush(lleno, Mezclar(color, Color.White, 0.4f), color, 90f);
        g.FillPath(pincel, ruta);
    }
}
