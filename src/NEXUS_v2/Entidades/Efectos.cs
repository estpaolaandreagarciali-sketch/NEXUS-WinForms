namespace NexusV2.Entidades;

// ============================================================
//  PARTÍCULA: un puntito de luz que se mueve y se apaga.
//  Muchas partículas juntas forman explosiones, chispas y magia.
// ============================================================
public class Particula
{
    public float X, Y, VX, VY;
    public float Vida, VidaMax;
    public float Tam;
    public float Gravedad;
    public float Friccion = 1f;   // 1 = no frena, 0.9 = frena rápido
    public Color Color;

    public bool Viva { get { return Vida > 0; } }

    // 0 al nacer, 1 al desaparecer
    public float Progreso { get { return 1f - Vida / VidaMax; } }

    public static Particula Crear(float x, float y, float vx, float vy, float vida, float tam, Color color)
    {
        Particula p = new Particula();
        p.X = x;
        p.Y = y;
        p.VX = vx;
        p.VY = vy;
        p.Vida = vida;
        p.VidaMax = vida;
        p.Tam = tam;
        p.Color = color;
        return p;
    }

    public void Actualizar(float dt)
    {
        Vida -= dt;
        float freno = MathF.Pow(Friccion, dt * 60f);
        VX *= freno;
        VY *= freno;
        VY += Gravedad * dt;
        X += VX * dt;
        Y += VY * dt;
    }
}

// ============================================================
//  TEXTO FLOTANTE: números de daño, "+XP", avisos cortos.
// ============================================================
public class TextoFlotante
{
    public string Texto;
    public float X, Y;
    public Color Color;
    public float Vida = 1.1f;
    public bool Grande;

    public TextoFlotante(string texto, float x, float y, Color color, bool grande)
    {
        Texto = texto;
        X = x;
        Y = y;
        Color = color;
        Grande = grande;
    }
}

// ============================================================
//  PROYECTIL: orbes de luz (jugador) o de sombra (enemigos).
// ============================================================
public class Proyectil
{
    public float X, Y, VX, VY;
    public float Radio;
    public int Danio;
    public bool DelJugador;
    public float Vida = 3f;
    public Color Color;

    public Proyectil(float x, float y, float vx, float vy, float radio, int danio, bool delJugador, Color color)
    {
        X = x;
        Y = y;
        VX = vx;
        VY = vy;
        Radio = radio;
        Danio = danio;
        DelJugador = delJugador;
        Color = color;
        if (delJugador) Vida = 1.3f;
    }
}

// ============================================================
//  EFECTOS: crea grupos de partículas con una sola línea.
// ============================================================
public static class Efectos
{
    private const int Maximo = 900;

    private static float Azar() { return (float)Random.Shared.NextDouble(); }

    public static void Chispas(List<Particula> lista, float x, float y, Color color, int cantidad, float velocidad)
    {
        for (int i = 0; i < cantidad && lista.Count < Maximo; i++)
        {
            float angulo = Azar() * MathF.PI * 2;
            float rapidez = velocidad * (0.3f + Azar() * 0.7f);
            Particula p = Particula.Crear(x, y, MathF.Cos(angulo) * rapidez, MathF.Sin(angulo) * rapidez,
                                          0.25f + Azar() * 0.35f, 2f + Azar() * 3f, color);
            p.Friccion = 0.9f;
            lista.Add(p);
        }
    }

    public static void Explosion(List<Particula> lista, float x, float y, Color color, int cantidad, float velocidad)
    {
        Chispas(lista, x, y, color, cantidad, velocidad);
        Chispas(lista, x, y, Color.White, cantidad / 3, velocidad * 0.6f);
        for (int i = 0; i < cantidad / 3 && lista.Count < Maximo; i++)
        {
            float angulo = Azar() * MathF.PI * 2;
            float rapidez = velocidad * 0.4f * Azar();
            Particula p = Particula.Crear(x, y, MathF.Cos(angulo) * rapidez, MathF.Sin(angulo) * rapidez,
                                          0.6f + Azar() * 0.5f, 5f + Azar() * 6f, color);
            p.Friccion = 0.93f;
            lista.Add(p);
        }
    }

    // Un aro de partículas que se abre (al subir de nivel).
    public static void Anillo(List<Particula> lista, float x, float y, Color color, int cantidad, float velocidad)
    {
        for (int i = 0; i < cantidad && lista.Count < Maximo; i++)
        {
            float angulo = i * MathF.PI * 2 / cantidad;
            Particula p = Particula.Crear(x, y, MathF.Cos(angulo) * velocidad, MathF.Sin(angulo) * velocidad,
                                          0.7f, 4f, color);
            p.Friccion = 0.94f;
            lista.Add(p);
        }
    }

    // Partículas que suben (curación).
    public static void Subir(List<Particula> lista, float x, float y, Color color, int cantidad)
    {
        for (int i = 0; i < cantidad && lista.Count < Maximo; i++)
        {
            Particula p = Particula.Crear(x + (Azar() - 0.5f) * 40, y + (Azar() - 0.5f) * 30,
                                          (Azar() - 0.5f) * 20, -60 - Azar() * 80, 0.6f + Azar() * 0.5f,
                                          3f + Azar() * 3f, color);
            lista.Add(p);
        }
    }
}
