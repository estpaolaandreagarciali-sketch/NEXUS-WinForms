using System.Drawing.Drawing2D;
using NexusV2.Entidades;
using NexusV2.Graficos;
using NexusV2.Interfaz;
using NexusV2.Mundo;
using NexusV2.Nucleo;

namespace NexusV2.Escenas;

// ============================================================
//  AVENTURA: aquí se JUEGA un mundo.
//
//  Misión de cada mundo:
//    1) Encontrar el cofre con la LLAVE DEL SELLO.
//    2) Abrir la PUERTA SELLADA (E).
//    3) Vencer al JEFE.
//    4) Entrar al PORTAL y recuperar el fragmento del Nexus.
// ============================================================
public class EscenaAventura : Escena
{
    private enum Estado { Jugando, Dialogo, Pausa, MapaGrande, Caido, Fragmento }
    private enum Accion { Ninguna, Cofre, Puerta, Hablar, Portal }

    private const int Ancho = FormJuego.Ancho;
    private const int Alto = FormJuego.Alto;
    private const float DuracionBanner = 3f;
    private const float DuracionPortal = 1.4f;

    // ---------------- MUNDO Y PERSONAJES ----------------
    private readonly int indiceMundo;
    private readonly DatosMundo datos;
    private readonly Mapa mapa;
    private readonly Partida partida;
    private readonly Jugador jugador = new Jugador();
    private readonly Enemigo jefe;
    private readonly List<Enemigo> enemigos = new List<Enemigo>();
    private readonly List<Proyectil> proyectiles = new List<Proyectil>();
    private readonly List<Particula> particulas = new List<Particula>();
    private readonly List<TextoFlotante> textos = new List<TextoFlotante>();
    private readonly List<Recogible> recogibles = new List<Recogible>();
    private readonly SolidBrush pincel = new SolidBrush(Color.White); // se reutiliza para no crear miles

    // ---------------- ESTADO DE LA MISIÓN ----------------
    private Estado estado = Estado.Jugando;
    private bool jefeDespierto, puertaAbierta, portalActivo, entrandoPortal, fragmentoNuevo;
    private PointF portal;
    private float tiempoPortal;
    private float tiempoEstado; // segundos dentro del estado Caido o Fragmento

    // ---------------- CÁMARA Y EFECTOS ----------------
    private float camX, camY;
    private float temblor;          // sacudida de pantalla
    private float destelloDanio;    // pantalla roja al recibir daño
    private float ambiente;         // para crear partículas del ambiente

    // ---------------- DIÁLOGO, CARTELES Y MENÚS ----------------
    private string[] dialogo;
    private int lineaDialogo;
    private float letras;
    private string bannerTitulo, bannerSub;
    private Color bannerColor;
    private float bannerTiempo;
    private readonly Boton[] botonesPausa;
    private readonly Boton[] botonesCaido;
    private int seleccionPausa, seleccionCaido;
    private bool verControles;

    // ---------------- INTERACCIÓN Y MINIMAPA ----------------
    private Accion accionCercana;
    private int accionColumna, accionFila;
    private string avisoInteraccion;
    private PointF posicionAviso;
    private Bitmap miniMapa;
    private float recargaMiniMapa;

    public EscenaAventura(FormJuego juego, int indice) : base(juego)
    {
        indiceMundo = indice;
        datos = DatosMundo.Todos[indice];
        mapa = new Mapa(datos);
        partida = juego.Partida;

        // Jugador
        jugador.X = mapa.Inicio.X;
        jugador.Y = mapa.Inicio.Y;
        jugador.VidaMax = partida.VidaMaxima;
        jugador.Vida = jugador.VidaMax;
        jugador.ManaMax = partida.ManaMaximo;
        jugador.Mana = jugador.ManaMax;

        // Enemigos (leídos del plano)
        foreach (PointF p in mapa.EnemigosPrincipales)
        {
            enemigos.Add(Enemigo.Crear(datos.TipoPrincipal, datos.NombrePrincipal, datos.ColorPrincipal, p.X, p.Y, indice, false));
        }
        foreach (PointF p in mapa.EnemigosSecundarios)
        {
            enemigos.Add(Enemigo.Crear(datos.TipoSecundario, datos.NombreSecundario, datos.ColorSecundario, p.X, p.Y, indice, false));
        }
        jefe = Enemigo.Crear(datos.TipoJefe, datos.NombreJefe, datos.ColorJefe, mapa.PosicionJefe.X, mapa.PosicionJefe.Y, indice, true);
        enemigos.Add(jefe);

        // Objetos del suelo
        foreach (PointF p in mapa.Gemas) recogibles.Add(new Recogible(TipoRecogible.Gema, p.X, p.Y));
        foreach (PointF p in mapa.Corazones) recogibles.Add(new Recogible(TipoRecogible.Corazon, p.X, p.Y));
        foreach (PointF p in mapa.Pociones) recogibles.Add(new Recogible(TipoRecogible.Pocion, p.X, p.Y));

        // Menús
        string[] opciones = { "CONTINUAR", "CONTROLES", "VOLVER A LOS MUNDOS", "MENÚ PRINCIPAL" };
        botonesPausa = new Boton[opciones.Length];
        for (int i = 0; i < opciones.Length; i++)
        {
            botonesPausa[i] = new Boton(opciones[i], new RectangleF(110, 260 + i * 66, 360, 52), EstiloBoton.Secundario);
        }
        botonesCaido = new Boton[]
        {
            new Boton("REINTENTAR", new RectangleF(440, 430, 400, 64), EstiloBoton.Principal),
            new Boton("VOLVER A LOS MUNDOS", new RectangleF(480, 520, 320, 48), EstiloBoton.Secundario)
        };

        ActualizarCamara(0, true);
        mapa.Explorar(jugador.X, jugador.Y, 5);
        MostrarBanner(datos.Nombre.ToUpper(), datos.Descripcion, datos.Acento);
        IniciarDialogo(datos.Dialogo);
    }

    // ============================================================
    //  ACTUALIZAR (unas 60 veces por segundo)
    // ============================================================
    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        tiempoEstado += dt;

        if (estado != Estado.Pausa)
        {
            partida.SegundosJugados += dt;
            bannerTiempo -= dt;
            ActualizarEfectos(dt);
        }

        switch (estado)
        {
            case Estado.Jugando:
                ActualizarJuego(dt);
                break;
            case Estado.Dialogo:
                letras += dt * 48f; // velocidad de la máquina de escribir
                break;
            case Estado.Pausa:
                seleccionPausa = ActualizarBotones(botonesPausa, seleccionPausa, dt);
                break;
            case Estado.Caido:
                seleccionCaido = ActualizarBotones(botonesCaido, seleccionCaido, dt);
                break;
        }

        temblor = Math.Max(0, temblor - dt * 30f);
        destelloDanio = Math.Max(0, destelloDanio - dt * 2.5f);
        ActualizarCamara(dt, false);

