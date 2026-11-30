namespace NexusV2.Graficos;

// ============================================================
//  PALETA: colores y fuentes de todo el juego.
//  Si quieres cambiar el estilo, cámbialo solo aquí.
//  Las fuentes usan píxeles para verse igual en cualquier pantalla.
// ============================================================
public static class Paleta
{
    // ---------------- COLORES ----------------
    public static readonly Color Noche = Color.FromArgb(10, 6, 26);
    public static readonly Color Morado = Color.FromArgb(96, 56, 210);
    public static readonly Color MoradoClaro = Color.FromArgb(150, 110, 255);
    public static readonly Color Lavanda = Color.FromArgb(200, 180, 255);
    public static readonly Color Blanco = Color.FromArgb(240, 236, 255);
    public static readonly Color Gris = Color.FromArgb(150, 140, 190);
    public static readonly Color Cian = Color.FromArgb(120, 235, 255);
    public static readonly Color Oro = Color.FromArgb(255, 214, 120);
    public static readonly Color Vida = Color.FromArgb(255, 86, 128);
    public static readonly Color Mana = Color.FromArgb(90, 170, 255);
    public static readonly Color Verde = Color.FromArgb(120, 240, 170);
    public static readonly Color Rojo = Color.FromArgb(255, 70, 90);
    public static readonly Color PanelOscuro = Color.FromArgb(210, 14, 10, 34);

    // ---------------- FUENTES ----------------
    public static readonly Font FuenteLogo = new Font("Georgia", 112, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font FuenteTitulo = new Font("Georgia", 46, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font FuenteSubtitulo = new Font("Georgia", 22, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font FuenteBoton = new Font("Georgia", 26, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font FuenteBotonChico = new Font("Georgia", 18, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font FuenteDialogo = new Font("Georgia", 21, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font FuenteNormal = new Font("Segoe UI", 18, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font FuenteNegrita = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font FuenteChica = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font FuenteChicaNegrita = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font FuenteNumero = new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel);
}
