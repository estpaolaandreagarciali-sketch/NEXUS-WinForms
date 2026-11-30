namespace NexusV2.Nucleo;

// ============================================================
//  ENTRADA: recuerda qué teclas están presionadas AHORA.
//  Sirve para el movimiento: mientras W esté abajo, caminas.
// ============================================================
public static class Entrada
{
    private static readonly HashSet<Keys> presionadas = new HashSet<Keys>();

    public static void Presionar(Keys tecla) { presionadas.Add(tecla); }

    public static void Soltar(Keys tecla) { presionadas.Remove(tecla); }

    public static bool EstaPresionada(Keys tecla) { return presionadas.Contains(tecla); }

    public static void Limpiar() { presionadas.Clear(); }
}
