using System.Data;
using Microsoft.Data.SqlClient;

namespace NexusV2.Nucleo;

/// <summary>Lee y actualiza el progreso en la tabla dbo.Partida.</summary>
public sealed class RepositorioPartidasSql
{
    private const string ConexionPredeterminada =
        "Server=(localdb)\\MSSQLLocalDB;Database=NEXUS;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;Connect Timeout=5";
    private readonly string cadenaConexion;

    public static RepositorioPartidasSql Instancia { get; } = new RepositorioPartidasSql();

    private RepositorioPartidasSql()
    {
        cadenaConexion = Environment.GetEnvironmentVariable("NEXUS_SQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(cadenaConexion)) cadenaConexion = ConexionPredeterminada;
    }

    public bool HayGuardado()
    {
        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        using var comando = new SqlCommand(
            "SELECT TOP (1) 1 FROM dbo.Partida WHERE JSON_VALUE(EstadoJson, '$.Version') = '1' ORDER BY ActualizadaUtc DESC", conexion);
        return comando.ExecuteScalar() != null;
    }

    public Guid Guardar(string nombre, string estadoJson, Guid? partidaId)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 14)
            throw new ArgumentException("El nombre debe tener entre 1 y 14 caracteres.", nameof(nombre));
        try { using var _ = System.Text.Json.JsonDocument.Parse(estadoJson); }
        catch (System.Text.Json.JsonException ex)
        {
            throw new ArgumentException("El estado de partida debe ser JSON válido.", nameof(estadoJson), ex);
        }

        Guid id = partidaId ?? Guid.NewGuid();
        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        const string sql = """
            MERGE dbo.Partida AS destino
            USING (SELECT @PartidaId AS PartidaId) AS origen ON destino.PartidaId = origen.PartidaId
            WHEN MATCHED THEN UPDATE SET NombreCadete=@Nombre, EstadoJson=@Estado, ActualizadaUtc=SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (PartidaId, NombreCadete, EstadoJson) VALUES (@PartidaId, @Nombre, @Estado);
            """;
        using var comando = new SqlCommand(sql, conexion);
        comando.Parameters.Add("@PartidaId", SqlDbType.UniqueIdentifier).Value = id;
        comando.Parameters.Add("@Nombre", SqlDbType.NVarChar, 14).Value = nombre;
        comando.Parameters.Add("@Estado", SqlDbType.NVarChar, -1).Value = estadoJson;
        comando.ExecuteNonQuery();
        return id;
    }

    public (Guid Id, string Nombre, string EstadoJson)? CargarUltima()
    {
        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        using var comando = new SqlCommand(
            "SELECT TOP (1) PartidaId, NombreCadete, EstadoJson FROM dbo.Partida WHERE JSON_VALUE(EstadoJson, '$.Version') = '1' ORDER BY ActualizadaUtc DESC", conexion);
        using var lector = comando.ExecuteReader(CommandBehavior.SingleRow);
        if (!lector.Read()) return null;
        return (lector.GetGuid(0), lector.GetString(1), lector.GetString(2));
    }
}
