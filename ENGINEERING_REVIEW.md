# ENGINEERING REVIEW — NEXUS

**ABC: Software Engineering Bootcamp 2026 · Jornada 01**  
**Fecha:** 30/11/2026  
**Alcance:** evaluación individual de NEXUS. No incluye el proyecto semestral.

## Resumen técnico

NEXUS es un videojuego de escritorio C# con Windows Forms y `net10.0-windows`. El formulario principal ejecuta el ciclo del juego y dibuja sus escenas. El progreso se serializa como JSON y se guarda en SQL Server, en `NEXUS.dbo.Partida`. El esquema está en [database/01_crear_base.sql](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/database/01_crear_base.sql).

## Misión 01 — Technical Assessment

Fragmentos del código actual de `src/NEXUS_v2`:

### 1. Lógica: ciclo y condición

**Ubicación:** [Partida.cs, método GanarXP](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/Nucleo/Partida.cs).

```csharp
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
```

Rechaza XP no positiva y limita el nivel para evitar desbordamientos. Acumula XP con un entero de 64 bits y sube tantos niveles como corresponda. El nivel mejora atributos del jugador.

### 2. Arreglos y colecciones

**Ubicación:** [Partida.cs](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/Nucleo/Partida.cs) y [EscenaAventura.cs](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/Escenas/EscenaAventura.cs).

```csharp
public bool[] Fragmentos = new bool[4];
private readonly List<Enemigo> enemigos = new List<Enemigo>();
private readonly List<Proyectil> proyectiles = new List<Proyectil>();
```

El arreglo registra los cuatro fragmentos; las listas contienen enemigos y proyectiles activos de la aventura.

### 3. Programación orientada a objetos

**Ubicación:** [Jugador.cs, clase Jugador](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/Entidades/Jugador.cs).

```csharp
public class Jugador
{
    public const float Radio = 15f;
    public const float Velocidad = 215f;
    public int Vida, VidaMax;
    public float Mana;
    public bool TieneLlave;
}
```

Jugador agrupa estado y características del personaje. Las escenas usan la instancia para movimiento, daño, recursos y objetos.

### 4. Windows Forms: formulario y eventos

**Ubicación:** [FormJuego.cs](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/FormJuego.cs), constructor, `Reloj_Tick`, `OnPaint` y `OnKeyDown`.

```csharp
reloj.Tick += Reloj_Tick;
reloj.Start();

private void Reloj_Tick(object sender, EventArgs e)
{
    double ahora = cronometro.Elapsed.TotalSeconds;
    float dt = (float)(ahora - tiempoAnterior);
    tiempoAnterior = ahora;
    if (dt > 0.05f) dt = 0.05f;
    ActualizarFundido(dt);
    escenaActual.Actualizar(dt);
    Invalidate();
}
```

El evento Tick actualiza el estado del juego y solicita redibujar. OnPaint representa la escena y OnKeyDown procesa teclas, incluido F11 para pantalla completa. Así se conectan la ventana y la interacción en tiempo real.

### 5. C# con SQL Server

**Ubicación:** [RepositorioPartidasSql.cs, método Guardar](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/src/NEXUS_v2/Nucleo/RepositorioPartidasSql.cs).

```sql
MERGE dbo.Partida AS destino
USING (SELECT @PartidaId AS PartidaId) AS origen
  ON destino.PartidaId = origen.PartidaId
WHEN MATCHED THEN UPDATE SET NombreCadete=@Nombre,
  EstadoJson=@Estado, ActualizadaUtc=SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT (PartidaId, NombreCadete, EstadoJson)
  VALUES (@PartidaId, @Nombre, @Estado);
```

El repositorio usa Microsoft.Data.SqlClient y parámetros SQL: inserta una fila nueva o actualiza la misma fila por PartidaId. Partida.Guardar valida y serializa a JSON; Partida.Cargar recupera el guardado más reciente. Una falla de conexión muestra un error. La validación de estado ahora comprueba rangos, nivel y XP consistentes, contadores, longitud del arreglo y que el tiempo sea finito. También verifica que el nombre de la fila SQL coincida con el estado JSON. Guardar devuelve éxito/fallo; iniciar aventura y salir hacia el menú/mundos solo cambian de escena después de guardar correctamente.

### Estabilización de esta versión

- La lógica de XP evita valores negativos, desbordamiento y niveles fuera del límite definido.
- Un guardado inválido o una conexión caída no se reportan como guardado correcto. El jugador recibe un error y permanece en la escena al intentar salir desde pausa o desde la selección de mundos.
- La persistencia necesaria de `dbo.Partida` cubre Create y Read al iniciar/continuar, y Update al volver a guardar con el mismo `PartidaId`. Delete no aplica al flujo de producto: no existe una opción para borrar partidas y el progreso se conserva.
- Compilación local de `src/NEXUS_v2/NEXUS_v2.csproj`: correcta. NuGet reportó que no pudo consultar el índice de auditoría de `api.nuget.org`; los paquetes se restauraron y la compilación terminó con 0 errores.