        recargaMiniMapa -= dt;
        if (mapa.MiniMapaCambio && recargaMiniMapa <= 0)
        {
            if (miniMapa != null) miniMapa.Dispose();
            miniMapa = mapa.CrearMiniMapa(5);
            mapa.MiniMapaCambio = false;
            recargaMiniMapa = 0.2f;
        }
    }

    private void ActualizarJuego(float dt)
    {
        ActualizarJugador(dt);

        for (int i = enemigos.Count - 1; i >= 0; i--)
        {
            ActualizarEnemigo(enemigos[i], dt);
        }

        ActualizarProyectiles(dt);
        ActualizarRecogibles(dt);
        ComprobarTrampa();
        ActualizarInteraccion();
        mapa.Explorar(jugador.X, jugador.Y, 5);

        // Los enemigos derrotados se quitan aquí (y no mientras se recorre la lista).
        for (int i = enemigos.Count - 1; i >= 0; i--)
        {
            if (!enemigos[i].Vivo)
            {
                Enemigo derrotado = enemigos[i];
                enemigos.RemoveAt(i);
                DerrotarEnemigo(derrotado);
            }
        }

        if (portalActivo && !entrandoPortal && Distancia(jugador.X, jugador.Y, portal.X, portal.Y) < 34)
        {
            EntrarPortal();
        }
        if (entrandoPortal)
        {
            tiempoPortal += dt;
            if (tiempoPortal >= DuracionPortal) RecuperarFragmento();
        }
    }

    // ============================================================
    //  JUGADOR
    // ============================================================
    private void ActualizarJugador(float dt)
    {
        Jugador j = jugador;
        j.TiempoAnimacion += dt;
        j.Invulnerable -= dt;
        j.RecargaGolpe -= dt;
        j.RecargaOrbe -= dt;
        j.RecargaImpulso -= dt;
        j.AnimGolpe -= dt;
        j.Mana = Math.Min(j.ManaMax, j.Mana + 7f * dt);

        if (entrandoPortal)
        {
            // El portal atrae al jugador hacia su centro
            j.X += (portal.X - j.X) * Math.Min(1f, dt * 4f);
            j.Y += (portal.Y - j.Y) * Math.Min(1f, dt * 4f);
            j.Caminando = false;
            return;
        }

        // Dirección según las teclas presionadas
        float mx = 0, my = 0;
        if (Entrada.EstaPresionada(Keys.W) || Entrada.EstaPresionada(Keys.Up)) my -= 1;
        if (Entrada.EstaPresionada(Keys.S) || Entrada.EstaPresionada(Keys.Down)) my += 1;
        if (Entrada.EstaPresionada(Keys.A) || Entrada.EstaPresionada(Keys.Left)) mx -= 1;
        if (Entrada.EstaPresionada(Keys.D) || Entrada.EstaPresionada(Keys.Right)) mx += 1;

        float largo = MathF.Sqrt(mx * mx + my * my);
        j.Caminando = largo > 0;
        if (largo > 0)
        {
            mx /= largo; // así en diagonal no va más rápido
            my /= largo;
            j.DirX = mx;
            j.DirY = my;
            if (mx != 0) j.Mira = mx > 0 ? 1 : -1;
        }

        float vx = mx * Jugador.Velocidad;
        float vy = my * Jugador.Velocidad;

        if (j.TiempoImpulso > 0)
        {
            j.TiempoImpulso -= dt;
            vx = j.ImpulsoX;
            vy = j.ImpulsoY;
            Particula rastro = Particula.Crear(j.X, j.Y - 10, 0, 0, 0.35f, 9f, Paleta.MoradoClaro);
            particulas.Add(rastro);
        }

        vx += j.EmpujeX;
        vy += j.EmpujeY;
        float freno = Math.Max(0f, 1f - dt * 10f);
        j.EmpujeX *= freno;
        j.EmpujeY *= freno;

        mapa.Mover(ref j.X, ref j.Y, vx * dt, vy * dt, Jugador.Radio);

        // Polvito al caminar
        if (j.Caminando && Random.Shared.Next(100) < 12)
        {
            Particula polvo = Particula.Crear(j.X, j.Y + 12, -mx * 20, -10, 0.4f, 3f, Color.FromArgb(150, 200, 190, 230));
            particulas.Add(polvo);
        }

        // Mantener ESPACIO para atacar seguido
        if ((Entrada.EstaPresionada(Keys.Space) || Entrada.EstaPresionada(Keys.J)) && j.RecargaGolpe <= 0)
        {
            Golpear(MathF.Atan2(j.DirY, j.DirX));
        }
    }

    private void Golpear(float angulo)
    {
        if (jugador.RecargaGolpe > 0) return;
        jugador.RecargaGolpe = 0.32f;
        jugador.AnimGolpe = 0.2f;
        jugador.AnguloGolpe = angulo;
        if (MathF.Abs(MathF.Cos(angulo)) > 0.1f) jugador.Mira = MathF.Cos(angulo) > 0 ? 1 : -1;
        Sonido.Reproducir(TipoSonido.Golpe);

        const float alcance = 78f;
        foreach (Enemigo e in enemigos)
        {
            if (!e.Vivo) continue;
            float dx = e.X - jugador.X;
            float dy = e.Y - jugador.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > alcance + e.Radio) continue;

            // Solo golpea lo que está delante (o muy pegado)
            float diferencia = DiferenciaAngulo(MathF.Atan2(dy, dx), angulo);
            if (d > e.Radio + 12 && MathF.Abs(diferencia) > 1.25f) continue;

            int danio = partida.DanioGolpe + Random.Shared.Next(-3, 4);
            bool critico = Random.Shared.Next(100) < 12;
            if (critico) danio = (int)(danio * 1.8f);
            DaniarEnemigo(e, danio, MathF.Cos(angulo) * 330, MathF.Sin(angulo) * 330, critico);
        }
    }

    private void LanzarOrbe(float angulo)
    {
        if (jugador.RecargaOrbe > 0) return;
        if (jugador.Mana < 15)
        {
            jugador.RecargaOrbe = 0.4f;
            textos.Add(new TextoFlotante("Sin maná", jugador.X, jugador.Y - 50, Paleta.Mana, false));
            Sonido.Reproducir(TipoSonido.Error);
            return;
        }
        jugador.Mana -= 15;
        jugador.RecargaOrbe = 0.28f;
        float cos = MathF.Cos(angulo), sin = MathF.Sin(angulo);
        if (MathF.Abs(cos) > 0.1f) jugador.Mira = cos > 0 ? 1 : -1;
        proyectiles.Add(new Proyectil(jugador.X + cos * 18, jugador.Y - 8 + sin * 18, cos * 560, sin * 560, 9,
                                      partida.DanioOrbe, true, Paleta.Cian));
        Sonido.Reproducir(TipoSonido.Orbe);
    }

    private void Impulsar()
    {
        if (jugador.RecargaImpulso > 0 || jugador.TiempoImpulso > 0) return;
        jugador.RecargaImpulso = 0.75f;
        jugador.TiempoImpulso = 0.17f;
        jugador.ImpulsoX = jugador.DirX * 640;
        jugador.ImpulsoY = jugador.DirY * 640;
        jugador.Invulnerable = Math.Max(jugador.Invulnerable, 0.25f);
        Efectos.Chispas(particulas, jugador.X, jugador.Y, Paleta.Lavanda, 12, 160);
        Sonido.Reproducir(TipoSonido.Impulso);
    }

    private void UsarPocion()
    {
        if (partida.Pociones <= 0)
        {
            textos.Add(new TextoFlotante("No tienes pociones", jugador.X, jugador.Y - 50, Paleta.Rojo, false));
            Sonido.Reproducir(TipoSonido.Error);
            return;
        }
        if (jugador.Vida >= jugador.VidaMax)
        {
            textos.Add(new TextoFlotante("Tu vida está llena", jugador.X, jugador.Y - 50, Paleta.Gris, false));
            return;
        }
        partida.Pociones--;
        int antes = jugador.Vida;
        jugador.Vida = Math.Min(jugador.VidaMax, jugador.Vida + 60);
        textos.Add(new TextoFlotante("+" + (jugador.Vida - antes), jugador.X, jugador.Y - 50, Paleta.Verde, true));
        Efectos.Subir(particulas, jugador.X, jugador.Y, Paleta.Verde, 26);
        Sonido.Reproducir(TipoSonido.Cofre);
    }

    private void RecibirDanioJugador(int danio, float desdeX, float desdeY)
    {
        if (jugador.Invulnerable > 0 || estado != Estado.Jugando || entrandoPortal) return;

        jugador.Vida -= danio;
        jugador.Invulnerable = 0.9f;

        // Retroceso en dirección contraria al golpe
        float dx = jugador.X - desdeX, dy = jugador.Y - desdeY;
        float d = MathF.Sqrt(dx * dx + dy * dy);
        if (d > 1)
        {
            jugador.EmpujeX = dx / d * 380;
            jugador.EmpujeY = dy / d * 380;
        }

        destelloDanio = 1f;
        temblor = Math.Max(temblor, 9f);
        textos.Add(new TextoFlotante("-" + danio, jugador.X, jugador.Y - 46, Paleta.Rojo, true));
        Efectos.Chispas(particulas, jugador.X, jugador.Y, Paleta.Rojo, 12, 200);
        Sonido.Reproducir(TipoSonido.Dano);

        if (jugador.Vida <= 0)
        {
            jugador.Vida = 0;
            Caer();
        }
    }

    private void Caer()
    {
        estado = Estado.Caido;
        tiempoEstado = 0;
        seleccionCaido = 0;
        partida.Caidas++;
        partida.Guardar();
        Efectos.Explosion(particulas, jugador.X, jugador.Y, Paleta.MoradoClaro, 70, 320);
        Sonido.Reproducir(TipoSonido.Jefe);
    }

    private void SubirNivel()
    {
        jugador.VidaMax = partida.VidaMaxima;
        jugador.ManaMax = partida.ManaMaximo;
        jugador.Vida = jugador.VidaMax;
        jugador.Mana = jugador.ManaMax;
        MostrarBanner("¡NIVEL " + partida.Nivel + "!", "Tu vida, maná y ataque aumentan", Paleta.Oro);
        Efectos.Anillo(particulas, jugador.X, jugador.Y, Paleta.Oro, 48, 300);
        Efectos.Subir(particulas, jugador.X, jugador.Y, Paleta.Oro, 30);
        Sonido.Reproducir(TipoSonido.Nivel);
    }

    private void GanarXP(int cantidad, float x, float y)
    {
        textos.Add(new TextoFlotante("+" + cantidad + " XP", x, y - 30, Paleta.Lavanda, false));
        if (partida.GanarXP(cantidad)) SubirNivel();
    }

    // ============================================================
    //  ENEMIGOS
    // ============================================================
    private void ActualizarEnemigo(Enemigo e, float dt)
    {
        if (!e.Vivo) return;
        e.Fase += dt;
        e.Destello -= dt;
        e.RecargaDisparo -= dt;

        float dx = jugador.X - e.X;
        float dy = jugador.Y - e.Y;
        float d = MathF.Sqrt(dx * dx + dy * dy);
        if (d < 0.01f) d = 0.01f;
        float nx = dx / d, ny = dy / d; // dirección hacia el jugador

        // Retroceso (cuando lo golpean)
        float empujeX = e.EmpujeX, empujeY = e.EmpujeY;
        float freno = Math.Max(0f, 1f - dt * 9f);
        e.EmpujeX *= freno;
        e.EmpujeY *= freno;

        // El jefe duerme hasta que abres la puerta y te acercas
        if (e.EsJefe && !e.Despierto)
        {
            if (puertaAbierta && d < 340) DespertarJefe();
            return;
        }

        if (!e.Alerta && d < 290)
        {
            e.Alerta = true;
            textos.Add(new TextoFlotante("!", e.X, e.Y - e.Radio - 18, Paleta.Oro, true));
        }
        if (e.Alerta && d > 560 && !e.EsJefe) e.Alerta = false;

        float mx = 0, my = 0, velocidad = 0;

        if (e.Carga > 0)
        {
            // Embestida en línea recta
            e.Carga -= dt;
            mx = e.CargaX;
            my = e.CargaY;
            velocidad = e.EsJefe ? 430 : e.Velocidad * 4f;
        }
        else if (e.EsJefe)
        {
            ComportamientoJefe(e, dt, nx, ny);
            mx = nx;
            my = ny;
            velocidad = e.Velocidad * (e.Vida < e.VidaMax / 2 ? 1.35f : 1f);
        }
        else if (e.Alerta)
        {
            mx = nx;
            my = ny;
            switch (e.Tipo)
            {
                case TipoEnemigo.Espectro:
                    // Mantiene distancia y dispara
                    velocidad = e.Velocidad;
                    if (d < 170) { mx = -nx; my = -ny; velocidad *= 0.6f; }
                    else if (d < 230) velocidad = 0;
                    if (e.RecargaDisparo <= 0 && d < 420)
                    {
                        Disparar(e, nx, ny, 230);
                        e.RecargaDisparo = 2.4f;
                    }
                    break;

                case TipoEnemigo.Hongo:
                    // Salta hacia ti y descansa
                    e.Salto -= dt;
                    if (e.Salto <= -0.55f) e.Salto = 0.38f;
                    velocidad = e.Salto > 0 ? e.Velocidad * 2.8f : 0;
                    break;

                case TipoEnemigo.Sombra:
                    velocidad = e.Velocidad * 1.3f;
                    if (e.RecargaDisparo <= 0 && d < 260)
                    {
                        e.Carga = 0.3f;
                        e.CargaX = nx;
                        e.CargaY = ny;
                        e.RecargaDisparo = 2.8f;
                    }
                    break;

                default: // Gólem
                    velocidad = e.Velocidad * 1.25f;
                    break;
            }
        }
        else
        {
            // Patrulla: camina al azar y a veces se detiene
            e.TiempoPatrulla -= dt;
            if (e.TiempoPatrulla <= 0)
            {
                e.TiempoPatrulla = 1f + (float)Random.Shared.NextDouble() * 1.8f;
                if (Random.Shared.Next(100) < 30)
                {
                    e.PatrullaX = 0;
                    e.PatrullaY = 0;
                }
                else
                {
                    float a = (float)(Random.Shared.NextDouble() * Math.PI * 2);
                    e.PatrullaX = MathF.Cos(a);
                    e.PatrullaY = MathF.Sin(a);
                }
            }
            mx = e.PatrullaX;
            my = e.PatrullaY;
            velocidad = e.Velocidad * 0.45f;
        }

        if (e.EsJefe || e.Alerta) e.MiraX = nx >= 0 ? 1 : -1;
        else if (mx != 0) e.MiraX = mx > 0 ? 1 : -1;

        float antesX = e.X, antesY = e.Y;
        mapa.Mover(ref e.X, ref e.Y, (mx * velocidad + empujeX) * dt, (my * velocidad + empujeY) * dt, e.RadioChoque);

        // Si chocó con una pared mientras patrullaba, cambia de dirección
        if (!e.Alerta && velocidad > 0 && MathF.Abs(e.X - antesX) + MathF.Abs(e.Y - antesY) < 0.01f)
        {
            e.TiempoPatrulla = 0;
        }

        // Daño por contacto
        if (d < e.Radio + Jugador.Radio - 3) RecibirDanioJugador(e.Danio, e.X, e.Y);
    }

    private void ComportamientoJefe(Enemigo e, float dt, float nx, float ny)
    {
        e.TiempoPatron -= dt;
        if (e.TiempoPatron > 0) return;

        bool furioso = e.Vida < e.VidaMax / 2;
        e.TiempoPatron = furioso ? 1.7f : 2.5f;

        switch (e.Patron)
        {
            case 0: // Estallido en círculo
                {
                    int cantidad = 12 + indiceMundo * 2 + (furioso ? 4 : 0);
                    for (int i = 0; i < cantidad; i++)
                    {
                        float a = e.Fase + i * MathF.PI * 2 / cantidad;
                        Disparar(e, MathF.Cos(a), MathF.Sin(a), 190);
                    }
                    temblor = Math.Max(temblor, 5f);
                    break;
                }
            case 1: // Abanico de 5 orbes hacia el jugador
                {
                    float centro = MathF.Atan2(ny, nx);
                    for (int i = -2; i <= 2; i++)
                    {
                        float a = centro + i * 0.22f;
                        Disparar(e, MathF.Cos(a), MathF.Sin(a), 290);
                    }
                    break;
                }
            case 2: // Invoca ayuda (furioso) o embiste
                {
                    if (furioso && ContarEsbirros() < 4)
                    {
                        InvocarEsbirro(e, -70);
                        InvocarEsbirro(e, 70);
                        textos.Add(new TextoFlotante("¡Invoca refuerzos!", e.X, e.Y - e.Radio - 30, Paleta.Rojo, false));
                    }
                    else
                    {
                        e.Carga = 0.55f;
                        e.CargaX = nx;
                        e.CargaY = ny;
                        textos.Add(new TextoFlotante("!!", e.X, e.Y - e.Radio - 30, Paleta.Rojo, true));
                    }
                    break;
                }
            default: // Doble anillo
                {
                    int cantidad = 10 + indiceMundo * 2;
                    for (int i = 0; i < cantidad; i++)
                    {
                        float a = e.Fase * 1.7f + i * MathF.PI * 2 / cantidad;
                        Disparar(e, MathF.Cos(a), MathF.Sin(a), 150);
                        Disparar(e, MathF.Cos(a + 0.3f), MathF.Sin(a + 0.3f), 240);
                    }
                    break;
                }
        }
        e.Patron = (e.Patron + 1) % 4;
        Sonido.Reproducir(TipoSonido.Orbe);
    }

    private int ContarEsbirros()
    {
        int cantidad = 0;
        foreach (Enemigo e in enemigos)
        {
            if (e.EsEsbirro && e.Vivo) cantidad++;
        }
        return cantidad;
    }

    private void InvocarEsbirro(Enemigo jefeActual, float desplazamiento)
    {
        float x = jefeActual.X + desplazamiento;
        float y = jefeActual.Y;
        if (mapa.Choca(x, y, 16)) return; // no aparecer dentro de una pared

        Enemigo esbirro = Enemigo.Crear(datos.TipoPrincipal, datos.NombrePrincipal, datos.ColorPrincipal, x, y, indiceMundo, false);
        esbirro.EsEsbirro = true;
        esbirro.Alerta = true;
        esbirro.XP = 5;
        enemigos.Add(esbirro);
        Efectos.Explosion(particulas, x, y, datos.ColorPrincipal, 20, 180);
    }

    private void Disparar(Enemigo e, float dirX, float dirY, float velocidad)
    {
        float radio = e.EsJefe ? 11 : 8;
        int danio = e.EsJefe ? (int)(e.Danio * 0.7f) : e.Danio;
        proyectiles.Add(new Proyectil(e.X + dirX * e.Radio * 0.6f, e.Y + dirY * e.Radio * 0.6f,
                                      dirX * velocidad, dirY * velocidad, radio, danio, false, e.Color));
    }

    private void DaniarEnemigo(Enemigo e, int danio, float empujeX, float empujeY, bool critico)
    {
        e.Vida -= danio;
        e.Destello = 0.12f;
        float factor = e.EsJefe ? 0.12f : 1f;
        e.EmpujeX += empujeX * factor;
        e.EmpujeY += empujeY * factor;
        e.Alerta = true;
        if (e.EsJefe && !e.Despierto) DespertarJefe();

        string texto = critico ? "¡" + danio + "!" : danio.ToString();
        textos.Add(new TextoFlotante(texto, e.X, e.Y - e.Radio - 10, critico ? Paleta.Oro : Color.White, critico));
        Efectos.Chispas(particulas, e.X, e.Y, e.Color, critico ? 16 : 9, 220);
        temblor = Math.Max(temblor, critico ? 7f : 3f);
        Sonido.Reproducir(TipoSonido.Impacto);
    }

    private void DespertarJefe()
    {
        if (jefeDespierto) return;
        jefeDespierto = true;
        jefe.Despierto = true;
        jefe.Alerta = true;
        jefe.TiempoPatron = 1.5f;
        temblor = 18f;
        MostrarBanner(datos.NombreJefe, "Guardián del fragmento", Paleta.Rojo);
        Sonido.Reproducir(TipoSonido.Jefe);
    }

    private void DerrotarEnemigo(Enemigo e)
    {
        partida.EnemigosDerrotados++;
        Efectos.Explosion(particulas, e.X, e.Y, e.Color, e.EsJefe ? 110 : 26, e.EsJefe ? 460 : 240);
        Sonido.Reproducir(TipoSonido.MuerteEnemigo);
        GanarXP(e.XP, e.X, e.Y);

        if (e.EsJefe)
        {
            portalActivo = true;
            portal = new PointF(e.X, e.Y);
            temblor = 25f;
            for (int i = 0; i < 12; i++) SoltarRecogible(TipoRecogible.Gema, e.X, e.Y);
            SoltarRecogible(TipoRecogible.Pocion, e.X, e.Y);
            SoltarRecogible(TipoRecogible.Corazon, e.X, e.Y);
            MostrarBanner("¡" + datos.NombreJefe + " HA CAÍDO!", "Entra al portal de luz para llevar el fragmento", Paleta.Oro);
            Sonido.Reproducir(TipoSonido.Portal);
            return;
        }

        // Botín al azar
        int dado = Random.Shared.Next(100);
        if (dado < 65)
        {
            int cantidad = Random.Shared.Next(1, 4);
            for (int i = 0; i < cantidad; i++) SoltarRecogible(TipoRecogible.Gema, e.X, e.Y);
        }
        if (Random.Shared.Next(100) < 14) SoltarRecogible(TipoRecogible.Corazon, e.X, e.Y);
        if (Random.Shared.Next(100) < 14) SoltarRecogible(TipoRecogible.Mana, e.X, e.Y);
    }

    // ============================================================
    //  PROYECTILES Y OBJETOS
    // ============================================================
    private void ActualizarProyectiles(float dt)
    {
        for (int i = proyectiles.Count - 1; i >= 0; i--)
        {
            Proyectil p = proyectiles[i];
            p.Vida -= dt;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;

            bool destruir = p.Vida <= 0 || Mapa.BloqueaDisparo(mapa.CeldaEn(p.X, p.Y));

            if (Random.Shared.Next(100) < 45)
            {
                particulas.Add(Particula.Crear(p.X, p.Y, 0, 0, 0.25f, p.Radio * 0.5f, p.Color));
            }

            if (!destruir && p.DelJugador)
            {
                foreach (Enemigo e in enemigos)
                {
                    if (e.Vivo && Distancia(p.X, p.Y, e.X, e.Y) < e.Radio + p.Radio)
                    {
                        DaniarEnemigo(e, p.Danio + Random.Shared.Next(-2, 3), p.VX * 0.4f, p.VY * 0.4f, false);
                        destruir = true;
                        break;
                    }
                }
            }
            else if (!destruir && jugador.TiempoImpulso <= 0 &&
                     Distancia(p.X, p.Y, jugador.X, jugador.Y) < Jugador.Radio + p.Radio - 2)
            {
                RecibirDanioJugador(p.Danio, p.X - p.VX * 0.1f, p.Y - p.VY * 0.1f);
                destruir = true;
            }

            if (destruir)
            {
                Efectos.Chispas(particulas, p.X, p.Y, p.Color, 6, 140);
                proyectiles.RemoveAt(i);
            }
        }
    }

    private void SoltarRecogible(TipoRecogible tipo, float x, float y)
    {
        // Sale volando un poco hacia el jugador, con ángulo al azar.
        float hacia = MathF.Atan2(jugador.Y - y, jugador.X - x);
        float angulo = hacia + ((float)Random.Shared.NextDouble() - 0.5f) * 2.2f;
        float rapidez = 140 + Random.Shared.Next(140);
        Recogible r = new Recogible(tipo, x, y);
        r.VX = MathF.Cos(angulo) * rapidez;
        r.VY = MathF.Sin(angulo) * rapidez;
        r.Espera = 0.4f;
        recogibles.Add(r);
    }

    private void ActualizarRecogibles(float dt)
    {
        for (int i = recogibles.Count - 1; i >= 0; i--)
        {
            Recogible r = recogibles[i];
            r.Fase += dt;
            r.Espera -= dt;
            r.X += r.VX * dt;
            r.Y += r.VY * dt;
            float freno = Math.Max(0f, 1f - dt * 5f);
            r.VX *= freno;
            r.VY *= freno;
            if (r.Espera > 0) continue;

            float dx = jugador.X - r.X, dy = jugador.Y - r.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);

            // Imán: si estás cerca, el objeto vuela hacia ti
            if (d < 100 && d > 1)
            {
                float fuerza = 420 * (1 - d / 100) + 80;
                r.X += dx / d * fuerza * dt;
                r.Y += dy / d * fuerza * dt;
            }
            if (d < 24)
            {
                Recoger(r);
                recogibles.RemoveAt(i);
            }
        }
    }

    private void Recoger(Recogible r)
    {
        switch (r.Tipo)
        {
            case TipoRecogible.Gema:
                partida.Gemas++;
                Efectos.Chispas(particulas, r.X, r.Y, Paleta.Cian, 6, 120);
                Sonido.Reproducir(TipoSonido.Gema);
                break;
            case TipoRecogible.Corazon:
                int antes = jugador.Vida;
                jugador.Vida = Math.Min(jugador.VidaMax, jugador.Vida + 25);
                textos.Add(new TextoFlotante("+" + (jugador.Vida - antes), jugador.X, jugador.Y - 50, Paleta.Verde, false));
                Efectos.Subir(particulas, jugador.X, jugador.Y, Paleta.Vida, 12);
                Sonido.Reproducir(TipoSonido.Gema);
                break;
            case TipoRecogible.Mana:
                jugador.Mana = Math.Min(jugador.ManaMax, jugador.Mana + 35);
                textos.Add(new TextoFlotante("+35 maná", jugador.X, jugador.Y - 50, Paleta.Mana, false));
                Sonido.Reproducir(TipoSonido.Gema);
                break;
            case TipoRecogible.Pocion:
                partida.Pociones++;
                textos.Add(new TextoFlotante("+1 poción", jugador.X, jugador.Y - 50, Paleta.Vida, false));
                Sonido.Reproducir(TipoSonido.Cofre);
                break;
            case TipoRecogible.Llave:
                jugador.TieneLlave = true;
                MostrarBanner("LLAVE DEL SELLO", "Ahora busca la puerta sellada y pulsa E", Paleta.Oro);
                Efectos.Anillo(particulas, jugador.X, jugador.Y, Paleta.Oro, 30, 240);
                Sonido.Reproducir(TipoSonido.Nivel);
                break;
        }
    }

    private void ComprobarTrampa()
    {
        if (jugador.TiempoImpulso > 0) return; // saltando por encima no duele
        if (mapa.CeldaEn(jugador.X, jugador.Y) == '^')
        {
            int danio = (int)Math.Max(1, (10 + indiceMundo * 2) * Configuracion.MultiplicadorDanio);
            RecibirDanioJugador(danio, jugador.X, jugador.Y);
        }
    }

    // ============================================================
    //  INTERACCIÓN (tecla E)
    // ============================================================
    private void ActualizarInteraccion()
    {
        accionCercana = Accion.Ninguna;
        avisoInteraccion = null;
        if (entrandoPortal) return;

        if (Distancia(jugador.X, jugador.Y, mapa.PosicionNPC.X, mapa.PosicionNPC.Y) < 72)
        {
            accionCercana = Accion.Hablar;
            avisoInteraccion = "[E] Hablar con IRIS";
            posicionAviso = new PointF(mapa.PosicionNPC.X, mapa.PosicionNPC.Y - 64);
            return;
        }

        int cc = (int)(jugador.X / Mapa.Tam);
        int ff = (int)(jugador.Y / Mapa.Tam);
        for (int f = ff - 1; f <= ff + 1; f++)
        {
            for (int c = cc - 1; c <= cc + 1; c++)
            {
                char s = mapa.Celda(c, f);
                if (s == 'C' || s == 'K')
                {
                    accionCercana = Accion.Cofre;
                    accionColumna = c;
                    accionFila = f;
                    avisoInteraccion = "[E] Abrir cofre";
                    posicionAviso = new PointF(c * Mapa.Tam + 24, f * Mapa.Tam - 10);
                    return;
                }
                if (s == 'D')
                {
                    accionCercana = Accion.Puerta;
                    avisoInteraccion = jugador.TieneLlave ? "[E] Romper el sello" : "Sellada: necesitas la llave";
                    posicionAviso = new PointF(c * Mapa.Tam + 24, f * Mapa.Tam - 10);
                    return;
                }
            }
        }
    }

    private void Interactuar()
    {
        switch (accionCercana)
        {
            case Accion.Hablar:
                Sonido.Reproducir(TipoSonido.Clic);
                IniciarDialogo(new[] { PistaIris() });
                break;
            case Accion.Cofre:
                AbrirCofre(accionColumna, accionFila);
                break;
            case Accion.Puerta:
                if (jugador.TieneLlave)
                {
                    AbrirPuerta();
                }
                else
                {
                    textos.Add(new TextoFlotante("Necesitas la Llave del Sello", jugador.X, jugador.Y - 50, Paleta.Rojo, false));
                    Sonido.Reproducir(TipoSonido.Error);
                }
                break;
        }
    }

    private void AbrirCofre(int c, int f)
    {
        char tipo = mapa.Celda(c, f);
        mapa.Cambiar(c, f, 'c');
        PointF centro = Mapa.Centro(c, f);

        Efectos.Explosion(particulas, centro.X, centro.Y, Paleta.Oro, 24, 220);
        temblor = Math.Max(temblor, 4f);
        Sonido.Reproducir(TipoSonido.Cofre);

        int gemas = Random.Shared.Next(3, 6);
        for (int i = 0; i < gemas; i++) SoltarRecogible(TipoRecogible.Gema, centro.X, centro.Y);

        if (tipo == 'K')
        {
            SoltarRecogible(TipoRecogible.Llave, centro.X, centro.Y);
        }
        else
        {
            if (Random.Shared.Next(100) < 50) SoltarRecogible(TipoRecogible.Pocion, centro.X, centro.Y);
            if (Random.Shared.Next(100) < 50) SoltarRecogible(TipoRecogible.Corazon, centro.X, centro.Y);
            if (Random.Shared.Next(100) < 40) SoltarRecogible(TipoRecogible.Mana, centro.X, centro.Y);
        }
    }

    private void AbrirPuerta()
    {
        for (int f = 0; f < mapa.Filas; f++)
        {
            for (int c = 0; c < mapa.Columnas; c++)
            {
                if (mapa.Celda(c, f) == 'D')
                {
                    mapa.Cambiar(c, f, 'd');
                    PointF centro = Mapa.Centro(c, f);
                    Efectos.Explosion(particulas, centro.X, centro.Y, datos.Acento, 30, 260);
                }
            }
        }
        puertaAbierta = true;
        jugador.TieneLlave = false;
        temblor = 14f;
        MostrarBanner("¡EL SELLO SE HA ROTO!", "Algo poderoso despierta al otro lado...", datos.Acento);
        Sonido.Reproducir(TipoSonido.Puerta);
    }

    private string PistaIris()
    {
        if (portalActivo) return "¡Lo lograste, " + partida.Nombre + "! Entra al portal de luz para llevar el fragmento al Nexus.";
        if (puertaAbierta) return "El guardián del fragmento espera tras la puerta. Esquiva sus orbes con SHIFT y bebe pociones con Q.";
        if (jugador.TieneLlave) return "¡Tienes la llave! La puerta sellada se ve roja en el mapa (M). Acércate y pulsa E.";
        return "La Llave del Sello está en un cofre morado que brilla. Explora y abre los cofres con E. El mapa (M) te ayudará.";
    }

    private void EntrarPortal()
    {
        entrandoPortal = true;
        tiempoPortal = 0;
        Sonido.Reproducir(TipoSonido.Portal);
    }

    private void RecuperarFragmento()
    {
        entrandoPortal = false;
        fragmentoNuevo = !partida.Fragmentos[indiceMundo];
        partida.Fragmentos[indiceMundo] = true;
        partida.Guardar();
        estado = Estado.Fragmento;
        tiempoEstado = 0;
        Sonido.Reproducir(TipoSonido.Nivel);
    }

    // ============================================================
    //  DIÁLOGOS Y CARTELES
    // ============================================================
    private void IniciarDialogo(string[] lineas)
    {
        dialogo = lineas;
        lineaDialogo = 0;
        letras = 0;
        estado = Estado.Dialogo;
    }

    private string LineaActual()
    {
        return dialogo[lineaDialogo].Replace("{nombre}", partida.Nombre);
    }

    private void AvanzarDialogo()
    {
        if (letras < LineaActual().Length)
        {
            letras = LineaActual().Length; // muestra la línea completa
            return;
        }
        lineaDialogo++;
        letras = 0;
        Sonido.Reproducir(TipoSonido.Clic);
        if (lineaDialogo >= dialogo.Length) estado = Estado.Jugando;
    }

    private void MostrarBanner(string titulo, string subtitulo, Color color)
    {
        bannerTitulo = titulo;
        bannerSub = subtitulo;
        bannerColor = color;
        bannerTiempo = DuracionBanner;
    }

    // ============================================================
    //  EFECTOS Y CÁMARA
    // ============================================================
    private void ActualizarEfectos(float dt)
    {
        for (int i = particulas.Count - 1; i >= 0; i--)
        {
            particulas[i].Actualizar(dt);
            if (!particulas[i].Viva) particulas.RemoveAt(i);
        }
        for (int i = textos.Count - 1; i >= 0; i--)
        {
            textos[i].Vida -= dt;
            textos[i].Y -= 38 * dt;
            if (textos[i].Vida <= 0) textos.RemoveAt(i);
        }

        // Partículas del ambiente (motas, luciérnagas, chispas del vacío)
        ambiente += dt;
        while (ambiente > 0.07f)
        {
            ambiente -= 0.07f;
            float x = camX + Random.Shared.Next(Ancho);
            float y = camY + Random.Shared.Next(Alto);
            Particula p = Particula.Crear(x, y, (float)(Random.Shared.NextDouble() - 0.5) * 20,
                                          -10 - Random.Shared.Next(25), 2.5f, 1.5f + (float)Random.Shared.NextDouble() * 2f,
                                          datos.ColorLuz);
            particulas.Add(p);
        }

        // Remolino del portal
        if (portalActivo && Random.Shared.Next(100) < 60)
        {
            float a = (float)(Random.Shared.NextDouble() * Math.PI * 2);
            Particula p = Particula.Crear(portal.X + MathF.Cos(a) * 60, portal.Y + MathF.Sin(a) * 60,
                                          -MathF.Cos(a) * 90, -MathF.Sin(a) * 90, 0.6f, 3f, Paleta.Lavanda);
            particulas.Add(p);
        }
    }

    private void ActualizarCamara(float dt, bool inmediato)
    {
        float objetivoX = Math.Clamp(jugador.X - Ancho / 2f, 0, mapa.AnchoPx - Ancho);
        float objetivoY = Math.Clamp(jugador.Y - Alto / 2f, 0, mapa.AltoPx - Alto);
        if (inmediato)
        {
            camX = objetivoX;
            camY = objetivoY;
            return;
        }
        float suavidad = Math.Min(1f, dt * 7f);
        camX += (objetivoX - camX) * suavidad;
        camY += (objetivoY - camY) * suavidad;
    }

    private static float Distancia(float x1, float y1, float x2, float y2)
    {
        float dx = x2 - x1, dy = y2 - y1;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static float DiferenciaAngulo(float a, float b)
    {
        float d = a - b;
        while (d > MathF.PI) d -= MathF.PI * 2;
        while (d < -MathF.PI) d += MathF.PI * 2;
        return d;
    }

    private float AnguloHaciaMouse()
    {
        float pantallaX = jugador.X - camX;
        float pantallaY = jugador.Y - 8 - camY;
        return MathF.Atan2(Juego.Mouse.Y - pantallaY, Juego.Mouse.X - pantallaX);
    }

    // ============================================================
    //  TECLADO Y MOUSE
    // ============================================================
    public override void TeclaPresionada(Keys tecla)
    {
        switch (estado)
        {
            case Estado.Dialogo:
                if (tecla == Keys.Escape) estado = Estado.Jugando;
                else if (tecla == Keys.Enter || tecla == Keys.Space || tecla == Keys.E) AvanzarDialogo();
                return;

            case Estado.Pausa:
                if (tecla == Keys.Up) seleccionPausa = MoverSeleccion(botonesPausa, seleccionPausa, -1);
                else if (tecla == Keys.Down) seleccionPausa = MoverSeleccion(botonesPausa, seleccionPausa, 1);
                else if (tecla == Keys.Enter) ElegirPausa(seleccionPausa);
                else if (tecla == Keys.Escape || tecla == Keys.P) estado = Estado.Jugando;
                return;

            case Estado.MapaGrande:
                if (tecla == Keys.M || tecla == Keys.Escape) estado = Estado.Jugando;
                return;

            case Estado.Caido:
                if (tiempoEstado < 1.2f) return;
                if (tecla == Keys.Up || tecla == Keys.Down) seleccionCaido = 1 - seleccionCaido;
                else if (tecla == Keys.Enter) ElegirCaido(seleccionCaido);
                else if (tecla == Keys.Escape) ElegirCaido(1);
                return;

            case Estado.Fragmento:
                if (tiempoEstado < 1.5f) return;
                if (tecla == Keys.Enter || tecla == Keys.Space) TerminarMundo();
                return;
        }

        // ---- Jugando ----
        if (entrandoPortal) return;
        switch (tecla)
        {
            case Keys.Space:
            case Keys.J: Golpear(MathF.Atan2(jugador.DirY, jugador.DirX)); break;
            case Keys.K: LanzarOrbe(MathF.Atan2(jugador.DirY, jugador.DirX)); break;
            case Keys.ShiftKey:
            case Keys.L: Impulsar(); break;
            case Keys.E: Interactuar(); break;
            case Keys.Q: UsarPocion(); break;
            case Keys.M: estado = Estado.MapaGrande; Sonido.Reproducir(TipoSonido.Clic); break;
            case Keys.Escape:
            case Keys.P: AbrirPausa(); break;
        }
    }

    public override void Clic(PointF punto)
    {
        switch (estado)
        {
            case Estado.Jugando:
                if (!entrandoPortal) Golpear(AnguloHaciaMouse());
                break;
            case Estado.Dialogo:
                AvanzarDialogo();
                break;
            case Estado.Pausa:
                int indice = BotonEn(botonesPausa, punto);
                if (indice >= 0) ElegirPausa(indice);
                break;
            case Estado.Caido:
                if (tiempoEstado < 1.2f) return;
                int opcion = BotonEn(botonesCaido, punto);
                if (opcion >= 0) ElegirCaido(opcion);
                break;
            case Estado.Fragmento:
                if (tiempoEstado >= 1.5f) TerminarMundo();
                break;
            case Estado.MapaGrande:
                estado = Estado.Jugando;
                break;
        }
    }

    public override void ClicDerecho(PointF punto)
    {
        if (estado == Estado.Jugando && !entrandoPortal) LanzarOrbe(AnguloHaciaMouse());
    }

    private void AbrirPausa()
    {
        estado = Estado.Pausa;
        seleccionPausa = 0;
        verControles = false;
        Sonido.Reproducir(TipoSonido.Clic);
    }

    private void ElegirPausa(int indice)
    {
        Sonido.Reproducir(TipoSonido.Clic);
        switch (indice)
        {
            case 0: estado = Estado.Jugando; break;
            case 1: verControles = !verControles; break;
            case 2:
                partida.Guardar();
                Juego.CambiarEscena(new EscenaMundos(Juego));
                break;
            case 3:
                partida.Guardar();
                Juego.CambiarEscena(new EscenaMenu(Juego));
                break;
        }
    }

    private void ElegirCaido(int indice)
    {
        Sonido.Reproducir(TipoSonido.Clic);
        if (indice == 0) Juego.CambiarEscena(new EscenaAventura(Juego, indiceMundo));
        else Juego.CambiarEscena(new EscenaMundos(Juego));
    }

    private void TerminarMundo()
    {
        if (fragmentoNuevo && partida.CantidadFragmentos >= 4)
            Juego.CambiarEscena(new EscenaFinal(Juego));
        else
            Juego.CambiarEscena(new EscenaMundos(Juego));
    }

    // ============================================================
    //  DIBUJO
    // ============================================================
    public override void Dibujar(Graphics g)
    {
        g.Clear(datos.ColorPared);

        float sacudeX = 0, sacudeY = 0;
        if (temblor > 0)
        {
            sacudeX = ((float)Random.Shared.NextDouble() * 2 - 1) * temblor;
            sacudeY = ((float)Random.Shared.NextDouble() * 2 - 1) * temblor;
        }
        float cx = MathF.Round(camX + sacudeX);
        float cy = MathF.Round(camY + sacudeY);

        // ---- Capa 1: mundo (lo que la oscuridad tapa) ----
        GraphicsState estadoMundo = g.Save();
        g.TranslateTransform(-cx, -cy);
        DibujarMapa(g, cx, cy);
        DibujarEfectosCeldas(g, cx, cy);
        DibujarRecogibles(g);
        DibujarPersonajes(g);
        g.Restore(estadoMundo);

        // ---- Capa 2: oscuridad con la luz de la linterna ----
        DibujarOscuridad(g, jugador.X - cx, jugador.Y - 10 - cy);

        // ---- Capa 3: cosas que brillan (encima de la oscuridad) ----
        estadoMundo = g.Save();
        g.TranslateTransform(-cx, -cy);
        DibujarLuces(g, cx, cy);
        DibujarPortal(g);
        DibujarGolpe(g);
        DibujarProyectiles(g);
        DibujarParticulas(g);
        DibujarTextos(g);
        DibujarAviso(g);
        g.Restore(estadoMundo);

        if (destelloDanio > 0)
        {
            pincel.Color = Color.FromArgb((int)(destelloDanio * 80), 255, 30, 60);
            g.FillRectangle(pincel, 0, 0, Ancho, Alto);
        }

        DibujarHUD(g);
        if (bannerTiempo > 0) DibujarBanner(g);

        switch (estado)
        {
            case Estado.Dialogo: DibujarDialogo(g); break;
            case Estado.Pausa: DibujarPausa(g); break;
            case Estado.MapaGrande: DibujarMapaGrande(g); break;
            case Estado.Caido: DibujarCaido(g); break;
            case Estado.Fragmento: DibujarFragmentoRecuperado(g); break;
        }
    }

    private bool EnPantalla(float x, float y, float cx, float cy, float margen)
    {
        return x > cx - margen && x < cx + Ancho + margen && y > cy - margen && y < cy + Alto + margen;
    }

    private void DibujarMapa(Graphics g, float cx, float cy)
    {
        RectangleF zona = new RectangleF(cx, cy, Ancho, Alto);
        zona.Intersect(new RectangleF(0, 0, mapa.AnchoPx, mapa.AltoPx));
        if (zona.Width <= 0 || zona.Height <= 0) return;

        g.InterpolationMode = InterpolationMode.Bilinear;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(mapa.Fondo, zona, zona, GraphicsUnit.Pixel);
        g.PixelOffsetMode = PixelOffsetMode.Default;
    }

    // Animaciones pequeñas sobre el mapa: brillos del agua, trampas, puerta y cofre de la llave.
    private void DibujarEfectosCeldas(Graphics g, float cx, float cy)
    {
        int c1 = (int)(cx / Mapa.Tam) - 1, f1 = (int)(cy / Mapa.Tam) - 1;
        int c2 = c1 + Ancho / Mapa.Tam + 3, f2 = f1 + Alto / Mapa.Tam + 3;
        for (int f = f1; f <= f2; f++)
        {
            for (int c = c1; c <= c2; c++)
            {
                char s = mapa.Celda(c, f);
                float x = c * Mapa.Tam, y = f * Mapa.Tam;
                float onda = MathF.Sin(Tiempo * 3f + c * 0.9f + f * 1.7f);
                switch (s)
                {
                    case '~':
                        pincel.Color = Color.FromArgb((int)(70 + 60 * onda), 220, 245, 255);
                        g.FillEllipse(pincel, x + 8 + (c * 17) % 26, y + 10 + (f * 11) % 22, 5, 2);
                        break;
                    case '^':
                        Dibujo.Resplandor(g, x + 24, y + 24, 26, Paleta.Rojo, (int)(45 + 35 * onda));
                        break;
                    case 'D':
                        Dibujo.Resplandor(g, x + 24, y + 24, 34, Paleta.Rojo, (int)(60 + 40 * onda));
                        break;
                    case 'K':
                        Dibujo.Resplandor(g, x + 24, y + 24, 40, Paleta.MoradoClaro, (int)(90 + 50 * onda));
                        break;
                }
            }
        }
    }

    private void DibujarRecogibles(Graphics g)
    {
        foreach (Recogible r in recogibles)
        {
            float flota = MathF.Sin(r.Fase * 3f) * 3f;
            pincel.Color = Color.FromArgb(70, 0, 0, 0);
            g.FillEllipse(pincel, r.X - 8, r.Y + 8, 16, 5);
            switch (r.Tipo)
            {
                case TipoRecogible.Gema: Artistas.IconoGema(g, r.X, r.Y - 4 + flota, 8); break;
                case TipoRecogible.Corazon: Artistas.IconoCorazon(g, r.X, r.Y - 4 + flota, 9); break;
                case TipoRecogible.Mana: Artistas.IconoMana(g, r.X, r.Y - 4 + flota, 8); break;
                case TipoRecogible.Pocion: Artistas.IconoPocion(g, r.X, r.Y - 2 + flota, 10); break;
                case TipoRecogible.Llave:
                    Dibujo.Resplandor(g, r.X, r.Y - 4 + flota, 34, Paleta.Oro, 160);
                    Artistas.IconoLlave(g, r.X, r.Y - 4 + flota, 13);
                    break;
            }
        }
    }

    private void DibujarPersonajes(Graphics g)
    {
        Artistas.DibujarIris(g, mapa.PosicionNPC.X, mapa.PosicionNPC.Y - 18, 1f, Tiempo);

        // Los que están más arriba se dibujan primero (así se tapan bien).
        foreach (Enemigo e in enemigos)
        {
            if (e.Y <= jugador.Y) DibujarEnemigo(g, e);
        }
        DibujarJugador(g);
        foreach (Enemigo e in enemigos)
        {
            if (e.Y > jugador.Y) DibujarEnemigo(g, e);
        }
    }

    private void DibujarEnemigo(Graphics g, Enemigo e)
    {
        if (!EnPantalla(e.X, e.Y, camX, camY, 120)) return;
        Artistas.DibujarEnemigo(g, e, Tiempo);

        if (e.EsJefe && !e.Despierto)
        {
            // Durmiendo: "z z z"
            float subir = (Tiempo * 20f) % 30f;
            pincel.Color = Color.FromArgb((int)(220 - subir * 6), 230, 220, 255);
            g.DrawString("z", Paleta.FuenteNegrita, pincel, e.X + 30, e.Y - 60 - subir);
        }
        else if (!e.EsJefe && e.Vida < e.VidaMax)
        {
            Dibujo.Barra(g, new RectangleF(e.X - 20, e.Y - e.Radio - 16, 40, 7), e.Vida / (float)e.VidaMax, Paleta.Rojo);
        }
    }

    private void DibujarJugador(Graphics g)
    {
        if (estado == Estado.Caido) return; // estalló en partículas
        bool parpadeo = jugador.Invulnerable > 0 && jugador.TiempoImpulso <= 0 && ((int)(Tiempo * 20) % 2 == 0);
        if (parpadeo) return;

        float escala = 1.15f;
        if (entrandoPortal) escala *= Math.Max(0.05f, 1f - tiempoPortal / DuracionPortal);
        Artistas.DibujarHeroe(g, jugador.X, jugador.Y + 15, escala, jugador.Mira, jugador.TiempoAnimacion, jugador.Caminando);
    }

    private void DibujarOscuridad(Graphics g, float luzX, float luzY)
    {
        int alfa = datos.Oscuridad;
        if (alfa <= 0) return;

        float radio = 250 + MathF.Sin(Tiempo * 3f) * 6;
        Color sombra = Color.FromArgb(alfa, 5, 3, 15);

        using GraphicsPath luz = new GraphicsPath();
        luz.AddEllipse(luzX - radio, luzY - radio, radio * 2, radio * 2);

        // Todo lo que está FUERA del círculo de luz: oscuro parejo
        using (Region resto = new Region(new RectangleF(0, 0, Ancho, Alto)))
        {
            resto.Exclude(luz);
            pincel.Color = sombra;
            g.FillRegion(pincel, resto);
        }

        // DENTRO del círculo: de transparente (centro) a oscuro (borde)
        using PathGradientBrush degradado = new PathGradientBrush(luz);
        degradado.CenterColor = Color.FromArgb(0, 5, 3, 15);
        degradado.SurroundColors = new Color[] { sombra };
        degradado.FocusScales = new PointF(0.45f, 0.45f);
        g.FillPath(degradado, luz);
    }

    private void DibujarLuces(Graphics g, float cx, float cy)
    {
        foreach (PointF luz in mapa.Luces)
        {
            if (!EnPantalla(luz.X, luz.Y, cx, cy, 80)) continue;
            float pulso = MathF.Sin(Tiempo * 2f + luz.X * 0.01f) * 6;
            Dibujo.Resplandor(g, luz.X, luz.Y - 8, 62 + pulso, datos.ColorLuz, 75);
        }
        // IRIS también brilla en la oscuridad
        Dibujo.Resplandor(g, mapa.PosicionNPC.X, mapa.PosicionNPC.Y - 18, 50, Paleta.Cian, 70);
        // Los ojos de los enemigos cercanos se ven en la oscuridad
        foreach (Enemigo e in enemigos)
        {
            if (!EnPantalla(e.X, e.Y, cx, cy, 40)) continue;
            Dibujo.Resplandor(g, e.X, e.Y - e.Radio * 0.4f, e.Radio * 0.9f, e.Color, 60);
        }
    }

    private void DibujarPortal(Graphics g)
    {
        if (!portalActivo) return;
        float pulso = 0.5f + 0.5f * MathF.Sin(Tiempo * 4f);
        Dibujo.Resplandor(g, portal.X, portal.Y, 110 + pulso * 15, datos.Acento, 150);

        GraphicsState guardado = g.Save();
        g.TranslateTransform(portal.X, portal.Y);
        for (int i = 0; i < 3; i++)
        {
            g.RotateTransform(Tiempo * 60f + i * 40);
            using Pen aro = new Pen(Color.FromArgb(200 - i * 50, 230, 220, 255), 3f - i * 0.7f);
            g.DrawEllipse(aro, -42 + i * 8, -26 + i * 5, 84 - i * 16, 52 - i * 10);
        }
        g.Restore(guardado);

        Dibujo.Resplandor(g, portal.X, portal.Y, 30, Color.White, 220);
        Artistas.DibujarFragmento(g, portal.X, portal.Y - 70 + MathF.Sin(Tiempo * 2) * 5, 16, datos.Acento, Tiempo * 50, true);
    }

    private void DibujarGolpe(Graphics g)
    {
        if (jugador.AnimGolpe <= 0) return;
        float avance = 1f - jugador.AnimGolpe / 0.2f;
        float grados = jugador.AnguloGolpe * 180f / MathF.PI;
        float barrido = 150f * Math.Min(1f, avance * 1.6f);
        int alfa = (int)(230 * (1 - avance * 0.7f));
        RectangleF arco = new RectangleF(jugador.X - 58, jugador.Y - 8 - 58, 116, 116);

        using (Pen exterior = new Pen(Dibujo.ConAlfa(Paleta.MoradoClaro, alfa / 2), 14f))
        {
            exterior.StartCap = LineCap.Round;
            exterior.EndCap = LineCap.Round;
            g.DrawArc(exterior, arco, grados - 75, barrido);
        }
        using Pen interior = new Pen(Color.FromArgb(alfa, 255, 255, 255), 5f);
        interior.StartCap = LineCap.Round;
        interior.EndCap = LineCap.Round;
        g.DrawArc(interior, arco, grados - 75, barrido);
    }

    private void DibujarProyectiles(Graphics g)
    {
        foreach (Proyectil p in proyectiles)
        {
            Dibujo.Resplandor(g, p.X, p.Y, p.Radio * 3f, p.Color, 170);
            pincel.Color = Dibujo.Mezclar(p.Color, Color.White, 0.6f);
            g.FillEllipse(pincel, p.X - p.Radio * 0.7f, p.Y - p.Radio * 0.7f, p.Radio * 1.4f, p.Radio * 1.4f);
        }
    }

    private void DibujarParticulas(Graphics g)
    {
        foreach (Particula p in particulas)
        {
            float vida = 1f - p.Progreso;
            float tam = p.Tam * (0.4f + 0.6f * vida);
            pincel.Color = Dibujo.ConAlfa(p.Color, (int)(70 * vida));
            g.FillEllipse(pincel, p.X - tam * 2, p.Y - tam * 2, tam * 4, tam * 4);
            pincel.Color = Dibujo.ConAlfa(p.Color, (int)(230 * vida));
            g.FillEllipse(pincel, p.X - tam, p.Y - tam, tam * 2, tam * 2);
        }
    }

    private void DibujarTextos(Graphics g)
    {
        foreach (TextoFlotante t in textos)
        {
            int alfa = (int)(255 * Math.Min(1f, t.Vida / 0.4f));
            Font fuente = t.Grande ? Paleta.FuenteNumero : Paleta.FuenteChicaNegrita;
            Dibujo.TextoSombra(g, t.Texto, fuente, Dibujo.ConAlfa(t.Color, alfa), t.X, t.Y);
        }
    }

    private void DibujarAviso(Graphics g)
    {
        if (avisoInteraccion == null || estado != Estado.Jugando) return;
        SizeF medida = g.MeasureString(avisoInteraccion, Paleta.FuenteChicaNegrita);
        float flota = MathF.Sin(Tiempo * 4f) * 3f;
        RectangleF caja = new RectangleF(posicionAviso.X - medida.Width / 2 - 12, posicionAviso.Y - 30 + flota, medida.Width + 24, 28);
        Dibujo.Panel(g, caja, 10, Color.FromArgb(220, 16, 10, 40), Paleta.Lavanda, 1.5f);
        pincel.Color = Color.White;
        g.DrawString(avisoInteraccion, Paleta.FuenteChicaNegrita, pincel, caja, Dibujo.CentroTotal);
    }

    // ============================================================
    //  HUD (vida, maná, objetivo, minimapa, inventario)
    // ============================================================
    private void DibujarHUD(Graphics g)
    {
        // ---- Panel del jugador ----
        Dibujo.Panel(g, new RectangleF(16, 16, 340, 112), 16, Paleta.PanelOscuro, Color.FromArgb(130, 150, 110, 255), 1.5f);
        RectangleF retrato = new RectangleF(28, 28, 72, 72);
        Dibujo.Panel(g, retrato, 36, Color.FromArgb(40, 26, 90), Paleta.Lavanda, 2f);
        GraphicsState estadoRetrato = g.Save();
        using (GraphicsPath circulo = new GraphicsPath())
        {
            circulo.AddEllipse(retrato);
            g.SetClip(circulo, CombineMode.Intersect);
        }
        Artistas.DibujarHeroe(g, 64, 133, 2.1f, 1, Tiempo, false);
        g.Restore(estadoRetrato);

        pincel.Color = Paleta.Blanco;
        g.DrawString(partida.Nombre, Paleta.FuenteNegrita, pincel, 112, 22);
        RectangleF insignia = new RectangleF(290, 24, 56, 22);
        Dibujo.Panel(g, insignia, 11, Color.FromArgb(200, 90, 60, 20), Paleta.Oro, 1f);
        pincel.Color = Paleta.Oro;
        g.DrawString("NV " + partida.Nivel, Paleta.FuenteChicaNegrita, pincel, insignia, Dibujo.CentroTotal);

        RectangleF barraVida = new RectangleF(112, 52, 232, 18);
        Dibujo.Barra(g, barraVida, jugador.Vida / (float)jugador.VidaMax, Paleta.Vida);
        pincel.Color = Color.White;
        g.DrawString(jugador.Vida + " / " + jugador.VidaMax, Paleta.FuenteChicaNegrita, pincel, barraVida, Dibujo.CentroTotal);

        RectangleF barraMana = new RectangleF(112, 76, 232, 14);
        Dibujo.Barra(g, barraMana, jugador.Mana / jugador.ManaMax, Paleta.Mana);

        Dibujo.Barra(g, new RectangleF(112, 98, 232, 9), partida.XP / (float)partida.XPNecesaria, Paleta.Oro);
        pincel.Color = Paleta.Gris;
        g.DrawString("XP", Paleta.FuenteChicaNegrita, pincel, 112, 108);

        // ---- Objetivo ----
        RectangleF objetivo = new RectangleF(16, 138, 340, 60);
        Dibujo.Panel(g, objetivo, 14, Paleta.PanelOscuro, Color.FromArgb(110, 150, 110, 255), 1.5f);
        Dibujo.Diamante(g, 34, 158, 6, Paleta.Oro);
        pincel.Color = Paleta.Lavanda;
        g.DrawString("OBJETIVO", Paleta.FuenteChicaNegrita, pincel, 46, 148);
        pincel.Color = Paleta.Blanco;
        g.DrawString(TextoObjetivo(), Paleta.FuenteNegrita, pincel, 30, 168);

        DibujarMiniMapa(g);
        DibujarInventario(g);

        // ---- Barra del jefe ----
        if (jefeDespierto && jefe.Vivo)
        {
            Dibujo.TextoSombra(g, datos.NombreJefe, Paleta.FuenteSubtitulo, Paleta.Rojo, Ancho / 2f, 16);
            Dibujo.Barra(g, new RectangleF(390, 50, 500, 18), jefe.Vida / (float)jefe.VidaMax, Paleta.Rojo);
        }

        pincel.Color = Color.FromArgb(150, 200, 190, 255);
        g.DrawString("ESPACIO golpe · K orbe · SHIFT impulso · E usar · Q poción · M mapa · ESC pausa",
                     Paleta.FuenteChica, pincel, new RectangleF(330, Alto - 30, Ancho - 660, 24), Dibujo.CentroTotal);
    }

    private string TextoObjetivo()
    {
        if (portalActivo) return "Entra al portal de luz";
        if (puertaAbierta) return "Vence a " + datos.JefeCorto;
        if (jugador.TieneLlave) return "Abre la puerta sellada (E)";
        return "Encuentra la Llave del Sello";
    }

    private void DibujarMiniMapa(Graphics g)
    {
        RectangleF zona = new RectangleF(Ancho - 228, 16, 212, 142);
        Dibujo.Panel(g, zona, 12, Paleta.PanelOscuro, Color.FromArgb(130, 150, 110, 255), 1.5f);
        float x0 = zona.X + 6, y0 = zona.Y + 6;
        if (miniMapa != null)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(miniMapa, x0, y0, miniMapa.Width, miniMapa.Height);
        }
        DibujarMarcas(g, x0, y0, 5f / Mapa.Tam, 3f);
        Dibujo.TextoCentrado(g, datos.Nombre.ToUpper(), Paleta.FuenteChicaNegrita, Paleta.Lavanda, zona.X + zona.Width / 2, zona.Bottom + 4);
    }

    // Puntos del jugador, IRIS, jefe y portal sobre un mapa.
    private void DibujarMarcas(Graphics g, float x0, float y0, float escala, float tam)
    {
        bool parpadeo = (int)(Tiempo * 3) % 2 == 0;

        if (EstaExplorado(mapa.PosicionNPC))
        {
            pincel.Color = Paleta.Cian;
            g.FillEllipse(pincel, x0 + mapa.PosicionNPC.X * escala - tam, y0 + mapa.PosicionNPC.Y * escala - tam, tam * 2, tam * 2);
        }
        if (jefe.Vivo && EstaExplorado(new PointF(jefe.X, jefe.Y)))
        {
            pincel.Color = Paleta.Rojo;
            g.FillEllipse(pincel, x0 + jefe.X * escala - tam * 1.5f, y0 + jefe.Y * escala - tam * 1.5f, tam * 3, tam * 3);
        }
        if (portalActivo)
        {
            pincel.Color = Paleta.Lavanda;
            g.FillEllipse(pincel, x0 + portal.X * escala - tam * 1.5f, y0 + portal.Y * escala - tam * 1.5f, tam * 3, tam * 3);
        }
        pincel.Color = parpadeo ? Color.White : Paleta.Oro;
        g.FillEllipse(pincel, x0 + jugador.X * escala - tam, y0 + jugador.Y * escala - tam, tam * 2, tam * 2);
    }

    private bool EstaExplorado(PointF punto)
    {
        int c = (int)(punto.X / Mapa.Tam), f = (int)(punto.Y / Mapa.Tam);
        if (c < 0 || f < 0 || c >= mapa.Columnas || f >= mapa.Filas) return false;
        return mapa.Explorado[c, f];
    }

    private void DibujarInventario(Graphics g)
    {
        RectangleF zona = new RectangleF(16, Alto - 64, 300, 48);
        Dibujo.Panel(g, zona, 14, Paleta.PanelOscuro, Color.FromArgb(130, 150, 110, 255), 1.5f);

        Artistas.IconoGema(g, zona.X + 26, zona.Y + 24, 11);
        pincel.Color = Paleta.Blanco;
        g.DrawString(partida.Gemas.ToString(), Paleta.FuenteNegrita, pincel, zona.X + 42, zona.Y + 13);

        Artistas.IconoPocion(g, zona.X + 112, zona.Y + 26, 11);
        g.DrawString(partida.Pociones + "  [Q]", Paleta.FuenteNegrita, pincel, zona.X + 128, zona.Y + 13);

        if (jugador.TieneLlave)
        {
            Dibujo.Resplandor(g, zona.X + 245, zona.Y + 24, 26, Paleta.Oro, 120);
            Artistas.IconoLlave(g, zona.X + 245, zona.Y + 24, 13);
        }

        // Fragmentos (abajo a la derecha)
        RectangleF fragmentos = new RectangleF(Ancho - 236, Alto - 64, 220, 48);
        Dibujo.Panel(g, fragmentos, 14, Paleta.PanelOscuro, Color.FromArgb(130, 150, 110, 255), 1.5f);
        pincel.Color = Paleta.Lavanda;
        g.DrawString("NEXUS", Paleta.FuenteChicaNegrita, pincel, fragmentos.X + 14, fragmentos.Y + 15);
        for (int i = 0; i < 4; i++)
        {
            bool tiene = partida.Fragmentos[i];
            Color color = tiene ? DatosMundo.Todos[i].Acento : Color.FromArgb(70, 60, 100);
            Artistas.DibujarFragmento(g, fragmentos.X + 96 + i * 32, fragmentos.Y + 24, 11, color, 0, tiene);
        }
    }

    private void DibujarBanner(Graphics g)
    {
        float t = bannerTiempo;
        float alfa = 1f;
        if (t > DuracionBanner - 0.4f) alfa = (DuracionBanner - t) / 0.4f;
        if (t < 0.6f) alfa = t / 0.6f;
        alfa = Math.Clamp(alfa, 0f, 1f);

        RectangleF franja = new RectangleF(0, 238, Ancho, 110);
        using (LinearGradientBrush fondo = new LinearGradientBrush(franja, Color.Black, Color.Black, 0f))
        {
            ColorBlend mezcla = new ColorBlend(3);
            mezcla.Colors = new Color[] { Color.FromArgb(0, 0, 0, 0), Color.FromArgb((int)(170 * alfa), 6, 3, 18), Color.FromArgb(0, 0, 0, 0) };
            mezcla.Positions = new float[] { 0f, 0.5f, 1f };
            fondo.InterpolationColors = mezcla;
            g.FillRectangle(fondo, franja);
        }
        Dibujo.TextoBrillante(g, bannerTitulo, Paleta.FuenteTitulo, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * alfa)),
                              bannerColor, Ancho / 2f, 246, alfa);
        Dibujo.TextoSombra(g, bannerSub, Paleta.FuenteNormal, Dibujo.ConAlfa(Paleta.Lavanda, (int)(255 * alfa)), Ancho / 2f, 310);
    }

    private void DibujarDialogo(Graphics g)
    {
        RectangleF caja = new RectangleF(190, 540, 900, 150);
        Dibujo.Panel(g, caja, 18, Color.FromArgb(235, 14, 10, 36), Paleta.MoradoClaro, 2f);
        Artistas.DibujarIris(g, caja.X + 75, caja.Y + 72, 1.7f, Tiempo);

        pincel.Color = Paleta.Cian;
        g.DrawString("IRIS", Paleta.FuenteSubtitulo, pincel, caja.X + 150, caja.Y + 14);
        pincel.Color = Paleta.Gris;
        g.DrawString((lineaDialogo + 1) + " / " + dialogo.Length + "    ESC para saltar", Paleta.FuenteChica, pincel, caja.Right - 220, caja.Y + 18);

        string linea = LineaActual();
        int cantidad = Math.Min(linea.Length, (int)letras);
        pincel.Color = Paleta.Blanco;
        g.DrawString(linea.Substring(0, cantidad), Paleta.FuenteDialogo, pincel, new RectangleF(caja.X + 150, caja.Y + 50, caja.Width - 190, 90));

        if (cantidad >= linea.Length && (int)(Tiempo * 3) % 2 == 0)
        {
            PointF[] flecha = { new PointF(caja.Right - 40, caja.Bottom - 28), new PointF(caja.Right - 24, caja.Bottom - 28), new PointF(caja.Right - 32, caja.Bottom - 18) };
            pincel.Color = Paleta.Lavanda;
            g.FillPolygon(pincel, flecha);
        }
    }

    private void DibujarPausa(Graphics g)
    {
        pincel.Color = Color.FromArgb(175, 4, 2, 14);
        g.FillRectangle(pincel, 0, 0, Ancho, Alto);
        Dibujo.TextoBrillante(g, "PAUSA", Paleta.FuenteTitulo, Paleta.Blanco, Paleta.MoradoClaro, 290, 170, 1f);
        foreach (Boton b in botonesPausa) b.Dibujar(g, Tiempo);

        // Resumen del mundo o la lista de controles
        RectangleF panel = new RectangleF(560, 170, 600, 380);
        Dibujo.Panel(g, panel, 18, Paleta.PanelOscuro, Color.FromArgb(150, 150, 110, 255), 1.5f);
        if (verControles)
        {
            string[] lineas =
            {
                "W A S D / Flechas  ·  moverse",
                "ESPACIO / clic izquierdo  ·  golpe de luz",
                "K / clic derecho  ·  orbe de luz (15 maná)",
                "SHIFT  ·  impulso (esquiva el daño)",
                "E  ·  abrir cofres, puertas y hablar",
                "Q  ·  beber poción (+60 vida)",
                "M  ·  mapa grande      F11  ·  pantalla completa"
            };
            Dibujo.TextoCentrado(g, "CONTROLES", Paleta.FuenteSubtitulo, Paleta.Lavanda, panel.X + panel.Width / 2, panel.Y + 20);
            pincel.Color = Paleta.Blanco;
            for (int i = 0; i < lineas.Length; i++)
            {
                g.DrawString(lineas[i], Paleta.FuenteNormal, pincel, panel.X + 36, panel.Y + 74 + i * 40);
            }
        }
        else
        {
            Dibujo.TextoCentrado(g, datos.Nombre.ToUpper(), Paleta.FuenteSubtitulo, Paleta.Lavanda, panel.X + panel.Width / 2, panel.Y + 20);
            Bitmap imagen = Ilustraciones.TarjetaMundo(indiceMundo, 540, 180);
            g.DrawImage(imagen, panel.X + 30, panel.Y + 64, 540, 180);
            pincel.Color = Paleta.Blanco;
            g.DrawString("Objetivo: " + TextoObjetivo(), Paleta.FuenteNegrita, pincel, panel.X + 30, panel.Y + 262);
            g.DrawString("Criaturas en este mundo: " + enemigos.Count, Paleta.FuenteNormal, pincel, panel.X + 30, panel.Y + 296);
            g.DrawString("Nivel " + partida.Nivel + "   ·   " + partida.Gemas + " gemas   ·   " + partida.Pociones + " pociones",
                         Paleta.FuenteNormal, pincel, panel.X + 30, panel.Y + 328);
        }
    }

    private void DibujarMapaGrande(Graphics g)
    {
        pincel.Color = Color.FromArgb(200, 4, 2, 14);
        g.FillRectangle(pincel, 0, 0, Ancho, Alto);
        Dibujo.TextoBrillante(g, "MAPA · " + datos.Nombre.ToUpper(), Paleta.FuenteSubtitulo, Paleta.Blanco, Paleta.MoradoClaro, Ancho / 2f, 40, 1f);

        float tam = 20;
        float x0 = (Ancho - mapa.Columnas * tam) / 2;
        float y0 = 86;
        Dibujo.Panel(g, new RectangleF(x0 - 10, y0 - 10, mapa.Columnas * tam + 20, mapa.Filas * tam + 20), 14,
                     Paleta.PanelOscuro, Paleta.MoradoClaro, 1.5f);
        if (miniMapa != null)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(miniMapa, x0, y0, mapa.Columnas * tam, mapa.Filas * tam);
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }
        DibujarMarcas(g, x0, y0, tam / Mapa.Tam, 7f);

        // Leyenda
        string[] nombres = { "Tú", "IRIS", "Cofre", "Puerta sellada", "Jefe", "Portal" };
        Color[] colores = { Color.White, Paleta.Cian, Paleta.Oro, Paleta.Rojo, Paleta.Rojo, Paleta.Lavanda };
        float x = 250;
        for (int i = 0; i < nombres.Length; i++)
        {
            pincel.Color = colores[i];
            g.FillEllipse(pincel, x, 636, 12, 12);
            pincel.Color = Paleta.Blanco;
            g.DrawString(nombres[i], Paleta.FuenteChica, pincel, x + 18, 632);
            x += 140;
        }
        Dibujo.TextoCentrado(g, "M, ESC o clic para cerrar", Paleta.FuenteChica, Paleta.Gris, Ancho / 2f, 680);
    }

    private void DibujarCaido(Graphics g)
    {
        float alfa = Math.Min(1f, tiempoEstado / 1f);
        pincel.Color = Color.FromArgb((int)(200 * alfa), 30, 4, 14);
        g.FillRectangle(pincel, 0, 0, Ancho, Alto);

        Dibujo.TextoBrillante(g, "HAS CAÍDO", Paleta.FuenteLogo, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * alfa)),
                              Paleta.Rojo, Ancho / 2f, 180, alfa);
        Dibujo.TextoSombra(g, "La luz aún no se apaga, " + partida.Nombre + "...", Paleta.FuenteDialogo,
                           Dibujo.ConAlfa(Paleta.Lavanda, (int)(255 * alfa)), Ancho / 2f, 340);

        if (tiempoEstado >= 1.2f)
        {
            foreach (Boton b in botonesCaido) b.Dibujar(g, Tiempo);
        }
    }

    private void DibujarFragmentoRecuperado(Graphics g)
    {
        float alfa = Math.Min(1f, tiempoEstado / 0.8f);
        pincel.Color = Color.FromArgb((int)(215 * alfa), 6, 3, 18);
        g.FillRectangle(pincel, 0, 0, Ancho, Alto);

        // Rayos de luz que giran
        using (Pen rayo = new Pen(Dibujo.ConAlfa(datos.Acento, (int)(60 * alfa)), 8f))
        {
            for (int i = 0; i < 10; i++)
            {
                float a = Tiempo * 0.5f + i * MathF.PI / 5;
                g.DrawLine(rayo, 640, 250, 640 + MathF.Cos(a) * 600, 250 + MathF.Sin(a) * 600);
            }
        }
        float tam = 60 * Math.Min(1f, tiempoEstado / 0.6f);
        Artistas.DibujarFragmento(g, 640, 250, tam, datos.Acento, MathF.Sin(Tiempo * 2) * 12, true);

        string titulo = fragmentoNuevo ? "¡FRAGMENTO RECUPERADO!" : "¡MUNDO SUPERADO OTRA VEZ!";
        Dibujo.TextoBrillante(g, titulo, Paleta.FuenteTitulo, Dibujo.ConAlfa(Paleta.Blanco, (int)(255 * alfa)), datos.Acento, 640, 370, alfa);
        Dibujo.TextoSombra(g, "Fragmentos del Nexus: " + partida.CantidadFragmentos + " / 4", Paleta.FuenteSubtitulo,
                           Dibujo.ConAlfa(Paleta.Lavanda, (int)(255 * alfa)), 640, 440);

        string mensaje = "";
        if (partida.CantidadFragmentos >= 4 && fragmentoNuevo) mensaje = "Los cuatro fragmentos están juntos... el Nexus despierta.";
        else if (fragmentoNuevo && partida.MundoDisponible(3) && !partida.Fragmentos[3]) mensaje = "Un camino hacia EL ABISMO se ha abierto...";
        if (mensaje.Length > 0)
        {
            Dibujo.TextoSombra(g, mensaje, Paleta.FuenteDialogo, Dibujo.ConAlfa(Paleta.Oro, (int)(255 * alfa)), 640, 490);
        }

        if (tiempoEstado >= 1.5f)
        {
            float parpadeo = 0.5f + 0.5f * MathF.Sin(Tiempo * 4f);
            Dibujo.TextoCentrado(g, "ENTER para continuar", Paleta.FuenteSubtitulo,
                                 Dibujo.ConAlfa(Paleta.Lavanda, (int)(120 + 135 * parpadeo)), 640, 600);
        }
    }
}
