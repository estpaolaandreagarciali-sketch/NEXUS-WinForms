using NexusV2.Graficos;

namespace NexusV2.Interfaz;

public enum EstiloBoton
{
    Principal,   // grande, morado y brillante (INICIAR AVENTURA)
    Secundario,  // panel oscuro con borde lila
    Texto        // solo texto con icono (Configuración, Salir)
}

public enum IconoBoton { Ninguno, Engranaje, Salida }

// ============================================================
//  BOTÓN dibujado a mano. Se ilumina cuando el mouse pasa
//  encima o cuando se elige con las flechas del teclado.
// ============================================================
public class Boton
{
    public string Texto;
    public RectangleF Area;
    public EstiloBoton Estilo;
    public IconoBoton Icono = IconoBoton.Ninguno;
    public bool Visible = true;
    public bool Seleccionado;

    private float brillo; // 0 = normal, 1 = seleccionado (cambia suave)

    public Boton(string texto, RectangleF area, EstiloBoton estilo)
    {
        Texto = texto;
        Area = area;
        Estilo = estilo;
    }

    public bool Contiene(PointF punto)
    {
        return Visible && Area.Contains(punto);
    }

    public void Actualizar(float dt)
    {
        float objetivo = Seleccionado ? 1f : 0f;
        if (brillo < objetivo) brillo = Math.Min(objetivo, brillo + dt * 6f);
        if (brillo > objetivo) brillo = Math.Max(objetivo, brillo - dt * 6f);
    }

    public void Dibujar(Graphics g, float tiempo)
    {
        if (!Visible) return;
        switch (Estilo)
        {
            case EstiloBoton.Principal: DibujarPrincipal(g, tiempo); break;
            case EstiloBoton.Secundario: DibujarSecundario(g); break;
            default: DibujarTexto(g); break;
        }
    }

    private void DibujarPrincipal(Graphics g, float tiempo)
    {
        float pulso = 0.5f + 0.5f * MathF.Sin(tiempo * 3f);
        RectangleF r = Area;
        float cy = r.Y + r.Height / 2;

        // Brillo exterior
        for (int i = 3; i >= 1; i--)
        {
            RectangleF halo = RectangleF.Inflate(r, i * 4, i * 4);
            int alfa = (int)((18 + brillo * 22 + pulso * 8) * (4 - i) / 3f);
            Dibujo.Panel(g, halo, 16 + i * 4, Color.FromArgb(alfa, 160, 110, 255), Color.Empty);
        }

        Color arriba = Dibujo.Mezclar(Color.FromArgb(124, 76, 255), Color.FromArgb(160, 120, 255), brillo);
        Color abajo = Dibujo.Mezclar(Color.FromArgb(62, 26, 168), Color.FromArgb(90, 50, 210), brillo);
        Dibujo.PanelDegradado(g, r, 14, arriba, abajo, Color.FromArgb(230, 215, 200, 255), 2f);

        // Línea interior decorativa
        Dibujo.Panel(g, RectangleF.Inflate(r, -6, -6), 10, Color.Empty, Color.FromArgb(90, 255, 255, 255), 1f);

        // Diamantes a los lados
        float separacion = 18 + brillo * 6;
        Dibujo.Diamante(g, r.X - separacion, cy, 10, Paleta.Lavanda);
        Dibujo.Diamante(g, r.Right + separacion, cy, 10, Paleta.Lavanda);
        Dibujo.Diamante(g, r.X - separacion - 16, cy, 4, Dibujo.ConAlfa(Paleta.Lavanda, 160));
        Dibujo.Diamante(g, r.Right + separacion + 16, cy, 4, Dibujo.ConAlfa(Paleta.Lavanda, 160));

        using SolidBrush letra = new SolidBrush(Color.White);
        g.DrawString(Texto, Paleta.FuenteBoton, letra, r, Dibujo.CentroTotal);
    }

    private void DibujarSecundario(Graphics g)
    {
        Color relleno = Dibujo.Mezclar(Color.FromArgb(200, 22, 14, 52), Color.FromArgb(230, 60, 36, 140), brillo);
        Color borde = Dibujo.Mezclar(Color.FromArgb(150, 150, 110, 255), Paleta.Lavanda, brillo);
        Dibujo.Panel(g, Area, 12, relleno, borde, 1.5f + brillo);

        if (brillo > 0.05f)
        {
            Dibujo.Diamante(g, Area.X + 18, Area.Y + Area.Height / 2, 5 * brillo, Paleta.Lavanda);
        }
        using SolidBrush letra = new SolidBrush(Dibujo.Mezclar(Paleta.Lavanda, Color.White, brillo));
        g.DrawString(Texto, Paleta.FuenteBotonChico, letra, Area, Dibujo.CentroTotal);
    }

    private void DibujarTexto(Graphics g)
    {
        Color color = Dibujo.Mezclar(Paleta.Lavanda, Color.White, brillo);
        float cy = Area.Y + Area.Height / 2;
        SizeF medida = g.MeasureString(Texto, Paleta.FuenteBotonChico);
        float anchoIcono = Icono == IconoBoton.Ninguno ? 0 : 30;
        float inicio = Area.X + (Area.Width - medida.Width - anchoIcono) / 2;

        if (brillo > 0.05f)
        {
            Dibujo.Resplandor(g, Area.X + Area.Width / 2, cy, Area.Width * 0.6f, Paleta.MoradoClaro, (int)(70 * brillo));
        }
        if (Icono == IconoBoton.Engranaje) Artistas.IconoEngranaje(g, inicio + 11, cy, 11, color);
        if (Icono == IconoBoton.Salida) Artistas.IconoSalida(g, inicio + 11, cy, 10, color);

        using SolidBrush letra = new SolidBrush(color);
        g.DrawString(Texto, Paleta.FuenteBotonChico, letra, inicio + anchoIcono, cy - medida.Height / 2);
    }
}
