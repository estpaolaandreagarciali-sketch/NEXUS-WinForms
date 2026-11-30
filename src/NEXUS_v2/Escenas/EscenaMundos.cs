using System.Drawing.Drawing2D;
using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Mundo;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  SELECCIÓN DE MUNDO: 4 tarjetas (como el diseño) con
//  ilustración, nombre, descripción, peligro y estado.
// ============================================================
public class EscenaMundos : Escena
{
    private const float AnchoTarjeta = 560;
    private const float AltoTarjeta = 272;
    private const float AltoImagen = 180;

    private readonly RectangleF[] tarjetas = new RectangleF[4];
    private readonly float[] realce = new float[4]; // animación al pasar el mouse
    private readonly List<Mariposa> mariposas = new List<Mariposa>();
    private readonly Partida partida;
    private int seleccion;
    private PointF mouseAnterior;
    private float tiempoAviso;
    private string aviso = "";

    public EscenaMundos(FormJuego juego) : base(juego)
    {
        partida = juego.Partida;
        for (int i = 0; i < 4; i++)
        {
            float x = 65 + (i % 2) * (AnchoTarjeta + 30);
            float y = 128 + (i / 2) * (AltoTarjeta + 18);
            tarjetas[i] = new RectangleF(x, y, AnchoTarjeta, AltoTarjeta);
        }
        // Empieza seleccionando el primer mundo sin completar.
        for (int i = 3; i >= 0; i--)
        {
            if (!partida.Fragmentos[i] && partida.MundoDisponible(i)) seleccion = i;
        }
        for (int i = 0; i < 12; i++) mariposas.Add(Mariposa.Crear());
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        tiempoAviso -= dt;

        PointF mouse = Juego.Mouse;
        if (mouse != mouseAnterior)
        {
            for (int i = 0; i < 4; i++)
            {
                if (tarjetas[i].Contains(mouse)) seleccion = i;
            }
            mouseAnterior = mouse;
        }
        for (int i = 0; i < 4; i++)
        {
            float objetivo = i == seleccion ? 1f : 0f;
            realce[i] += (objetivo - realce[i]) * Math.Min(1f, dt * 10f);
        }
        foreach (Mariposa m in mariposas) m.Actualizar(dt);
    }

