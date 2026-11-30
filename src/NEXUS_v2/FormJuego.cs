using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using NexusV2.Escenas;
using NexusV2.Nucleo;

namespace NexusV2;

// ============================================================
//  VENTANA DEL JUEGO
//  - Tiene un reloj que actualiza y redibuja unas 60 veces por segundo.
//  - Todo se dibuja en una pantalla "virtual" de 1280 x 720 que se
//    agranda para llenar la ventana (sin deformarse).
//  - Muestra UNA escena a la vez y hace un fundido a negro al cambiar.
// ============================================================
public class FormJuego : Form
{
    public const int Ancho = 1280;
    public const int Alto = 720;

    private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
    private readonly Stopwatch cronometro = new Stopwatch();
    private double tiempoAnterior;

    private Escena escenaActual;
    private Escena escenaSiguiente;
    private float fundido;          // 0 = se ve todo, 1 = pantalla negra
    private bool oscureciendo;

    private float escala = 1f;
    private float margenX, margenY;

    public PointF Mouse { get; private set; }
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Partida Partida { get; set; }

    public FormJuego()
    {
        Text = "NEXUS · El reino te espera";
        ClientSize = new Size(Ancho, Alto);
        MinimumSize = new Size(800, 480);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        KeyPreview = true;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        WindowState = FormWindowState.Maximized;

        escenaActual = new EscenaIntro(this);

        reloj.Interval = 15;
        reloj.Tick += Reloj_Tick;
        cronometro.Start();
        reloj.Start();
    }

    // ---------------- BUCLE DEL JUEGO ----------------
    private void Reloj_Tick(object sender, EventArgs e)
    {
        double ahora = cronometro.Elapsed.TotalSeconds;
        float dt = (float)(ahora - tiempoAnterior);
        tiempoAnterior = ahora;
        if (dt > 0.05f) dt = 0.05f; // evita saltos grandes si la PC se traba

        ActualizarFundido(dt);
        escenaActual.Actualizar(dt);
        Invalidate();
    }

    public void CambiarEscena(Escena nueva)
    {
        if (escenaSiguiente != null) return; // ya hay un cambio en curso
        escenaSiguiente = nueva;
        oscureciendo = true;
    }

    private void ActualizarFundido(float dt)
    {
        const float velocidad = 3.5f;
        if (oscureciendo)
        {
            fundido += dt * velocidad;
            if (fundido >= 1f)
            {
                fundido = 1f;
                oscureciendo = false;
                escenaActual = escenaSiguiente;
                escenaSiguiente = null;
                Entrada.Limpiar();
            }
        }
        else if (fundido > 0f)
        {
            fundido = Math.Max(0f, fundido - dt * velocidad);
        }
    }

    // ---------------- DIBUJO ----------------
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.Black);
        CalcularEscala();

        g.TranslateTransform(margenX, margenY);
        g.ScaleTransform(escala, escala);
        g.SetClip(new RectangleF(0, 0, Ancho, Alto));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        escenaActual.Dibujar(g);

        if (fundido > 0f)
        {
            using SolidBrush negro = new SolidBrush(Color.FromArgb((int)(fundido * 255), 0, 0, 0));
            g.FillRectangle(negro, 0, 0, Ancho, Alto);
        }
    }

    private void CalcularEscala()
    {
        float escalaX = ClientSize.Width / (float)Ancho;
        float escalaY = ClientSize.Height / (float)Alto;
        escala = Math.Min(escalaX, escalaY);
        if (escala <= 0.01f) escala = 1f;
        margenX = (ClientSize.Width - Ancho * escala) / 2f;
        margenY = (ClientSize.Height - Alto * escala) / 2f;
    }

    // Convierte un punto de la ventana a la pantalla virtual 1280 x 720.
    private PointF AVirtual(Point p)
    {
        return new PointF((p.X - margenX) / escala, (p.Y - margenY) / escala);
    }

    // ---------------- TECLADO ----------------
    // Las flechas normalmente las usa Windows para mover el foco;
    // aquí las atrapamos para el juego.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys tecla = keyData & Keys.KeyCode;
        if (tecla == Keys.Up || tecla == Keys.Down || tecla == Keys.Left || tecla == Keys.Right || tecla == Keys.Tab)
        {
            TeclaAbajo(tecla);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.F11)
        {
            AlternarPantallaCompleta();
            return;
        }
        TeclaAbajo(e.KeyCode);
    }

    private void TeclaAbajo(Keys tecla)
    {
        bool yaEstaba = Entrada.EstaPresionada(tecla);
        Entrada.Presionar(tecla);
        // Solo avisamos a la escena la PRIMERA vez (no al mantenerla).
        if (yaEstaba || escenaSiguiente != null) return;
        escenaActual.TeclaPresionada(tecla);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        Entrada.Soltar(e.KeyCode);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (escenaSiguiente == null) escenaActual.CaracterEscrito(e.KeyChar);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Entrada.Limpiar(); // si cambias de ventana, se "sueltan" las teclas
    }

    // ---------------- MOUSE ----------------
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Mouse = AVirtual(e.Location);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Mouse = AVirtual(e.Location);
        if (escenaSiguiente != null) return;
        if (e.Button == MouseButtons.Left) escenaActual.Clic(Mouse);
        if (e.Button == MouseButtons.Right) escenaActual.ClicDerecho(Mouse);
    }

    // ---------------- VENTANA ----------------
    public void AlternarPantallaCompleta()
    {
        Configuracion.PantallaCompleta = !Configuracion.PantallaCompleta;
        if (Configuracion.PantallaCompleta)
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal; // necesario para tapar la barra de tareas
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Maximized;
        }
    }

    public void Salir()
    {
        reloj.Stop();
        Close();
    }
}
