using NexusV2.Nucleo;

namespace NexusV2.Entidades;

public enum TipoEnemigo
{
    Espectro,  // flota y lanza orbes desde lejos
    Golem,     // lento pero muy resistente
    Hongo,     // se acerca dando saltos
    Sombra     // rápido, a veces embiste
}

// ============================================================
//  ENEMIGO: datos de una criatura (o del jefe del mundo).
//  Su comportamiento está en EscenaAventura.ActualizarEnemigo.
// ============================================================
public class Enemigo
{
    public TipoEnemigo Tipo;
    public string Nombre;
    public bool EsJefe;
    public bool EsEsbirro;          // invocado por el jefe
    public Color Color;

    public float X, Y;
    public float Radio;
    public float Velocidad;
    public int Vida, VidaMax;
    public int Danio;
    public int XP;

    public bool Alerta;             // true = persigue al jugador
    public bool Despierto = true;   // el jefe empieza dormido
    public int MiraX = 1;

    // Temporizadores y movimiento
    public float Fase;              // para que cada uno se anime distinto
    public float Destello;          // > 0: brilla en blanco porque recibió daño
    public float RecargaDisparo;
    public float TiempoPatrulla;
    public float PatrullaX, PatrullaY;
    public float Salto;             // hongo: > 0 mientras está en el aire
    public float Carga;             // > 0 mientras embiste
    public float CargaX, CargaY;
    public float TiempoPatron;      // jefe: tiempo para el siguiente ataque
    public int Patron;
    public float EmpujeX, EmpujeY;

    public bool Vivo { get { return Vida > 0; } }

    // Para chocar con paredes usamos un círculo no más grande que media casilla.
    public float RadioChoque { get { return Math.Min(Radio, 20f); } }

    public static Enemigo Crear(TipoEnemigo tipo, string nombre, Color color, float x, float y, int mundo, bool jefe)
    {
        Enemigo e = new Enemigo();
        e.Tipo = tipo;
        e.Nombre = nombre;
        e.Color = color;
        e.X = x;
        e.Y = y;
        e.EsJefe = jefe;

        int vida;
        int danio;
        switch (tipo)
        {
            case TipoEnemigo.Espectro:
                vida = 28; danio = 8; e.Radio = 16; e.Velocidad = 85; e.XP = 14;
                break;
            case TipoEnemigo.Golem:
                vida = 60; danio = 13; e.Radio = 20; e.Velocidad = 55; e.XP = 24;
                break;
            case TipoEnemigo.Hongo:
                vida = 34; danio = 10; e.Radio = 17; e.Velocidad = 80; e.XP = 17;
                break;
            default: // Sombra
                vida = 44; danio = 12; e.Radio = 18; e.Velocidad = 95; e.XP = 22;
                break;
        }

        // Cada mundo es más difícil que el anterior.
        vida = (int)(vida * (1 + 0.3f * mundo));
        danio += mundo * 2;

        if (jefe)
        {
            vida = 360 + mundo * 130;
            danio += 7;
            e.Radio = 44;
            e.Velocidad *= 0.8f;
            e.XP = 160 + mundo * 40;
            e.Despierto = false;
        }

        vida = (int)(vida * Configuracion.MultiplicadorVida);
        danio = (int)Math.Max(1, danio * Configuracion.MultiplicadorDanio);

        e.Vida = vida;
        e.VidaMax = vida;
        e.Danio = danio;
        e.Fase = (float)Random.Shared.NextDouble() * 10f;
        e.RecargaDisparo = 1.5f + (float)Random.Shared.NextDouble() * 2f;
        return e;
    }
}