## Misión 02 — Database Assessment

### Esquema

La base NEXUS tiene una tabla de aplicación: dbo.Partida. NombreCadete almacena el nombre, y EstadoJson contiene el progreso serializado. No hay una tabla separada Jugadores. El script define PK GUID, fechas UTC, restricción ISJSON e índice por fecha de actualización.

### Matriz CRUD

| Tabla | Create | Read | Update | Delete | Observación |
|---|---|---|---|---|---|
| dbo.Partida | Sí, observado | Sí, observado al continuar | Implementado con MERGE; verificar que actualiza el mismo PartidaId en la sesión de entrega | No aplica al flujo actual | No existe función de borrado; se conserva el progreso. |

**Evidencias observadas en la sesión:** SSMS mostró dos filas con ISJSON(EstadoJson) = 1. La bitácora de NEXUS indicó “Partida de PAO recuperada desde SQL Server.” Esto confirma inserción, JSON válido y recuperación. El código implementa actualización, pero hay que comprobarla antes de marcarla como probada: guardar de nuevo y confirmar que PartidaId no cambia y ActualizadaUtc sí.

Consulta de verificación en SSMS:

```sql
SELECT PartidaId, NombreCadete, CreadaUtc, ActualizadaUtc,
       ISJSON(EstadoJson) AS EstadoJsonValido
FROM dbo.Partida
ORDER BY ActualizadaUtc DESC;
```

### Mejoras pendientes

- Para la evidencia final, probar actualización de la misma fila y verificar PartidaId y ActualizadaUtc.
- Documentar una prueba reproducible de guardar, cerrar y continuar en instalación limpia.
- Documentar respaldo y restauración de NEXUS.
- LocalDB funciona en la computadora de desarrollo; el uso multi-equipo requiere SQL Server accesible por red y credenciales de privilegio mínimo.

## Misión 03 — Infrastructure Request (NEXUS individual)

### Solicitud preliminar para piloto académico

| Aspecto | Propuesta |
|---|---|
| Componentes en servidor | SQL Server Database Engine, base NEXUS, esquema y respaldos. La app WinForms se instala en las PCs; no se ejecuta como interfaz gráfica en la VM. |
| Sistema operativo | Windows Server 2022 de 64 bits para el servidor de base de datos. |
| Software | SQL Server 2022 Express para piloto pequeño y SSMS para administración. En PCs: Windows compatible y .NET Desktop Runtime 10 para publicación dependiente del framework, o publicación self-contained. |
| Recursos iniciales | 2 vCPU, 4 GB RAM y 50 GB SSD virtual. Dimensionado para demostración de aula y pocos usuarios, no producción. |
| Motor y versión actual | SQL Server LocalDB, instancia (localdb)\MSSQLLocalDB, base NEXUS. El proyecto usa Microsoft.Data.SqlClient 6.1.7 y net10.0-windows. El build exacto de LocalDB no está registrado; consultarlo con SELECT @@VERSION;. |
| Conexión | TCP/IP desde clientes al DNS/IP privado de la VM. Usar autenticación aprobada por la institución, restringir el firewall a la red del aula y configurar TLS. No exponer SQL Server a Internet. |
| Justificación | El volumen esperado son partidas JSON pequeñas y pocos usuarios. La VM propuesta cubre el piloto; medir uso antes de ampliar recursos. |

La instalación requiere aprobación del docente/administrador, validación de licencia y compatibilidad de SQL Server, confirmación de versión, plan de respaldo y reemplazo de la conexión LocalDB por la del servidor. Recursos sujetos a aprobación.

## Evidencia y estado

- [Captura de una partida de NEXUS v2 en ejecución](docs/evidencias/01-nexus-v2-partida.png).
- [Captura limpia del menú de NEXUS v2](docs/evidencias/02-nexus-v2-menu.png); muestra el nombre de jugador y las opciones para iniciar o continuar.
- Estas capturas demuestran la interfaz y la partida activa. Las capturas anteriores de SQL Server y recuperación corresponden a una sesión de la versión anterior; no se presentan como prueba de persistencia en NEXUS v2.
- La prueba de persistencia de v2 sigue pendiente de evidencia pública: capturar el guardado en SSMS y la recuperación de esa misma partida. El código implementa Create/Read/Update; la actualización de la misma fila aún requiere comprobar `PartidaId` y `ActualizadaUtc`.
- Código y script reproducibles en los enlaces de este documento.

## Fuentes técnicas

- [Código y estructura de NEXUS](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/tree/main/src/NEXUS_v2)
- [Script de la base de datos](https://github.com/estpaolaandreagarciali-sketch/NEXUS-WinForms/blob/main/database/01_crear_base.sql)
- [Requisitos de SQL Server 2022 — Microsoft Learn](https://learn.microsoft.com/en-us/sql/sql-server/install/hardware-and-software-requirements-for-installing-sql-server-2022)
- [Ediciones de SQL Server 2022 — Microsoft Learn](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2022)
- [.NET 10 y ciclo de soporte — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support)