    // ---------------- DIBUJO ----------------
    public override void Dibujar(Graphics g)
    {
        g.DrawImage(Ilustraciones.FondoMenu(), 0, 0, FormJuego.Ancho, FormJuego.Alto);
        using (SolidBrush velo = new SolidBrush(Color.FromArgb(170, 6, 3, 18)))
        {
            g.FillRectangle(velo, 0, 0, FormJuego.Ancho, FormJuego.Alto);
        }
        foreach (Mariposa m in mariposas) m.Dibujar(g);

        Dibujo.TextoBrillante(g, "ELIGE TU DESTINO", Paleta.FuenteTitulo, Paleta.Blanco, Paleta.MoradoClaro, 640, 18, 1f);
        DibujarFragmentos(g);
        DibujarDatosJugador(g);

        for (int i = 0; i < 4; i++) DibujarTarjeta(g, i);

        string ayuda = "Flechas o mouse para elegir  ·  ENTER o clic para viajar  ·  ESC menú principal";
        Dibujo.TextoCentrado(g, ayuda, Paleta.FuenteChica, Color.FromArgb(150, 200, 190, 255), 640, 698);

        if (tiempoAviso > 0)
        {
            float alfa = Math.Min(1f, tiempoAviso);
            RectangleF caja = new RectangleF(390, 330, 500, 60);
            Dibujo.Panel(g, caja, 14, Color.FromArgb((int)(230 * alfa), 30, 10, 30), Dibujo.ConAlfa(Paleta.Rojo, (int)(255 * alfa)), 2f);
            using SolidBrush letra = new SolidBrush(Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * alfa)));
            g.DrawString(aviso, Paleta.FuenteNegrita, letra, caja, Dibujo.CentroTotal);
        }
    }

    private void DibujarFragmentos(Graphics g)
    {
        Dibujo.TextoCentrado(g, "Fragmentos del Nexus: " + partida.CantidadFragmentos + " / 4", Paleta.FuenteChicaNegrita,
                             Paleta.Lavanda, 640, 76);
        for (int i = 0; i < 4; i++)
        {
            float x = 595 + i * 30;
            bool tiene = partida.Fragmentos[i];
            Color color = tiene ? DatosMundo.Todos[i].Acento : Color.FromArgb(70, 60, 100);
            Artistas.DibujarFragmento(g, x, 108, 10, color, MathF.Sin(Tiempo * 2 + i) * 10, tiene);
        }
    }

    private void DibujarDatosJugador(Graphics g)
    {
        RectangleF panel = new RectangleF(30, 26, 270, 64);
        Dibujo.Panel(g, panel, 14, Paleta.PanelOscuro, Color.FromArgb(140, 150, 110, 255), 1.5f);
        using SolidBrush letra = new SolidBrush(Paleta.Blanco);
        g.DrawString(partida.Nombre, Paleta.FuenteNegrita, letra, panel.X + 16, panel.Y + 8);
        letra.Color = Paleta.Lavanda;
        g.DrawString("Nivel " + partida.Nivel + "   ·   " + partida.Pociones + " pociones", Paleta.FuenteChica, letra, panel.X + 16, panel.Y + 34);

        RectangleF gemas = new RectangleF(1100, 26, 150, 64);
        Dibujo.Panel(g, gemas, 14, Paleta.PanelOscuro, Color.FromArgb(140, 150, 110, 255), 1.5f);
        Artistas.IconoGema(g, gemas.X + 32, gemas.Y + 32, 13);
        letra.Color = Paleta.Blanco;
        g.DrawString(partida.Gemas.ToString(), Paleta.FuenteNumero, letra, gemas.X + 54, gemas.Y + 15);
    }

    private void DibujarTarjeta(Graphics g, int i)
    {
        DatosMundo datos = DatosMundo.Todos[i];
        bool disponible = partida.MundoDisponible(i);
        bool completo = partida.Fragmentos[i];
        float r = realce[i];

        RectangleF t = tarjetas[i];
        t.Y -= 8 * r; // se "levanta" al seleccionarla

        // Brillo alrededor de la tarjeta seleccionada
        if (r > 0.05f)
        {
            for (int k = 3; k >= 1; k--)
            {
                Dibujo.Panel(g, RectangleF.Inflate(t, k * 5, k * 5), 22 + k * 5,
                             Dibujo.ConAlfa(datos.Acento, (int)(22 * r * (4 - k) / 3f)), Color.Empty);
            }
        }

        Dibujo.Panel(g, t, 20, Color.FromArgb(240, 16, 12, 34),
                     Dibujo.Mezclar(Color.FromArgb(120, 120, 100, 200), datos.Acento, r), 1.5f + r * 1.5f);

        // Imagen con esquinas de arriba redondeadas
        RectangleF zonaImagen = new RectangleF(t.X + 10, t.Y + 10, t.Width - 20, AltoImagen);
        GraphicsState estado = g.Save();
        using (GraphicsPath recorte = Dibujo.Redondeado(zonaImagen, 14))
        {
            g.SetClip(recorte, CombineMode.Intersect);
        }
        Bitmap imagen = Ilustraciones.TarjetaMundo(i, (int)zonaImagen.Width, (int)zonaImagen.Height);
        float zoom = 1f + 0.04f * r; // pequeño acercamiento
        float anchoZoom = zonaImagen.Width * zoom, altoZoom = zonaImagen.Height * zoom;
        g.DrawImage(imagen, zonaImagen.X - (anchoZoom - zonaImagen.Width) / 2, zonaImagen.Y - (altoZoom - zonaImagen.Height) / 2, anchoZoom, altoZoom);
        if (!disponible)
        {
            using SolidBrush oscuro = new SolidBrush(Color.FromArgb(190, 6, 4, 14));
            g.FillRectangle(oscuro, zonaImagen);
        }
        g.Restore(estado);

        // Textos
        using SolidBrush letra = new SolidBrush(Paleta.Blanco);
        g.DrawString(datos.Nombre, Paleta.FuenteSubtitulo, letra, t.X + 20, t.Y + AltoImagen + 22);
        letra.Color = Paleta.Gris;
        g.DrawString(datos.Descripcion, Paleta.FuenteChica, letra, t.X + 20, t.Y + AltoImagen + 52);

        // Peligro (diamantes)
        letra.Color = Paleta.Gris;
        g.DrawString("PELIGRO", Paleta.FuenteChicaNegrita, letra, t.Right - 150, t.Y + AltoImagen + 26);
        for (int k = 0; k < 4; k++)
        {
            Color color = k < datos.Peligro ? Paleta.Rojo : Color.FromArgb(70, 60, 90);
            Dibujo.Diamante(g, t.Right - 76 + k * 16, t.Y + AltoImagen + 35, 6, color);
        }

        // Estado: completado o bloqueado
        if (completo)
        {
            RectangleF sello = new RectangleF(t.Right - 196, t.Y + 20, 176, 34);
            Dibujo.Panel(g, sello, 17, Color.FromArgb(220, 30, 24, 10), Paleta.Oro, 1.5f);
            Artistas.IconoCheck(g, sello.X + 20, sello.Y + 17, 9, Paleta.Oro);
            letra.Color = Paleta.Oro;
            g.DrawString("FRAGMENTO", Paleta.FuenteChicaNegrita, letra, sello.X + 38, sello.Y + 8);
            Artistas.DibujarFragmento(g, sello.Right - 22, sello.Y + 17, 9, datos.Acento, Tiempo * 40, true);
        }
        if (!disponible)
        {
            float cx = zonaImagen.X + zonaImagen.Width / 2, cy = zonaImagen.Y + zonaImagen.Height / 2;
            Artistas.IconoCandado(g, cx, cy - 6, 22, Paleta.Lavanda);
            Dibujo.TextoCentrado(g, "Reúne los 3 primeros fragmentos", Paleta.FuenteChicaNegrita, Paleta.Lavanda, cx, cy + 30);
        }
    }

    // ---------------- ENTRADA ----------------
    public override void TeclaPresionada(Keys tecla)
    {
        switch (tecla)
        {
            case Keys.Left:
            case Keys.A: if (seleccion % 2 == 1) seleccion--; break;
            case Keys.Right:
            case Keys.D: if (seleccion % 2 == 0) seleccion++; break;
            case Keys.Up:
            case Keys.W: if (seleccion >= 2) seleccion -= 2; break;
            case Keys.Down:
            case Keys.S: if (seleccion < 2) seleccion += 2; break;
            case Keys.Enter:
            case Keys.Space: Viajar(seleccion); break;
            case Keys.Escape:
                partida.Guardar();
                Juego.CambiarEscena(new EscenaMenu(Juego));
                break;
        }
    }

    public override void Clic(PointF punto)
    {
        for (int i = 0; i < 4; i++)
        {
            if (tarjetas[i].Contains(punto)) Viajar(i);
        }
    }

    private void Viajar(int indice)
    {
        if (!partida.MundoDisponible(indice))
        {
            aviso = "El Abismo está sellado. Recupera los otros 3 fragmentos.";
            tiempoAviso = 2.2f;
            Sonido.Reproducir(TipoSonido.Error);
            return;
        }
        Sonido.Reproducir(TipoSonido.Portal);
        Juego.CambiarEscena(new EscenaAventura(Juego, indice));
    }
}
