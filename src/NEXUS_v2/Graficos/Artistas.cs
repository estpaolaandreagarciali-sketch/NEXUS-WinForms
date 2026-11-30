using System.Drawing.Drawing2D;
using NexusV2.Entidades;

namespace NexusV2.Graficos;

// ============================================================
//  ARTISTAS: dibuja los personajes, criaturas e iconos con
//  figuras simples (elipses, polígonos y degradados).
//  No se usan imágenes: todo está hecho con código.
// ============================================================
public static class Artistas
{
    // ============================================================
    //  HÉROE: el Portador de la Luz (personaje original).
    //  Capucha morada, ojos cian, estrella flotante y linterna.
    //  (x, y) es el punto de los PIES. mira: 1 derecha, -1 izquierda.
    // ============================================================
    public static void DibujarHeroe(Graphics g, float x, float y, float escala, int mira, float t, bool caminando)
    {
        GraphicsState estado = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(escala * (mira < 0 ? -1 : 1), escala);

        float rebote = caminando ? -MathF.Abs(MathF.Sin(t * 11f)) * 2.5f : MathF.Sin(t * 2.2f) * 0.8f;
        float ola = caminando ? 2.5f : 1f;

        // Sombra en el suelo
        using (SolidBrush sombra = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
        {
            g.FillEllipse(sombra, -13, -4, 26, 8);
        }

        // Pies (se alternan al caminar)
        float paso = caminando ? MathF.Sin(t * 11f) * 3f : 0f;
        using (SolidBrush pies = new SolidBrush(Color.FromArgb(20, 14, 40)))
        {
            g.FillEllipse(pies, -7 + paso, -5, 6, 5);
            g.FillEllipse(pies, 1 - paso, -5, 6, 5);
        }

        // Capa con el borde de abajo ondulando
        PointF[] capa =
        {
            new PointF(-6, -27 + rebote),
            new PointF(6, -27 + rebote),
            new PointF(11, -12 + rebote * 0.5f),
            new PointF(12, -3 + MathF.Sin(t * 6f) * ola * 0.5f),
            new PointF(5, -2 + MathF.Sin(t * 6f + 1f) * ola),
            new PointF(-1, -3 + MathF.Sin(t * 6f + 2f) * ola),
            new PointF(-7, -2 + MathF.Sin(t * 6f + 3f) * ola),
            new PointF(-14 - (caminando ? 4 : 0), -4 + MathF.Sin(t * 6f + 4f) * ola),
            new PointF(-11, -15 + rebote * 0.5f)
        };
        using (LinearGradientBrush pincelCapa = new LinearGradientBrush(new PointF(0, -29), new PointF(0, 1),
                   Color.FromArgb(96, 66, 196), Color.FromArgb(30, 16, 74)))
        {
            g.FillPolygon(pincelCapa, capa);
        }
        using (Pen pliegue = new Pen(Color.FromArgb(70, 210, 190, 255), 1f))
        {
            g.DrawLine(pliegue, 2, -22 + rebote, 4, -5);
            g.DrawLine(pliegue, -5, -20 + rebote, -8, -5);
        }

        // Linterna (detrás del brazo, delante de la capa)
        float balanceo = MathF.Sin(t * (caminando ? 9f : 2.5f)) * 2f;
        float lx = 13 + balanceo * 0.5f;
        float ly = -13 + rebote * 0.3f;
        using (Pen brazo = new Pen(Color.FromArgb(44, 28, 96), 2.2f))
        {
            g.DrawLine(brazo, 7, -20 + rebote, lx, ly - 4);
        }
        Dibujo.Resplandor(g, lx, ly, 18, Paleta.Oro, 120);
        using (SolidBrush marco = new SolidBrush(Color.FromArgb(160, 118, 64)))
        {
            g.FillRectangle(marco, lx - 3.5f, ly - 4.5f, 7, 9);
        }
        using (SolidBrush llama = new SolidBrush(Color.FromArgb(255, 244, 190)))
        {
            g.FillEllipse(llama, lx - 2, ly - 3, 4, 6);
        }

        // Cabeza con capucha
        float cabezaY = -33 + rebote;
        PointF[] punta =
        {
            new PointF(-3, cabezaY - 9),
            new PointF(-16, cabezaY - 15 + MathF.Sin(t * 3f) * 1.5f),
            new PointF(-9, cabezaY + 1)
        };
        using (SolidBrush capucha = new SolidBrush(Color.FromArgb(80, 54, 170)))
        {
            g.FillPolygon(capucha, punta);
        }
        RectangleF cabeza = new RectangleF(-11, cabezaY - 11, 22, 22);
        using (LinearGradientBrush pincelCabeza = new LinearGradientBrush(cabeza,
                   Color.FromArgb(126, 98, 226), Color.FromArgb(56, 34, 138), 90f))
        {
            g.FillEllipse(pincelCabeza, cabeza);
        }

        // Rostro oscuro dentro de la capucha
        using (SolidBrush rostro = new SolidBrush(Color.FromArgb(10, 6, 24)))
        {
            g.FillEllipse(rostro, -3, cabezaY - 6, 13, 12);
        }

        // Ojos brillantes (parpadean cada tanto)
        bool parpadea = (t % 3.7f) < 0.12f;
        float altoOjo = parpadea ? 0.8f : 3.6f;
        Dibujo.Resplandor(g, 5, cabezaY, 9, Paleta.Cian, 90);
        using (SolidBrush ojo = new SolidBrush(Color.FromArgb(205, 250, 255)))
        {
            g.FillEllipse(ojo, 1.5f, cabezaY - altoOjo / 2, 2.6f, altoOjo);
            g.FillEllipse(ojo, 6f, cabezaY - altoOjo / 2, 2.6f, altoOjo);
        }

        // Estrella que flota sobre su cabeza
        float estrellaY = cabezaY - 20 + MathF.Sin(t * 2.5f) * 2;
        Dibujo.Resplandor(g, 0, estrellaY, 11, Paleta.Lavanda, 130);
        Dibujo.Estrella(g, 0, estrellaY, 6, 1.8f, Paleta.Blanco, t * 1.2f);

        g.Restore(estado);
    }

    // ============================================================
    //  IRIS: espíritu guía. (x, y) es su centro.
    // ============================================================
    public static void DibujarIris(Graphics g, float x, float y, float escala, float t)
    {
        float cy = y + MathF.Sin(t * 2.4f) * 4 * escala;
        Dibujo.Resplandor(g, x, cy, 34 * escala, Paleta.Cian, 110);

        // Alas
        float aleteo = 0.55f + MathF.Abs(MathF.Sin(t * 7f)) * 0.45f;
        float anchoAla = 18 * escala * aleteo;
        using (SolidBrush ala = new SolidBrush(Color.FromArgb(110, 200, 240, 255)))
        {
            g.FillEllipse(ala, x - 4 * escala - anchoAla, cy - 12 * escala, anchoAla, 14 * escala);
            g.FillEllipse(ala, x + 4 * escala, cy - 12 * escala, anchoAla, 14 * escala);
        }

        // Cuerpo
        RectangleF cuerpo = new RectangleF(x - 10 * escala, cy - 10 * escala, 20 * escala, 20 * escala);
        using (LinearGradientBrush pincel = new LinearGradientBrush(cuerpo, Color.White, Color.FromArgb(120, 220, 255), 90f))
        {
            g.FillEllipse(pincel, cuerpo);
        }

        // Ojos
        using (SolidBrush ojo = new SolidBrush(Color.FromArgb(30, 40, 90)))
        {
            g.FillEllipse(ojo, x - 5 * escala, cy - 3 * escala, 3 * escala, 4.5f * escala);
            g.FillEllipse(ojo, x + 2 * escala, cy - 3 * escala, 3 * escala, 4.5f * escala);
        }

        // Chispas que giran alrededor
        for (int i = 0; i < 3; i++)
        {
            float a = t * 2f + i * 2.094f;
            float sx = x + MathF.Cos(a) * 20 * escala;
            float sy = cy + MathF.Sin(a) * 9 * escala;
            Dibujo.Estrella(g, sx, sy, 3 * escala, 1 * escala, Color.FromArgb(220, 255, 255, 255), a);
        }
    }

    // ============================================================
    //  MARIPOSA DE LUZ (decoración de los menús)
    // ============================================================
    public static void DibujarMariposa(Graphics g, float x, float y, float tam, float fase, Color color)
    {
        float aleteo = 0.25f + MathF.Abs(MathF.Cos(fase)) * 0.75f;
        float ancho = tam * aleteo;
        Dibujo.Resplandor(g, x, y, tam * 2.6f, color, 70);
        using (SolidBrush ala = new SolidBrush(Dibujo.ConAlfa(color, 215)))
        {
            g.FillEllipse(ala, x - ancho, y - tam * 0.9f, ancho, tam);
            g.FillEllipse(ala, x, y - tam * 0.9f, ancho, tam);
            g.FillEllipse(ala, x - ancho * 0.8f, y - tam * 0.05f, ancho * 0.8f, tam * 0.7f);
            g.FillEllipse(ala, x, y - tam * 0.05f, ancho * 0.8f, tam * 0.7f);
        }
        using (SolidBrush cuerpo = new SolidBrush(Color.FromArgb(240, 255, 255, 255)))
        {
            g.FillEllipse(cuerpo, x - tam * 0.12f, y - tam * 0.6f, tam * 0.24f, tam * 1.1f);
        }
    }

    // ============================================================
    //  ENEMIGOS: se dibujan a un tamaño base (radio 18) y se escalan.
    // ============================================================
    public static void DibujarEnemigo(Graphics g, Enemigo e, float t)
    {
        float escala = e.Radio / 18f;
        GraphicsState estado = g.Save();
        g.TranslateTransform(e.X, e.Y);
        g.ScaleTransform(escala * e.MiraX, escala);

        bool blanco = e.Destello > 0;
        Color color = blanco ? Color.White : e.Color;

        if (e.EsJefe)
        {
            float pulso = 0.5f + 0.5f * MathF.Sin(t * 4f);
            Dibujo.Resplandor(g, 0, 0, 40 + pulso * 6, color, 80 + (int)(pulso * 40));
        }

        using (SolidBrush sombra = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
        {
            g.FillEllipse(sombra, -15, 13, 30, 8);
        }

        float arriba; // altura de la "cabeza" para colocar la corona del jefe
        switch (e.Tipo)
        {
            case TipoEnemigo.Espectro: arriba = DibujarEspectro(g, color, t + e.Fase, blanco); break;
            case TipoEnemigo.Golem: arriba = DibujarGolem(g, color, t + e.Fase, blanco); break;
            case TipoEnemigo.Hongo: arriba = DibujarHongo(g, color, e, blanco); break;
            default: arriba = DibujarSombra(g, color, t + e.Fase, blanco); break;
        }

        if (e.EsJefe) DibujarCorona(g, arriba);
        g.Restore(estado);
    }

    private static float DibujarEspectro(Graphics g, Color color, float t, bool blanco)
    {
        float flota = MathF.Sin(t * 3f) * 3f;
        Dibujo.Resplandor(g, 0, flota - 2, 28, color, 60);

        List<PointF> borde = new List<PointF>();
        for (int i = 0; i <= 10; i++)
        {
            float a = MathF.PI + i * MathF.PI / 10f; // arco de arriba
            borde.Add(new PointF(MathF.Cos(a) * 15, -5 + flota + MathF.Sin(a) * 15));
        }
        for (int i = 0; i <= 6; i++)
        {
            float x = 15 - i * 5; // cola ondulada
            float y = 12 + flota + MathF.Sin(t * 7f + i * 1.3f) * 3f;
            borde.Add(new PointF(x, y));
        }
        using (LinearGradientBrush pincel = new LinearGradientBrush(new PointF(0, -22 + flota), new PointF(0, 16 + flota),
                   Dibujo.ConAlfa(color, 235), Dibujo.ConAlfa(color, 50)))
        {
            g.FillPolygon(pincel, borde.ToArray());
        }

        // Ojos vacíos y boca
        Color oscuro = blanco ? Color.White : Color.FromArgb(20, 14, 40);
        using (SolidBrush ojo = new SolidBrush(oscuro))
        {
            g.FillEllipse(ojo, 0, -11 + flota, 5, 7);
            g.FillEllipse(ojo, 7, -11 + flota, 5, 7);
            g.FillEllipse(ojo, 4, -1 + flota, 4, 4);
        }
        return -20 + flota;
    }

    private static float DibujarGolem(Graphics g, Color color, float t, bool blanco)
    {
        float pisada = MathF.Abs(MathF.Sin(t * 5f)) * 2f;
        PointF[] cuerpo =
        {
            new PointF(-14, -6 - pisada), new PointF(-8, -18 - pisada), new PointF(6, -20 - pisada),
            new PointF(15, -8 - pisada), new PointF(13, 10), new PointF(-12, 11)
        };
        Color oscuro = Dibujo.Mezclar(color, Color.Black, 0.55f);

        // Brazos
        using (SolidBrush brazo = new SolidBrush(oscuro))
        {
            g.FillEllipse(brazo, -21, -6 - pisada, 9, 14);
            g.FillEllipse(brazo, 13, -6 - pisada, 9, 14);
        }
        using (LinearGradientBrush pincel = new LinearGradientBrush(new PointF(-14, -20), new PointF(14, 12),
                   Dibujo.Mezclar(color, Color.White, 0.25f), oscuro))
        {
            g.FillPolygon(pincel, cuerpo);
        }
        // Cara brillante (faceta)
        PointF[] faceta =
        {
            new PointF(-8, -18 - pisada), new PointF(6, -20 - pisada), new PointF(1, -6 - pisada), new PointF(-10, -4 - pisada)
        };
        using (SolidBrush brillo = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
        {
            g.FillPolygon(brillo, faceta);
        }
        // Cristales en los hombros
        PointF[] cristal1 = { new PointF(-12, -10 - pisada), new PointF(-9, -26 - pisada), new PointF(-5, -12 - pisada) };
        PointF[] cristal2 = { new PointF(8, -14 - pisada), new PointF(12, -28 - pisada), new PointF(15, -11 - pisada) };
        using (SolidBrush pincelCristal = new SolidBrush(blanco ? Color.White : Color.FromArgb(220, 150, 240, 255)))
        {
            g.FillPolygon(pincelCristal, cristal1);
            g.FillPolygon(pincelCristal, cristal2);
        }
        // Ojos
        Dibujo.Resplandor(g, 6, -9 - pisada, 9, Color.FromArgb(255, 120, 200), 140);
        using (SolidBrush ojo = new SolidBrush(Color.FromArgb(255, 200, 235)))
        {
            g.FillEllipse(ojo, 2, -11 - pisada, 3.5f, 3.5f);
            g.FillEllipse(ojo, 8, -11 - pisada, 3.5f, 3.5f);
        }
        return -24 - pisada;
    }

    private static float DibujarHongo(Graphics g, Color color, Enemigo e, bool blanco)
    {
        float altura = 0;
        if (e.Salto > 0) altura = MathF.Sin(e.Salto / 0.38f * MathF.PI) * 12f;
        float aplastado = e.Salto > 0 ? 1.08f : 0.94f;

        GraphicsState estado = g.Save();
        g.TranslateTransform(0, -altura);
        g.ScaleTransform(1f, aplastado);

        // Tallo
        RectangleF tallo = new RectangleF(-8, -6, 16, 18);
        Dibujo.Panel(g, tallo, 6, blanco ? Color.White : Color.FromArgb(232, 222, 205), Color.Empty);

        // Ojos en el tallo
        using (SolidBrush ojo = new SolidBrush(Color.FromArgb(40, 20, 50)))
        {
            g.FillEllipse(ojo, 0, -1, 3.5f, 5);
            g.FillEllipse(ojo, 5, -1, 3.5f, 5);
        }

        // Sombrero
        RectangleF sombrero = new RectangleF(-18, -21, 36, 21);
        using (LinearGradientBrush pincel = new LinearGradientBrush(sombrero, Dibujo.Mezclar(color, Color.White, 0.25f),
                   Dibujo.Mezclar(color, Color.Black, 0.45f), 90f))
        {
            g.FillPie(pincel, sombrero.X, sombrero.Y, sombrero.Width, sombrero.Height * 2, 180, 180);
        }
        // Manchas que brillan
        using (SolidBrush mancha = new SolidBrush(Color.FromArgb(220, 190, 255, 250)))
        {
            g.FillEllipse(mancha, -10, -16, 5, 4);
            g.FillEllipse(mancha, 2, -19, 6, 4);
            g.FillEllipse(mancha, 9, -12, 4, 3);
        }
        g.Restore(estado);
        return -22 - altura;
    }

    private static float DibujarSombra(Graphics g, Color color, float t, bool blanco)
    {
        Dibujo.Resplandor(g, 0, 0, 32, color, 90);

        // Tentáculos
        Color cuerpo = blanco ? Color.White : Color.FromArgb(30, 18, 48);
        using (Pen tentaculo = new Pen(cuerpo, 3.5f))
        {
            tentaculo.StartCap = LineCap.Round;
            tentaculo.EndCap = LineCap.Round;
            for (int i = 0; i < 5; i++)
            {
                float x0 = -10 + i * 5;
                g.DrawLine(tentaculo, x0, 6, x0 + MathF.Sin(t * 5f + i) * 5f, 19);
            }
        }
        // Cuerpo
        float respira = MathF.Sin(t * 3f) * 1.5f;
        using (SolidBrush pincel = new SolidBrush(cuerpo))
        {
            g.FillEllipse(pincel, -16 - respira / 2, -16 - respira, 32 + respira, 30 + respira);
        }
        // Ojos
        Dibujo.Resplandor(g, 6, -5, 12, color, 160);
        using (SolidBrush ojo = new SolidBrush(blanco ? color : Dibujo.Mezclar(color, Color.White, 0.5f)))
        {
            g.FillEllipse(ojo, 1, -7, 5, 4);
            g.FillEllipse(ojo, 8, -7, 5, 4);
        }
        return -18 - respira;
    }

    private static void DibujarCorona(Graphics g, float arriba)
    {
        PointF[] corona =
        {
            new PointF(-11, arriba + 2), new PointF(-12, arriba - 8), new PointF(-6, arriba - 3),
            new PointF(0, arriba - 12), new PointF(6, arriba - 3), new PointF(12, arriba - 8), new PointF(11, arriba + 2)
        };
        Dibujo.Resplandor(g, 0, arriba - 4, 16, Paleta.Oro, 110);
        using SolidBrush oro = new SolidBrush(Paleta.Oro);
        g.FillPolygon(oro, corona);
    }

    // ============================================================
    //  FRAGMENTO DEL NEXUS: un cristal con facetas.
    // ============================================================
    public static void DibujarFragmento(Graphics g, float cx, float cy, float tam, Color color, float angulo, bool brillo)
    {
        if (brillo) Dibujo.Resplandor(g, cx, cy, tam * 2.4f, color, 140);
        GraphicsState estado = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angulo);
        PointF[] cristal =
        {
            new PointF(0, -tam), new PointF(tam * 0.55f, -tam * 0.15f), new PointF(tam * 0.3f, tam),
            new PointF(-tam * 0.3f, tam), new PointF(-tam * 0.55f, -tam * 0.15f)
        };
        using (LinearGradientBrush pincel = new LinearGradientBrush(new PointF(0, -tam), new PointF(0, tam),
                   Dibujo.Mezclar(color, Color.White, 0.6f), Dibujo.Mezclar(color, Color.Black, 0.3f)))
        {
            g.FillPolygon(pincel, cristal);
        }
        using (Pen faceta = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, tam / 14f)))
        {
            g.DrawLine(faceta, 0, -tam, 0, tam);
            g.DrawLine(faceta, -tam * 0.55f, -tam * 0.15f, tam * 0.55f, -tam * 0.15f);
            g.DrawPolygon(faceta, cristal);
        }
        g.Restore(estado);
    }

