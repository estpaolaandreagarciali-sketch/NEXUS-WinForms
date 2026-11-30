using NexusV2.Entidades;
using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Mundo;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  FINAL: los 4 fragmentos vuelan al centro, se unen y el
//  NEXUS vuelve a brillar. Luego se muestran las estadísticas.
// ============================================================
public class EscenaFinal : Escena
{
    private const float Union = 3.2f; // segundo en que se unen los fragmentos
    private readonly Partida partida;
    private readonly List<Particula> particulas = new List<Particula>();
    private readonly List<Mariposa> mariposas = new List<Mariposa>();
    private bool unido;

    public EscenaFinal(FormJuego juego) : base(juego)
    {
        partida = juego.Partida;
        for (int i = 0; i < 30; i++) mariposas.Add(Mariposa.Crear());
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        if (!unido && Tiempo >= Union)
        {
            unido = true;
            Sonido.Reproducir(TipoSonido.Nivel);
            Efectos.Explosion(particulas, 640, 250, Paleta.Lavanda, 140, 520);
            Efectos.Anillo(particulas, 640, 250, Paleta.Cian, 60, 420);
        }
        for (int i = particulas.Count - 1; i >= 0; i--)
        {
            particulas[i].Actualizar(dt);
            if (!particulas[i].Viva) particulas.RemoveAt(i);
        }
        foreach (Mariposa m in mariposas) m.Actualizar(dt);
    }

    public override void Dibujar(Graphics g)
    {
        g.DrawImage(Ilustraciones.FondoMenu(), 0, 0, FormJuego.Ancho, FormJuego.Alto);
        float luz = unido ? Math.Min(1f, (Tiempo - Union) / 1.5f) : 0f;
        using (SolidBrush velo = new SolidBrush(Color.FromArgb((int)(170 - 110 * luz), 4, 2, 14)))
        {
            g.FillRectangle(velo, 0, 0, FormJuego.Ancho, FormJuego.Alto);
        }
        if (unido) foreach (Mariposa m in mariposas) m.Dibujar(g);

        if (!unido)
        {
            // Los fragmentos giran y se acercan al centro
            float avance = Math.Clamp(Tiempo / Union, 0f, 1f);
            float suave = avance * avance;
            for (int i = 0; i < 4; i++)
            {
                float angulo = i * MathF.PI / 2 + Tiempo * (1 + avance * 4);
                float distancia = 260 * (1 - suave);
                float x = 640 + MathF.Cos(angulo) * distancia;
                float y = 250 + MathF.Sin(angulo) * distancia * 0.7f;
                Artistas.DibujarFragmento(g, x, y, 26, DatosMundo.Todos[i].Acento, Tiempo * 90 + i * 40, true);
            }
        }
        else
        {
            // El Nexus restaurado con rayos que giran
            using (Pen rayo = new Pen(Color.FromArgb((int)(70 * luz), 230, 220, 255), 6f))
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = Tiempo * 0.4f + i * MathF.PI / 6;
                    g.DrawLine(rayo, 640, 250, 640 + MathF.Cos(a) * 700, 250 + MathF.Sin(a) * 700);
                }
            }
            Dibujo.Resplandor(g, 640, 250, 220 + MathF.Sin(Tiempo * 2) * 20, Paleta.MoradoClaro, 200);
            Artistas.DibujarFragmento(g, 640, 250, 70 + MathF.Sin(Tiempo * 2) * 4, Paleta.Lavanda, MathF.Sin(Tiempo) * 8, true);
        }

        using (SolidBrush pincel = new SolidBrush(Color.White))
        {
            foreach (Particula p in particulas)
            {
                pincel.Color = Dibujo.ConAlfa(p.Color, (int)(255 * (1 - p.Progreso)));
                g.FillEllipse(pincel, p.X - p.Tam, p.Y - p.Tam, p.Tam * 2, p.Tam * 2);
            }
        }

        if (!unido) return;

        float texto = Math.Clamp((Tiempo - Union - 0.8f) / 1f, 0f, 1f);
        Dibujo.TextoBrillante(g, "EL NEXUS HA SIDO RESTAURADO", Paleta.FuenteTitulo,
                              Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * texto)), Paleta.MoradoClaro, 640, 380, texto);
        Dibujo.TextoSombra(g, "Gracias, " + partida.Nombre + ". Los cuatro mundos vuelven a brillar.", Paleta.FuenteDialogo,
                           Dibujo.ConAlfa(Paleta.Lavanda, (int)(255 * texto)), 640, 444);

        float datos = Math.Clamp((Tiempo - Union - 2f) / 1f, 0f, 1f);
        if (datos > 0)
        {
            RectangleF panel = new RectangleF(390, 500, 500, 150);
            Dibujo.Panel(g, panel, 18, Color.FromArgb((int)(210 * datos), 14, 10, 34), Dibujo.ConAlfa(Paleta.MoradoClaro, (int)(200 * datos)), 1.5f);
            int minutos = (int)(partida.SegundosJugados / 60);
            int segundos = (int)(partida.SegundosJugados % 60);
            string[] lineas =
            {
                "Nivel alcanzado:  " + partida.Nivel,
                "Gemas reunidas:  " + partida.Gemas,
                "Criaturas vencidas:  " + partida.EnemigosDerrotados + "     Caídas:  " + partida.Caidas,
                "Tiempo de juego:  " + minutos + " min " + segundos + " s"
            };
            for (int i = 0; i < lineas.Length; i++)
            {
                Dibujo.TextoCentrado(g, lineas[i], Paleta.FuenteNormal, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * datos)), 640, panel.Y + 16 + i * 31);
            }
        }

        if (Tiempo > Union + 3.5f)
        {
            float parpadeo = 0.5f + 0.5f * MathF.Sin(Tiempo * 4f);
            Dibujo.TextoCentrado(g, "ENTER para volver al menú", Paleta.FuenteSubtitulo,
                                 Dibujo.ConAlfa(Paleta.Lavanda, (int)(120 + 135 * parpadeo)), 640, 670);
        }
    }

    private void Terminar()
    {
        if (Tiempo < Union + 3.5f) return;
        partida.Guardar();
        Juego.CambiarEscena(new EscenaMenu(Juego));
    }

    public override void TeclaPresionada(Keys tecla)
    {
        if (tecla == Keys.Enter || tecla == Keys.Escape || tecla == Keys.Space) Terminar();
    }

    public override void Clic(PointF punto) { Terminar(); }
}
