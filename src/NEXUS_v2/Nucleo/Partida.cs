using System.Text.Json;
using System.Windows.Forms;

namespace NexusV2.Nucleo;

// Progreso del jugador; la persistencia se realiza en dbo.Partida.
public class Partida
{
    private const int NivelMaximo = 1000;
    private const int MaximoContadorGuardado = 1_000_000_000;
    private Guid? idPersistencia;
    private static string ultimoErrorMostrado;

    public string Nombre = "VIAJERO";
    public int Nivel = 1;
    public int XP;
    public int Gemas;
    public int Pociones = 2;
    public bool[] Fragmentos = new bool[4];
    public int EnemigosDerrotados;
    public int Caidas;
    public double SegundosJugados;

    public int XPNecesaria { get { return 40 + Nivel * 35; } }
    public int VidaMaxima { get { return 100 + (Nivel - 1) * 15; } }
    public int ManaMaximo { get { return 60 + (Nivel - 1) * 10; } }
    public int DanioGolpe { get { return 14 + Nivel * 4; } }
    public int DanioOrbe { get { return 20 + Nivel * 5; } }

    public int CantidadFragmentos
    {
        get
        {
            int cantidad = 0;
            for (int i = 0; i < Fragmentos.Length; i++)
                if (Fragmentos[i]) cantidad++;
            return cantidad;
        }
    }

    public bool MundoDisponible(int indice)
    {
        if (indice < 3) return true;
        return Fragmentos[0] && Fragmentos[1] && Fragmentos[2];
    }

    public bool GanarXP(int cantidad)
    {
        if (cantidad <= 0 || Nivel >= NivelMaximo) return false;
        long experienciaAcumulada = (long)XP + cantidad;
        bool subio = false;
        while (Nivel < NivelMaximo && experienciaAcumulada >= XPNecesaria)
        {
            experienciaAcumulada -= XPNecesaria;
            Nivel++;
            subio = true;
        }
        XP = Nivel == NivelMaximo ? 0 : (int)experienciaAcumulada;
        return subio;
    }

    // El identificador se conserva para actualizar la misma fila en guardados siguientes.
    public bool Guardar()
    {
        try
        {
            ValidarEstado();
            string estadoJson = JsonSerializer.Serialize(CrearEstadoJson());
            idPersistencia = RepositorioPartidasSql.Instancia.Guardar(Nombre, estadoJson, idPersistencia);
            ultimoErrorMostrado = null;
            return true;
        }
        catch (Exception ex)
        {
            MostrarErrorPersistencia("No se pudo guardar la partida. Comprueba la conexión y ejecuta database/01_crear_base.sql.", ex);
            return false;
        }
    }

    public static bool HayGuardado()
    {
        try
        {
            return RepositorioPartidasSql.Instancia.HayGuardado();
        }
        catch (Exception ex)
        {
            MostrarErrorPersistencia("No se pudo consultar la partida guardada. Comprueba la conexión a SQL Server.", ex);
            return false;
        }
    }

    public static Partida Cargar()
    {
        try
        {
            var guardada = RepositorioPartidasSql.Instancia.CargarUltima();
            if (guardada == null) return null;

            Partida partida = DesdeEstadoJson(guardada.Value.EstadoJson);
            if (!string.Equals(partida.Nombre, guardada.Value.Nombre, StringComparison.Ordinal))
                throw new InvalidDataException("El nombre del cadete no coincide con el estado guardado.");
            partida.idPersistencia = guardada.Value.Id;
            ultimoErrorMostrado = null;
            return partida;
        }
        catch (Exception ex)
        {
            MostrarErrorPersistencia("No se pudo recuperar la partida desde SQL Server.", ex);
            return null;
        }
    }

    private EstadoPartidaJson CrearEstadoJson()
    {
        return new EstadoPartidaJson(1, Nombre, Nivel, XP, Gemas, Pociones,
            (bool[])Fragmentos.Clone(), EnemigosDerrotados, Caidas, SegundosJugados);
    }