    // ============================================================
    //  ICONOS PEQUEÑOS (HUD y objetos del suelo)
    // ============================================================
    public static void IconoGema(Graphics g, float x, float y, float tam)
    {
        PointF[] gema =
        {
            new PointF(x, y - tam), new PointF(x + tam * 0.75f, y - tam * 0.2f),
            new PointF(x, y + tam), new PointF(x - tam * 0.75f, y - tam * 0.2f)
        };
        using (LinearGradientBrush pincel = new LinearGradientBrush(new PointF(x, y - tam), new PointF(x, y + tam),
                   Color.FromArgb(200, 255, 255), Color.FromArgb(40, 150, 230)))
        {
            g.FillPolygon(pincel, gema);
        }
        using (SolidBrush brillo = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
        {
            g.FillEllipse(brillo, x - tam * 0.35f, y - tam * 0.55f, tam * 0.35f, tam * 0.35f);
        }
    }

    public static void IconoCorazon(Graphics g, float x, float y, float tam)
    {
        using SolidBrush pincel = new SolidBrush(Paleta.Vida);
        g.FillEllipse(pincel, x - tam, y - tam * 0.7f, tam * 1.05f, tam * 1.05f);
        g.FillEllipse(pincel, x - tam * 0.05f, y - tam * 0.7f, tam * 1.05f, tam * 1.05f);
        PointF[] punta = { new PointF(x - tam * 0.95f, y - tam * 0.05f), new PointF(x + tam * 0.95f, y - tam * 0.05f), new PointF(x, y + tam) };
        g.FillPolygon(pincel, punta);
        using SolidBrush brillo = new SolidBrush(Color.FromArgb(170, 255, 255, 255));
        g.FillEllipse(brillo, x - tam * 0.7f, y - tam * 0.5f, tam * 0.35f, tam * 0.3f);
    }

    public static void IconoMana(Graphics g, float x, float y, float tam)
    {
        Dibujo.Resplandor(g, x, y, tam * 2f, Paleta.Mana, 140);
        using SolidBrush pincel = new SolidBrush(Color.FromArgb(170, 220, 255));
        g.FillEllipse(pincel, x - tam * 0.6f, y - tam * 0.6f, tam * 1.2f, tam * 1.2f);
    }

    public static void IconoPocion(Graphics g, float x, float y, float tam)
    {
        using (SolidBrush vidrio = new SolidBrush(Color.FromArgb(200, 210, 200, 240)))
        {
            g.FillRectangle(vidrio, x - tam * 0.25f, y - tam, tam * 0.5f, tam * 0.7f);
        }
        using (SolidBrush liquido = new SolidBrush(Color.FromArgb(255, 80, 130)))
        {
            g.FillEllipse(liquido, x - tam * 0.75f, y - tam * 0.45f, tam * 1.5f, tam * 1.45f);
        }
        using (SolidBrush tapa = new SolidBrush(Color.FromArgb(150, 100, 60)))
        {
            g.FillRectangle(tapa, x - tam * 0.32f, y - tam * 1.2f, tam * 0.64f, tam * 0.3f);
        }
        using (SolidBrush brillo = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
        {
            g.FillEllipse(brillo, x - tam * 0.45f, y - tam * 0.2f, tam * 0.35f, tam * 0.35f);
        }
    }

    public static void IconoLlave(Graphics g, float x, float y, float tam)
    {
        using Pen oro = new Pen(Paleta.Oro, tam * 0.28f);
        g.DrawEllipse(oro, x - tam, y - tam * 0.45f, tam * 0.9f, tam * 0.9f);
        g.DrawLine(oro, x - tam * 0.1f, y, x + tam, y);
        g.DrawLine(oro, x + tam * 0.75f, y, x + tam * 0.75f, y + tam * 0.45f);
        g.DrawLine(oro, x + tam * 0.45f, y, x + tam * 0.45f, y + tam * 0.35f);
    }

    public static void IconoCandado(Graphics g, float x, float y, float tam, Color color)
    {
        using (Pen arco = new Pen(color, tam * 0.22f))
        {
            g.DrawArc(arco, x - tam * 0.5f, y - tam * 1.1f, tam, tam * 1.1f, 180, 180);
        }
        Dibujo.Panel(g, new RectangleF(x - tam * 0.75f, y - tam * 0.5f, tam * 1.5f, tam * 1.2f), tam * 0.2f, color, Color.Empty);
        using SolidBrush ojo = new SolidBrush(Color.FromArgb(30, 20, 50));
        g.FillEllipse(ojo, x - tam * 0.15f, y - tam * 0.15f, tam * 0.3f, tam * 0.3f);
    }

    public static void IconoEngranaje(Graphics g, float x, float y, float tam, Color color)
    {
        PointF[] dientes = new PointF[16];
        for (int i = 0; i < 16; i++)
        {
            float r = (i % 2 == 0) ? tam : tam * 0.72f;
            float a = i * MathF.PI / 8f;
            dientes[i] = new PointF(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r);
        }
        using (SolidBrush pincel = new SolidBrush(color))
        {
            g.FillPolygon(pincel, dientes);
        }
        using SolidBrush hueco = new SolidBrush(Color.FromArgb(20, 12, 40));
        g.FillEllipse(hueco, x - tam * 0.35f, y - tam * 0.35f, tam * 0.7f, tam * 0.7f);
    }

    public static void IconoSalida(Graphics g, float x, float y, float tam, Color color)
    {
        using Pen lapiz = new Pen(color, tam * 0.18f);
        g.DrawRectangle(lapiz, x - tam * 0.8f, y - tam, tam * 1.1f, tam * 2f);
        g.DrawLine(lapiz, x - tam * 0.2f, y, x + tam, y);
        g.DrawLine(lapiz, x + tam * 0.6f, y - tam * 0.4f, x + tam, y);
        g.DrawLine(lapiz, x + tam * 0.6f, y + tam * 0.4f, x + tam, y);
    }

    public static void IconoCheck(Graphics g, float x, float y, float tam, Color color)
    {
        using Pen lapiz = new Pen(color, tam * 0.3f);
        lapiz.StartCap = LineCap.Round;
        lapiz.EndCap = LineCap.Round;
        g.DrawLines(lapiz, new PointF[]
        {
            new PointF(x - tam * 0.7f, y), new PointF(x - tam * 0.15f, y + tam * 0.55f), new PointF(x + tam * 0.8f, y - tam * 0.6f)
        });
    }
}
