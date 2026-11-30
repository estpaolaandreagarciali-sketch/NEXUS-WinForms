using NexusV2.Entidades;
using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  INTRO ANIMADA
//  1) Luces que vuelan hacia el centro.
//  2) Aparece el logo NEXUS brillando.
//  3) La historia se cuenta línea por línea.
//  Cualquier tecla adelanta la intro; al final va al menú.
// ============================================================
public class EscenaIntro : Escena
{
    private readonly List<Particula> luces = new List<Particula>();
    private readonly List<Mariposa> mariposas = new List<Mariposa>();
    private readonly string[] historia =
    {
        "Hace mil años, el NEXUS unía cuatro mundos con su luz.",
        "Una noche, la oscuridad del Abismo lo partió en cuatro fragmentos.",
        "Sin su luz, los mundos se apagan uno a uno...",
        "Solo un Portador de la Luz puede restaurarlo."
    };

    private const float InicioHistoria = 3.4f;
    private const float DuracionLinea = 2.8f;
    private float acumulado;
    private bool sonoLogo;

    private float FinIntro { get { return InicioHistoria + historia.Length * DuracionLinea; } }

    public EscenaIntro(FormJuego juego) : base(juego)
    {
        for (int i = 0; i < 18; i++) mariposas.Add(Mariposa.Crear());
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);

        // Durante los primeros segundos nacen luces en los bordes que vuelan al centro.
        if (Tiempo < 2.6f)
        {
            acumulado += dt;
            while (acumulado > 0.012f)
            {
                acumulado -= 0.012f;
                CrearLuz();
            }
        }
        if (Tiempo > 2.2f && !sonoLogo)
        {
            sonoLogo = true;
            Sonido.Reproducir(TipoSonido.Portal);
        }

        for (int i = luces.Count - 1; i >= 0; i--)
        {
            luces[i].Actualizar(dt);
            if (!luces[i].Viva) luces.RemoveAt(i);
        }
        foreach (Mariposa m in mariposas) m.Actualizar(dt);
    }

    private void CrearLuz()
    {
        Random r = Random.Shared;
        float angulo = (float)(r.NextDouble() * Math.PI * 2);
        float distancia = 700 + r.Next(200);
        float x = 640 + MathF.Cos(angulo) * distancia;
        float y = 260 + MathF.Sin(angulo) * distancia * 0.6f;
        float vida = 1.1f + (float)r.NextDouble() * 0.4f;
        Color color = r.Next(2) == 0 ? Paleta.Lavanda : Paleta.Cian;
        Particula p = Particula.Crear(x, y, (640 - x) / vida, (260 - y) / vida, vida, 2 + (float)r.NextDouble() * 3, color);
        luces.Add(p);
    }

    public override void Dibujar(Graphics g)
    {
        // Fondo que aparece poco a poco
        g.Clear(Color.Black);
        float aparicion = Math.Clamp(Tiempo / 3f, 0f, 1f);
        g.DrawImage(Ilustraciones.FondoMenu(), 0, 0, FormJuego.Ancho, FormJuego.Alto);
        using (SolidBrush velo = new SolidBrush(Color.FromArgb((int)(255 - 150 * aparicion), 0, 0, 0)))
        {
            g.FillRectangle(velo, 0, 0, FormJuego.Ancho, FormJuego.Alto);
        }

        foreach (Mariposa m in mariposas) m.Dibujar(g);

        using (SolidBrush pincel = new SolidBrush(Color.White))
        {
            foreach (Particula p in luces)
            {
                float alfa = 1f - p.Progreso * 0.3f;
                pincel.Color = Dibujo.ConAlfa(p.Color, (int)(230 * alfa));
                g.FillEllipse(pincel, p.X - p.Tam, p.Y - p.Tam, p.Tam * 2, p.Tam * 2);
            }
        }

        // Emblema y logo
        float logo = Math.Clamp((Tiempo - 1.8f) / 1.2f, 0f, 1f);
        if (logo > 0)
        {
            Dibujo.Resplandor(g, 640, 260, 260 + 30 * MathF.Sin(Tiempo * 2), Paleta.MoradoClaro, (int)(120 * logo));
            Dibujo.Estrella(g, 640, 250, 190 * logo, 8, Dibujo.ConAlfa(Paleta.Lavanda, (int)(70 * logo)), MathF.PI / 2);
            Dibujo.TextoBrillante(g, "NEXUS", Paleta.FuenteLogo, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * logo)),
                                  Paleta.MoradoClaro, 640, 168, logo);
        }

        float sub = Math.Clamp((Tiempo - 2.8f) / 0.8f, 0f, 1f);
        if (sub > 0)
        {
            DibujarSubtitulo(g, "EL REINO TE ESPERA", 640, 318, sub);
        }

        // Historia: cada línea aparece, se queda y se desvanece.
        float t = Tiempo - InicioHistoria;
        if (t > 0 && t < historia.Length * DuracionLinea)
        {
            int linea = (int)(t / DuracionLinea);
            float dentro = t - linea * DuracionLinea;
            float alfa = Math.Min(1f, Math.Min(dentro / 0.5f, (DuracionLinea - dentro) / 0.5f));
            Dibujo.TextoSombra(g, historia[linea], Paleta.FuenteDialogo, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * alfa)), 640, 470);
        }

        if (Tiempo >= FinIntro)
        {
            float parpadeo = 0.5f + 0.5f * MathF.Sin(Tiempo * 4f);
            Dibujo.TextoSombra(g, "Presiona ENTER para comenzar", Paleta.FuenteSubtitulo,
                               Dibujo.ConAlfa(Paleta.Lavanda, (int)(120 + 135 * parpadeo)), 640, 480);
        }
        else
        {
            Dibujo.TextoCentrado(g, "Cualquier tecla para saltar", Paleta.FuenteChica, Color.FromArgb(110, 200, 190, 255), 640, 690);
        }
    }

    // "— EL REINO TE ESPERA —" con líneas y diamantes a los lados
    public static void DibujarSubtitulo(Graphics g, string texto, float cx, float y, float alfa)
    {
        Color color = Dibujo.ConAlfa(Paleta.Lavanda, (int)(255 * alfa));
        Dibujo.TextoCentrado(g, texto, Paleta.FuenteSubtitulo, color, cx, y);
        SizeF medida = g.MeasureString(texto, Paleta.FuenteSubtitulo);
        float mitad = medida.Width / 2 + 16;
        float ly = y + medida.Height / 2;
        using (Pen linea = new Pen(color, 1.5f))
        {
            g.DrawLine(linea, cx - mitad - 60, ly, cx - mitad, ly);
            g.DrawLine(linea, cx + mitad, ly, cx + mitad + 60, ly);
        }
        Dibujo.Diamante(g, cx - mitad - 66, ly, 5, color);
        Dibujo.Diamante(g, cx + mitad + 66, ly, 5, color);
    }

    private void Avanzar()
    {
        if (Tiempo < FinIntro)
        {
            Tiempo = FinIntro; // salta al final de la intro
            sonoLogo = true;
            luces.Clear();
            return;
        }
        Sonido.Reproducir(TipoSonido.Clic);
        Juego.CambiarEscena(new EscenaMenu(Juego));
    }

    public override void TeclaPresionada(Keys tecla) { Avanzar(); }

    public override void Clic(PointF punto) { Avanzar(); }
}
