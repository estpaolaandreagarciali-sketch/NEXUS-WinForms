using NexusV2.Graficos;

namespace NexusV2.Interfaz;

// ============================================================
//  MARIPOSA DE LUZ: decoración que vuela por los menús.
// ============================================================
public class Mariposa
{
    public float X, Y, VX, VY, Fase, Tam;
    public Color Color;

    public static Mariposa Crear()
    {
        Random r = Random.Shared;
        Mariposa m = new Mariposa();
        m.X = r.Next(FormJuego.Ancho);
        m.Y = r.Next(FormJuego.Alto);
        m.VX = (float)(r.NextDouble() - 0.5) * 50;
        m.VY = (float)(r.NextDouble() - 0.5) * 30;
        m.Fase = (float)r.NextDouble() * 10;
        m.Tam = 5 + (float)r.NextDouble() * 9;
        m.Color = r.Next(3) == 0 ? Color.FromArgb(150, 230, 255) : Color.FromArgb(200, 170, 255);
        return m;
    }

    public void Actualizar(float dt)
    {
        Random r = Random.Shared;
        Fase += dt * 10f;

        // Cambia un poco de dirección al azar (vuelo nervioso).
        VX += (float)(r.NextDouble() - 0.5) * 60 * dt;
        VY += (float)(r.NextDouble() - 0.5) * 60 * dt;
        VX = Math.Clamp(VX, -40, 40);
        VY = Math.Clamp(VY, -30, 30);

        X += VX * dt;
        Y += VY * dt + MathF.Sin(Fase * 0.3f) * 12 * dt;

        // Si sale por un lado, entra por el otro.
        if (X < -20) X = FormJuego.Ancho + 20;
        if (X > FormJuego.Ancho + 20) X = -20;
        if (Y < -20) Y = FormJuego.Alto + 20;
        if (Y > FormJuego.Alto + 20) Y = -20;
    }

    public void Dibujar(Graphics g)
    {
        Artistas.DibujarMariposa(g, X, Y, Tam, Fase, Color);
    }
}
