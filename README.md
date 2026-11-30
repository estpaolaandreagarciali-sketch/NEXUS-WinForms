# NEXUS — Sistema de Exploración Interdimensional

La edición actual es NEXUS v2, una aventura en C# y Windows Forms con cuatro mundos, escenas animadas, combate y guardado de progreso en SQL Server. La edición WinForms anterior se conserva en `src/NEXUS`.

## Requisitos
- Windows y .NET 10 SDK, o Visual Studio con la carga de trabajo de escritorio .NET.
- SQL Server LocalDB para guardar y recuperar partidas.

## Ejecutar
Abre `src/NEXUS_v2/NEXUS_v2.csproj` en Visual Studio o ejecuta:

```powershell
dotnet build .\src\NEXUS_v2\NEXUS_v2.csproj
dotnet run --project .\src\NEXUS_v2\NEXUS_v2.csproj
```

## Base de datos
Ejecuta `database/01_crear_base.sql` en SQL Server Management Studio. NEXUS v2 guarda el estado JSON versionado en `dbo.Partida`; usa por defecto `Server=(localdb)\MSSQLLocalDB;Database=NEXUS;Integrated Security=True;Encrypt=False;TrustServerCertificate=True`. Para otro servidor, configura la variable de entorno `NEXUS_SQL_CONNECTION`.

## Estructura
- `src/NEXUS_v2/`: juego actualizado, escenas, entidades, gráficos y persistencia SQL.
- `src/NEXUS/`: versión anterior WinForms.
- `database/`: creación y verificación del esquema SQL.
- `docs/`: documentación de evaluación y guía.
- `archive/`: respaldos históricos.

Consulta la [guía de NEXUS v2](src/NEXUS_v2/README.md) y la [guía de controles](docs/GUIA_DEL_JUEGO.md).