    private static Partida DesdeEstadoJson(string json)
    {
        EstadoPartidaJson estado = JsonSerializer.Deserialize<EstadoPartidaJson>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (estado == null || estado.Version != 1 || string.IsNullOrWhiteSpace(estado.Nombre) ||
            estado.Nombre.Length > 14 || estado.Nivel < 1 || estado.Nivel > NivelMaximo ||
            estado.XP < 0 || estado.XP >= 40 + estado.Nivel * 35 ||
            estado.Gemas < 0 || estado.Gemas > MaximoContadorGuardado ||
            estado.Pociones < 0 || estado.Pociones > MaximoContadorGuardado ||
            estado.Fragmentos == null || estado.Fragmentos.Length != 4 ||
            estado.EnemigosDerrotados < 0 || estado.EnemigosDerrotados > MaximoContadorGuardado ||
            estado.Caidas < 0 || estado.Caidas > MaximoContadorGuardado ||
            !double.IsFinite(estado.SegundosJugados) || estado.SegundosJugados < 0 ||
            estado.SegundosJugados > 1_000_000_000d)
            throw new InvalidDataException("La partida guardada contiene datos inválidos o incompatibles.");

        return new Partida
        {
            Nombre = estado.Nombre,
            Nivel = estado.Nivel,
            XP = estado.XP,
            Gemas = estado.Gemas,
            Pociones = estado.Pociones,
            Fragmentos = (bool[])estado.Fragmentos.Clone(),
            EnemigosDerrotados = estado.EnemigosDerrotados,
            Caidas = estado.Caidas,
            SegundosJugados = estado.SegundosJugados
        };
    }

    private void ValidarEstado()
    {
        if (string.IsNullOrWhiteSpace(Nombre) || Nombre.Trim().Length > 14 || Nivel < 1 || Nivel > NivelMaximo ||
            XP < 0 || XP >= 40 + Nivel * 35 || Gemas < 0 || Gemas > MaximoContadorGuardado ||
            Pociones < 0 || Pociones > MaximoContadorGuardado || Fragmentos == null || Fragmentos.Length != 4 ||
            EnemigosDerrotados < 0 || EnemigosDerrotados > MaximoContadorGuardado ||
            Caidas < 0 || Caidas > MaximoContadorGuardado || !double.IsFinite(SegundosJugados) ||
            SegundosJugados < 0 || SegundosJugados > 1_000_000_000d)
            throw new InvalidDataException("El estado de la partida contiene datos inválidos.");
        Nombre = Nombre.Trim();
    }

    private static void MostrarErrorPersistencia(string prefijo, Exception ex)
    {
        if (string.Equals(ultimoErrorMostrado, ex.Message, StringComparison.Ordinal)) return;
        ultimoErrorMostrado = ex.Message;
        MessageBox.Show(prefijo + "\n\n" + ex.Message, "Persistencia de NEXUS",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private sealed record EstadoPartidaJson(int Version, string Nombre, int Nivel, int XP,
        int Gemas, int Pociones, bool[] Fragmentos, int EnemigosDerrotados, int Caidas,
        double SegundosJugados);
}

// Opciones del juego que no se guardan junto al progreso.
public static class Configuracion
{
    public static bool SonidoActivo = true;
    public static int Dificultad = 1;
    public static bool PantallaCompleta = false;
    public static readonly string[] NombresDificultad = { "FÁCIL", "NORMAL", "DIFÍCIL" };

    public static float MultiplicadorDanio
    {
        get
        {
            if (Dificultad == 0) return 0.6f;
            if (Dificultad == 2) return 1.4f;
            return 1f;
        }
    }

    public static float MultiplicadorVida
    {
        get
        {
            if (Dificultad == 0) return 0.8f;
            if (Dificultad == 2) return 1.3f;
            return 1f;
        }
    }
}
