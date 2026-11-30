namespace NexusV2.Entidades;

public enum TipoRecogible
{
    Gema,     // puntos
    Corazon,  // +25 de vida
    Mana,     // +35 de maná
    Pocion,   // +1 poción en el inventario
    Llave     // Llave del Sello: abre la puerta del jefe
}

// ============================================================
//  RECOGIBLE: objeto en el suelo. Si te acercas, vuela hacia ti.
// ============================================================
public class Recogible
{
    public TipoRecogible Tipo;
    public float X, Y, VX, VY;
    public float Fase;
    public float Espera; // segundos antes de poder recogerlo

    public Recogible(TipoRecogible tipo, float x, float y)
    {
        Tipo = tipo;
        X = x;
        Y = y;
        Fase = (float)Random.Shared.NextDouble() * 6f;
    }
}
