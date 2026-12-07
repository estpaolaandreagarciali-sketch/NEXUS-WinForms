using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  MENÚ PRINCIPAL (como el diseño: héroe a la izquierda,
//  logo NEXUS, nombre del jugador e INICIAR AVENTURA).
// ============================================================
public class EscenaMenu : Escena
{
    private const int BotonIniciar = 0;
    private const int BotonContinuar = 1;
    private const int BotonConfiguracion = 2;
    private const int BotonSalir = 3;
    private const int MaximoLetras = 12;

    private readonly Boton[] botones;
    private readonly List<Mariposa> mariposas = new List<Mariposa>();
    private readonly Partida guardada;
    private int seleccion = BotonIniciar;
    private string nombre = "";
    private float tiempoError; // > 0 mientras se muestra el error del nombre

    private const float CentroX = 870;
    private static readonly RectangleF CajaNombre = new RectangleF(660, 352, 420, 92);

    public EscenaMenu(FormJuego juego) : base(juego)
    {
        if (Partida.HayGuardado()) guardada = Partida.Cargar();

        botones = new Boton[4];
        botones[BotonIniciar] = new Boton("INICIAR AVENTURA", new RectangleF(660, 470, 420, 72), EstiloBoton.Principal);
        botones[BotonContinuar] = new Boton("", new RectangleF(700, 560, 340, 46), EstiloBoton.Secundario);
        botones[BotonConfiguracion] = new Boton("CONFIGURACIÓN", new RectangleF(676, 628, 230, 40), EstiloBoton.Texto);
        botones[BotonSalir] = new Boton("SALIR", new RectangleF(920, 628, 140, 40), EstiloBoton.Texto);
        botones[BotonConfiguracion].Icono = IconoBoton.Engranaje;
        botones[BotonSalir].Icono = IconoBoton.Salida;

        if (guardada != null)
        {
            botones[BotonContinuar].Texto = "CONTINUAR: " + guardada.Nombre + "  (" + guardada.CantidadFragmentos + "/4)";
        }
        else
        {
            botones[BotonContinuar].Visible = false;
            botones[BotonConfiguracion].Area = new RectangleF(676, 580, 230, 40);
            botones[BotonSalir].Area = new RectangleF(920, 580, 140, 40);
        }

        for (int i = 0; i < 22; i++) mariposas.Add(Mariposa.Crear());
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        tiempoError -= dt;
        seleccion = ActualizarBotones(botones, seleccion, dt);
        foreach (Mariposa m in mariposas) m.Actualizar(dt);
    }

    // ---------------- DIBUJO ----------------
    public override void Dibujar(Graphics g)
    {
        g.DrawImage(Ilustraciones.FondoMenu(), 0, 0, FormJuego.Ancho, FormJuego.Alto);
        DibujarNiebla(g);

        // Héroe sobre la roca, con su luz
        Dibujo.Resplandor(g, 340, 470, 230, Color.FromArgb(150, 120, 255), 70);
        Artistas.DibujarHeroe(g, 335, 592, 4.6f, 1, Tiempo, false);

        foreach (Mariposa m in mariposas) m.Dibujar(g);

        // Emblema detrás del logo
        float giro = Tiempo * 0.15f;
        using (Pen aro = new Pen(Color.FromArgb(60, 200, 180, 255), 2f))
        {
            g.DrawEllipse(aro, CentroX - 130, 75, 260, 260);
            g.DrawArc(aro, CentroX - 150, 55, 300, 300, giro * 57.3f, 120);
            g.DrawArc(aro, CentroX - 150, 55, 300, 300, giro * 57.3f + 180, 120);
        }
        Dibujo.Estrella(g, CentroX, 200, 160, 7, Color.FromArgb(60, 210, 190, 255), MathF.PI / 2);
        Dibujo.Resplandor(g, CentroX, 40, 26, Paleta.Lavanda, 160);
        Dibujo.Estrella(g, CentroX, 40, 18, 3, Paleta.Blanco, MathF.PI / 2);

        float pulso = 0.8f + 0.2f * MathF.Sin(Tiempo * 2f);
        Dibujo.TextoBrillante(g, "NEXUS", Paleta.FuenteLogo, Paleta.Blanco, Paleta.MoradoClaro, CentroX, 120, pulso);
        EscenaIntro.DibujarSubtitulo(g, "EL REINO TE ESPERA", CentroX, 300, 1f);

        DibujarCajaNombre(g);
        foreach (Boton b in botones) b.Dibujar(g, Tiempo);

        // Separador entre Configuración y Salir
        RectangleF config = botones[BotonConfiguracion].Area;
        using (Pen separador = new Pen(Color.FromArgb(120, 200, 180, 255), 1.5f))
        {
            g.DrawLine(separador, 912, config.Y + 8, 912, config.Bottom - 8);
        }

        Dibujo.TextoCentrado(g, "Flechas para elegir  ·  ENTER para aceptar  ·  F11 pantalla completa",
                             Paleta.FuenteChica, Color.FromArgb(130, 200, 190, 255), 640, 694);
    }

    private void DibujarNiebla(Graphics g)
    {
        using SolidBrush niebla = new SolidBrush(Color.FromArgb(22, 180, 160, 255));
        for (int i = 0; i < 4; i++)
        {
            float x = ((Tiempo * (14 + i * 6) + i * 340) % 1700) - 300;
            g.FillEllipse(niebla, x, 600 + i * 22, 520, 90);
        }
    }

    private void DibujarCajaNombre(Graphics g)
    {
        // Tiembla un poco si hay error
        float temblor = tiempoError > 0 ? MathF.Sin(Tiempo * 60f) * 6f * Math.Min(1f, tiempoError) : 0f;
        RectangleF caja = CajaNombre;
        caja.X += temblor;

        Dibujo.PanelDegradado(g, caja, 14, Color.FromArgb(220, 46, 26, 110), Color.FromArgb(220, 20, 10, 56),
                              Color.FromArgb(200, 190, 160, 255), 2f);
        Dibujo.Diamante(g, caja.X - 14, caja.Y + caja.Height / 2, 8, Paleta.Lavanda);
        Dibujo.Diamante(g, caja.Right + 14, caja.Y + caja.Height / 2, 8, Paleta.Lavanda);
        Dibujo.TextoCentrado(g, "NOMBRE DEL JUGADOR", Paleta.FuenteChicaNegrita, Paleta.Lavanda, caja.X + caja.Width / 2, caja.Y + 10);

        RectangleF campo = new RectangleF(caja.X + 24, caja.Y + 38, caja.Width - 48, 40);
        Color borde = tiempoError > 0 ? Paleta.Rojo : Color.FromArgb(150, 170, 140, 255);
        Dibujo.Panel(g, campo, 10, Color.FromArgb(230, 10, 6, 28), borde, 1.5f);

        using SolidBrush letra = new SolidBrush(Color.White);
        if (nombre.Length == 0)
        {
            letra.Color = Color.FromArgb(140, 200, 190, 255);
            g.DrawString("Escribe tu nombre...", Paleta.FuenteNormal, letra, campo.X + 14, campo.Y + 8);
        }
        else
        {
            g.DrawString(nombre, Paleta.FuenteNormal, letra, campo.X + 14, campo.Y + 8);
        }

        // Cursor que parpadea
        if ((int)(Tiempo * 2) % 2 == 0)
        {
            float ancho = nombre.Length == 0 ? 0 : g.MeasureString(nombre, Paleta.FuenteNormal).Width - 6;
            using Pen cursor = new Pen(Paleta.Lavanda, 2f);
            g.DrawLine(cursor, campo.X + 16 + ancho, campo.Y + 10, campo.X + 16 + ancho, campo.Bottom - 10);
        }

        if (tiempoError > 0)
        {
            Dibujo.TextoCentrado(g, "Escribe tu nombre para comenzar", Paleta.FuenteChicaNegrita, Paleta.Rojo,
                                 caja.X + caja.Width / 2, caja.Bottom + 2);
        }
    }

    // ---------------- ENTRADA ----------------
    public override void CaracterEscrito(char caracter)
    {
        if (caracter == '\b')
        {
            if (nombre.Length > 0) nombre = nombre.Substring(0, nombre.Length - 1);
            return;
        }
        if ((char.IsLetterOrDigit(caracter) || caracter == ' ') && nombre.Length < MaximoLetras)
        {
            nombre += char.ToUpper(caracter);
        }
    }

    public override void TeclaPresionada(Keys tecla)
    {
        switch (tecla)
        {
            case Keys.Up:
                seleccion = MoverSeleccion(botones, seleccion, -1);
                Sonido.Reproducir(TipoSonido.Clic);
                break;
            case Keys.Down:
            case Keys.Tab:
                seleccion = MoverSeleccion(botones, seleccion, 1);
                Sonido.Reproducir(TipoSonido.Clic);
                break;
            case Keys.Enter:
                Activar(seleccion);
                break;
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
            case BotonIniciar:
                if (nombre.Trim().Length == 0)
                {
                    tiempoError = 1.6f;
                    Sonido.Reproducir(TipoSonido.Error);
                    return;
                }
                Juego.Partida = new Partida();
                Juego.Partida.Nombre = nombre.Trim();
                if (!Juego.Partida.Guardar())
                {
                    Juego.Partida = null;
                    return;
                }
                Sonido.Reproducir(TipoSonido.Portal);
                Juego.CambiarEscena(new EscenaMundos(Juego));
                break;

            case BotonContinuar:
                if (guardada == null) return;
                Juego.Partida = guardada;
                Sonido.Reproducir(TipoSonido.Portal);
                Juego.CambiarEscena(new EscenaMundos(Juego));
                break;

            case BotonConfiguracion:
                Sonido.Reproducir(TipoSonido.Clic);
                Juego.CambiarEscena(new EscenaConfiguracion(Juego));
                break;

            case BotonSalir:
                Juego.Salir();
                break;
        }
    }
}
