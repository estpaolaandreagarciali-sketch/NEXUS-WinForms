namespace NexusV2;

// ============================================================
//  PUNTO DE ENTRADA: abre la ventana del juego.
// ============================================================
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new FormJuego());
    }
}
