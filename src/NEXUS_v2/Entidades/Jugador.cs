namespace NexusV2.Entidades;

// ============================================================
//  JUGADOR: el Portador de la Luz.
//  Solo guarda DATOS; la escena de aventura decide qué hacer.
//  X e Y son el centro de su cuerpo (en píxeles del mapa).
// ============================================================
public class Jugador
{
    public const float Radio = 15f;
    public const float Velocidad = 215f;

    public float X, Y;
    public float DirX = 1, DirY = 0;   // última dirección en la que caminó
    public int Mira = 1;               // 1 = derecha, -1 = izquierda

    public int Vida, VidaMax;
    public float Mana;
    public int ManaMax;
    public bool TieneLlave;

    // Temporizadores (segundos que faltan)
    public float Invulnerable;     // no recibe daño mientras sea > 0
    public float RecargaGolpe;
    public float RecargaOrbe;
    public float RecargaImpulso;
    public float TiempoImpulso;    // > 0 mientras se desliza rápido
    public float AnimGolpe;        // > 0 mientras se ve el arco del golpe

    public float ImpulsoX, ImpulsoY;
    public float AnguloGolpe;
    public float EmpujeX, EmpujeY; // retroceso al recibir daño

    public bool Caminando;
    public float TiempoAnimacion;
}
