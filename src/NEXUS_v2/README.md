# NEXUS v2.0: El reino te espera

**Tipo:** aventura y acción en tiempo real con exploración de mapas
**Tecnología:** C# · .NET 10 · Windows Forms (todo se dibuja con GDI+, sin imágenes externas)

> Hace mil años, el **NEXUS** unía cuatro mundos con su luz. La oscuridad del Abismo lo partió en cuatro fragmentos. Tú eres el **Portador de la Luz**: recorre los mundos, vence a sus guardianes y restaura el Nexus.

---

## 1. Cómo ejecutarlo
1. Abre `NEXUS_v2.csproj` en **Visual Studio**.
2. Presiona **F5**. El juego se abre maximizado (con **F11** pasas a pantalla completa).

---

## 2. Cómo se juega
1. **Intro animada:** se cuenta la historia. Cualquier tecla la adelanta.
2. **Menú:** escribe tu nombre y pulsa **INICIAR AVENTURA**. Si ya jugaste antes, aparece **CONTINUAR**.
3. **Elige un mundo:** hay 4 tarjetas. *El Abismo* se abre cuando tienes los otros 3 fragmentos.
4. **En cada mundo:**
   1. Busca el **cofre morado que brilla**: tiene la **Llave del Sello**.
   2. Ve a la **puerta sellada** (roja en el mapa) y pulsa **E**.
   3. Vence al **jefe** del mundo.
   4. Entra al **portal de luz** y recupera el fragmento.
5. Con los 4 fragmentos, el Nexus se restaura y se ve el **final**.

### Controles
| Tecla | Acción |
|---|---|
| `W A S D` / flechas | Moverse |
| `ESPACIO` / clic izquierdo | Golpe de luz (mantén para golpear seguido; con el mouse apuntas) |
| `K` / clic derecho | Orbe de luz a distancia (15 de maná) |
| `SHIFT` | Impulso: un deslizamiento rápido en el que no recibes daño |
| `E` | Abrir cofres y puertas, hablar con IRIS |
| `Q` | Beber poción (+60 de vida) |
| `M` | Mapa grande |
| `ESC` / `P` | Pausa |
| `F11` | Pantalla completa |

### Mundos
| Mundo | Criaturas | Jefe | Detalle |
|---|---|---|---|
| Reino olvidado | Espectros y guardias de piedra | El Rey Olvidado | Trampas de pinchos |
| Cueva cristalina | Gólems de cristal y ecos | El Coloso de Cuarzo | Muy oscuro; los cristales brillan |
| Bosque encantado | Hongos saltarines y espíritus | La Reina Micelia | Ríos y hongos gigantes |
| El abismo | Sombras del vacío y almas perdidas | El Devorador del Vacío | Grietas que hacen daño |

### Objetos
| Objeto | Efecto |
|---|---|
| Gema | Se suma a tu colección |
| Corazón | +25 de vida |
| Orbe azul | +35 de maná |
| Poción | +1 poción en el inventario |
| Llave del Sello | Abre la puerta del jefe |

Al vencer enemigos ganas **XP**. Cuando subes de **nivel**, aumentan tu vida, tu maná y tu ataque.

---

## 3. Estructura del proyecto
```
NEXUS_v2/
├── Program.cs              Punto de entrada
├── FormJuego.cs            Ventana, bucle del juego (60 fps), teclado, mouse y fundidos
├── Nucleo/
│   ├── Entrada.cs          Teclas presionadas
│   ├── Partida.cs          Progreso, guardado y configuración
│   └── Sonido.cs           Efectos de sonido generados con ondas
├── Graficos/
│   ├── Paleta.cs           Colores y fuentes
│   ├── Dibujo.cs           Paneles, textos con brillo, barras, resplandores
│   ├── Artistas.cs         Héroe, IRIS, enemigos, fragmentos e iconos
│   └── Ilustraciones.cs    Fondo del menú y dibujos de los 4 mundos
├── Interfaz/
│   ├── Boton.cs            Botones animados
│   └── Mariposa.cs         Mariposas de luz
├── Entidades/
│   ├── Jugador.cs, Enemigo.cs, Recogible.cs
│   └── Efectos.cs          Partículas, textos flotantes, proyectiles
├── Mundo/
│   ├── DatosMundo.cs       Datos y planos (texto) de los 4 mundos
│   └── Mapa.cs             Matriz de casillas, choques, fondo y minimapa
└── Escenas/
    ├── Escena.cs           Clase base (herencia)
    ├── EscenaIntro.cs      Intro animada
    ├── EscenaMenu.cs       Menú principal
    ├── EscenaConfiguracion.cs
    ├── EscenaMundos.cs     Selección de mundo
    ├── EscenaAventura.cs   El juego en sí
    └── EscenaFinal.cs      Final del juego
```

## 4. Temas de programación
| Tema | Dónde |
|---|---|
| Herencia y polimorfismo | `Escena` → `EscenaIntro`, `EscenaMenu`, `EscenaAventura`… (`override`) |
| Matrices | `char[,] celdas`, `bool[,] Explorado` en `Mapa.cs` |
| Ciclos anidados | Leer el plano, pintar el mapa, minimapa, explorar |
| Listas | Enemigos, partículas, proyectiles, objetos |
| Enumeraciones | `TipoEnemigo`, `TipoRecogible`, `Estado` de la aventura |
| SQL Server | `Nucleo/RepositorioPartidasSql.cs` (guardar y recuperar JSON en `dbo.Partida`) |

## Persistencia en SQL Server

La partida se guarda en la tabla `dbo.Partida` de la base `NEXUS`. Antes de jugar, ejecuta `database/01_crear_base.sql` en SQL Server Management Studio. De forma predeterminada, la aplicación se conecta a `(localdb)\MSSQLLocalDB` con autenticación integrada. Para otro servidor, define la variable de entorno `NEXUS_SQL_CONNECTION`. Si SQL Server no está disponible, NEXUS muestra un error de persistencia en vez de descartar el fallo silenciosamente.
