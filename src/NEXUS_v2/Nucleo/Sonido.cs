using System.Media;
using System.Text;

namespace NexusV2.Nucleo;

public enum TipoSonido
{
    Clic, Golpe, Impacto, Orbe, Gema, Dano, Nivel, Cofre, Puerta, Portal, Jefe, MuerteEnemigo, Impulso, Error
}

// ============================================================
//  SONIDO: los efectos se CREAN con matemáticas (ondas seno),
//  se guardan como .wav en la carpeta temporal y se reproducen.
//  No se descarga nada de internet.
// ============================================================
public static class Sonido
{
    private const int Muestras = 22050; // muestras por segundo

    private static readonly Dictionary<TipoSonido, SoundPlayer> reproductores = new Dictionary<TipoSonido, SoundPlayer>();
    private static readonly Dictionary<TipoSonido, int> duraciones = new Dictionary<TipoSonido, int>();
    private static long finSonidoActual;
    private static int prioridadActual;

    public static void Reproducir(TipoSonido tipo)
    {
        if (!Configuracion.SonidoActivo) return;

        // Windows solo reproduce un sonido a la vez: los importantes no se cortan.
        int prioridad = Prioridad(tipo);
        long ahora = Environment.TickCount64;
        if (ahora < finSonidoActual && prioridad < prioridadActual) return;

        try
        {
            if (!reproductores.ContainsKey(tipo)) Preparar(tipo);
            reproductores[tipo].Play();
            finSonidoActual = ahora + duraciones[tipo];
            prioridadActual = prioridad;
        }
        catch
        {
            // Si el audio falla, el juego sigue sin sonido.
        }
    }

    private static int Prioridad(TipoSonido tipo)
    {
        switch (tipo)
        {
            case TipoSonido.Nivel:
            case TipoSonido.Portal:
            case TipoSonido.Jefe:
            case TipoSonido.Puerta:
                return 3;
            case TipoSonido.Dano:
            case TipoSonido.Cofre:
            case TipoSonido.MuerteEnemigo:
                return 2;
            default:
                return 1;
        }
    }

    private static void Preparar(TipoSonido tipo)
    {
        string carpeta = Path.Combine(Path.GetTempPath(), "NEXUS_v2_sonidos");
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, tipo + ".wav");

        List<float> onda = Generar(tipo);
        EscribirWav(ruta, onda);

        reproductores[tipo] = new SoundPlayer(ruta);
        duraciones[tipo] = onda.Count * 1000 / Muestras;
    }

    // Cada sonido es una o varias notas que suben o bajan de tono.
    private static List<float> Generar(TipoSonido tipo)
    {
        List<float> s = new List<float>();
        switch (tipo)
        {
            case TipoSonido.Clic:
                Tono(s, 900, 1300, 0.06f, 0f, false, 0.35f);
                break;
            case TipoSonido.Golpe:
                Tono(s, 700, 200, 0.12f, 0.65f, false, 0.45f);
                break;
            case TipoSonido.Impacto:
                Tono(s, 240, 80, 0.11f, 0.45f, true, 0.4f);
                break;
            case TipoSonido.Orbe:
                Tono(s, 500, 1500, 0.18f, 0.05f, false, 0.4f);
                break;
            case TipoSonido.Gema:
                Tono(s, 1320, 1320, 0.05f, 0f, false, 0.35f);
                Tono(s, 1760, 1760, 0.09f, 0f, false, 0.35f);
                break;
            case TipoSonido.Dano:
                Tono(s, 320, 90, 0.22f, 0.35f, true, 0.45f);
                break;
            case TipoSonido.Nivel:
                Tono(s, 523, 523, 0.1f, 0f, false, 0.4f);
                Tono(s, 659, 659, 0.1f, 0f, false, 0.4f);
                Tono(s, 784, 784, 0.1f, 0f, false, 0.4f);
                Tono(s, 1047, 1047, 0.35f, 0f, false, 0.45f);
                break;
            case TipoSonido.Cofre:
                Tono(s, 392, 392, 0.07f, 0f, false, 0.4f);
                Tono(s, 523, 523, 0.07f, 0f, false, 0.4f);
                Tono(s, 784, 1568, 0.25f, 0.05f, false, 0.4f);
                break;
            case TipoSonido.Puerta:
                Tono(s, 130, 55, 0.65f, 0.45f, true, 0.5f);
                break;
            case TipoSonido.Portal:
                Tono(s, 200, 1600, 0.9f, 0.1f, false, 0.4f);
                break;
            case TipoSonido.Jefe:
                Tono(s, 95, 50, 1.1f, 0.3f, true, 0.55f);
                break;
            case TipoSonido.MuerteEnemigo:
                Tono(s, 700, 110, 0.28f, 0.3f, false, 0.45f);
                break;
            case TipoSonido.Impulso:
                Tono(s, 300, 900, 0.13f, 0.7f, false, 0.3f);
                break;
            case TipoSonido.Error:
                Tono(s, 180, 160, 0.16f, 0f, true, 0.3f);
                break;
        }
        return s;
    }

    // Agrega una nota que va de "frecInicio" a "frecFin" Hz.
    // ruido: 0 = nota pura, 1 = solo ruido (como un "fshh").
    private static void Tono(List<float> s, float frecInicio, float frecFin, float duracion,
                             float ruido, bool cuadrada, float volumen)
    {
        int cantidad = (int)(duracion * Muestras);
        double fase = 0;
        for (int i = 0; i < cantidad; i++)
        {
            float t = i / (float)cantidad; // avanza de 0 a 1
            float frecuencia = frecInicio + (frecFin - frecInicio) * t;
            fase += 2 * Math.PI * frecuencia / Muestras;

            float valor = (float)Math.Sin(fase);
            if (cuadrada) valor = valor >= 0 ? 0.6f : -0.6f;

            float azar = (float)(Random.Shared.NextDouble() * 2 - 1);
            valor = valor * (1 - ruido) + azar * ruido;

            // Envolvente: entra rápido y se apaga suave.
            float entrada = Math.Min(1f, i / (Muestras * 0.004f));
            float salida = (1 - t) * (1 - t);
            s.Add(valor * entrada * salida * volumen);
        }
    }

    private static void EscribirWav(string ruta, List<float> s)
    {
        using FileStream archivo = new FileStream(ruta, FileMode.Create);
        using BinaryWriter w = new BinaryWriter(archivo);
        int bytesDatos = s.Count * 2;

        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + bytesDatos);
        w.Write(Encoding.ASCII.GetBytes("WAVE"));
        w.Write(Encoding.ASCII.GetBytes("fmt "));
        w.Write(16);              // tamaño del bloque fmt
        w.Write((short)1);        // formato PCM
        w.Write((short)1);        // mono
        w.Write(Muestras);
        w.Write(Muestras * 2);    // bytes por segundo
        w.Write((short)2);        // bytes por muestra
        w.Write((short)16);       // bits por muestra
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(bytesDatos);

        foreach (float valor in s)
        {
            float limitado = Math.Clamp(valor, -1f, 1f);
            w.Write((short)(limitado * 30000));
        }
    }
}
