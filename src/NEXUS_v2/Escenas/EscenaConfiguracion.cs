using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  CONFIGURACIÓN: sonido, dificultad, pantalla completa
//  y la lista de controles del juego.
// ============================================================
public class EscenaConfiguracion : Escena
{
    private readonly Boton[] botones;
    private int seleccion;

    private readonly string[,] controles =
    {
        { "W A S D / Flechas", "Moverse" },
        { "ESPACIO / Clic izq.", "Golpe de luz" },
        { "K / Clic derecho", "Orbe de luz (15 maná)" },
        { "SHIFT", "Impulso (esquivar)" },
        { "E", "Abrir cofres, puertas y hablar" },
        { "Q", "Beber poción (+60 vida)" },
        { "M", "Mapa grande" },
        { "ESC / P", "Pausa" },
        { "F11", "Pantalla completa" }
    };

    public EscenaConfiguracion(FormJuego juego) : base(juego)
    {
        botones = new Boton[4];
        for (int i = 0; i < botones.Length; i++)
        {
            botones[i] = new Boton("", new RectangleF(110, 230 + i * 74, 440, 56), EstiloBoton.Secundario);
        }
        ActualizarTextos();
    }

    private void ActualizarTextos()
    {
        botones[0].Texto = "SONIDO:  " + (Configuracion.SonidoActivo ? "SÍ" : "NO");
        botones[1].Texto = "DIFICULTAD:  " + Configuracion.NombresDificultad[Configuracion.Dificultad];
        botones[2].Texto = "PANTALLA COMPLETA:  " + (Configuracion.PantallaCompleta ? "SÍ" : "NO");
        botones[3].Texto = "VOLVER";
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        seleccion = ActualizarBotones(botones, seleccion, dt);
    }

    public override void Dibujar(Graphics g)
    {
        g.DrawImage(Ilustraciones.FondoMenu(), 0, 0, FormJuego.Ancho, FormJuego.Alto);
        using (SolidBrush velo = new SolidBrush(Color.FromArgb(150, 6, 3, 18)))
        {
            g.FillRectangle(velo, 0, 0, FormJuego.Ancho, FormJuego.Alto);
        }

        Dibujo.TextoBrillante(g, "CONFIGURACIÓN", Paleta.FuenteTitulo, Paleta.Blanco, Paleta.MoradoClaro, 640, 70, 1f);
        EscenaIntro.DibujarSubtitulo(g, "AJUSTA TU AVENTURA", 640, 140, 1f);

        foreach (Boton b in botones) b.Dibujar(g, Tiempo);
        Dibujo.TextoCentrado(g, "ENTER o clic para cambiar  ·  ESC para volver", Paleta.FuenteChica,
                             Color.FromArgb(150, 200, 190, 255), 330, 540);

        // Panel de controles
        RectangleF panel = new RectangleF(640, 220, 540, 400);
        Dibujo.Panel(g, panel, 18, Paleta.PanelOscuro, Color.FromArgb(150, 150, 110, 255), 1.5f);
        Dibujo.TextoCentrado(g, "CONTROLES", Paleta.FuenteSubtitulo, Paleta.Lavanda, panel.X + panel.Width / 2, panel.Y + 18);

        using SolidBrush tecla = new SolidBrush(Paleta.Oro);
        using SolidBrush accion = new SolidBrush(Paleta.Blanco);
        for (int i = 0; i < controles.GetLength(0); i++)
        {
            float y = panel.Y + 66 + i * 36;
            g.DrawString(controles[i, 0], Paleta.FuenteNegrita, tecla, panel.X + 30, y);
            g.DrawString(controles[i, 1], Paleta.FuenteNormal, accion, panel.X + 250, y);
        }
    }

    public override void TeclaPresionada(Keys tecla)
    {
        switch (tecla)
        {
            case Keys.Up: seleccion = MoverSeleccion(botones, seleccion, -1); break;
            case Keys.Down:
            case Keys.Tab: seleccion = MoverSeleccion(botones, seleccion, 1); break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Right:
            case Keys.Left: Activar(seleccion); break;
            case Keys.Escape: Volver(); break;
        }
    }

    public override void Clic(PointF punto)
    {
        int indice = BotonEn(botones, punto);
        if (indice >= 0) Activar(indice);
    }

    private void Activar(int indice)
    {
        switch (indice)
        {
            case 0: Configuracion.SonidoActivo = !Configuracion.SonidoActivo; break;
            case 1: Configuracion.Dificultad = (Configuracion.Dificultad + 1) % 3; break;
            case 2: Juego.AlternarPantallaCompleta(); break;
            case 3: Volver(); return;
        }
        ActualizarTextos();
        Sonido.Reproducir(TipoSonido.Clic);
    }

    private void Volver()
    {
        Sonido.Reproducir(TipoSonido.Clic);
        Juego.CambiarEscena(new EscenaMenu(Juego));
    }
}
