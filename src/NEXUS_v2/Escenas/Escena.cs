using NexusV2.Interfaz;

namespace NexusV2.Escenas;

// ============================================================
//  ESCENA: una "pantalla" del juego (intro, menú, mundos, aventura...).
//  La ventana llama a Actualizar y Dibujar unas 60 veces por segundo
//  y le pasa las teclas y los clics. Cada escena HEREDA de esta clase
//  y sobrescribe (override) lo que necesita.
// ============================================================
public abstract class Escena
{
    protected readonly FormJuego Juego;
    protected float Tiempo; // segundos desde que empezó la escena
    private PointF mouseAnterior;

    protected Escena(FormJuego juego)
    {
        Juego = juego;
    }

    public virtual void Actualizar(float dt)
    {
        Tiempo += dt;
    }

    public abstract void Dibujar(Graphics g);

    public virtual void TeclaPresionada(Keys tecla) { }

    public virtual void CaracterEscrito(char caracter) { }

    public virtual void Clic(PointF punto) { }

    public virtual void ClicDerecho(PointF punto) { }

    // ---------------- AYUDAS PARA LISTAS DE BOTONES ----------------

    // Si el mouse se movió encima de un botón, ese queda seleccionado.
    // Luego anima todos los botones. Devuelve la nueva selección.
    protected int ActualizarBotones(Boton[] botones, int seleccion, float dt)
    {
        PointF mouse = Juego.Mouse;
        bool seMovio = mouse != mouseAnterior;
        mouseAnterior = mouse;

        for (int i = 0; i < botones.Length; i++)
        {
            if (seMovio && botones[i].Contiene(mouse)) seleccion = i;
        }
        for (int i = 0; i < botones.Length; i++)
        {
            botones[i].Seleccionado = i == seleccion;
            botones[i].Actualizar(dt);
        }
        return seleccion;
    }

    // Avanza la selección con las flechas, saltando botones ocultos.
    protected static int MoverSeleccion(Boton[] botones, int seleccion, int paso)
    {
        for (int intento = 0; intento < botones.Length; intento++)
        {
            seleccion = (seleccion + paso + botones.Length) % botones.Length;
            if (botones[seleccion].Visible) return seleccion;
        }
        return seleccion;
    }

    // Devuelve el índice del botón que está bajo el punto, o -1.
    protected static int BotonEn(Boton[] botones, PointF punto)
    {
        for (int i = 0; i < botones.Length; i++)
        {
            if (botones[i].Contiene(punto)) return i;
        }
        return -1;
    }
}
