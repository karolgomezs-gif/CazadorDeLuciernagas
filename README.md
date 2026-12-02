# Cazador de Luciérnagas

Minijuego desarrollado en **Unity 6.3** con **C#** para la materia **Videojuegos II** (Universidad Madero, UMAD).

- **Autora:** Karol Nathalia Gómez Serrano
- **Profesor:** Nicolás Arrioja Landa Cosío

## El juego

Eres un explorador que entra de noche a un bosque para recuperar las cinco luces (luciérnagas) que se perdieron en el claro, sin que te atrapen el búho guardián, el murciélago ni el zorro de las sombras.

- Las luciérnagas huyen si te ven de frente: hay que acercarse por la espalda o en **sigilo** (`Ctrl`).
- El búho patrulla una ruta; si entras en su cono de visión, te persigue.
- El murciélago te persigue de forma lenta pero constante cuando te acercas a su zona.
- El **zorro de las sombras** te rastrea con **A\***: encuentra la ruta más corta hacia ti rodeando los troncos y muros, y la vuelve a calcular cada vez que te mueves. Si estás cerca y no hay obstáculos en medio, te **intercepta**. Solo estás a salvo de él en el **santuario** del centro del claro.
- Cuentas con tres vidas y una barra de resistencia para **correr** (`Shift`).

**Controles:** `W A S D` moverse · `Shift` correr · `Ctrl` sigilo · `Esc` pausa · `R` reiniciar · `F1` laboratorio de IA (estados y A\*).

## Algoritmos de inteligencia artificial (vistos en el semestre)

Cada personaje está dirigido por una **máquina de estados finitos**; cada estado ejecuta uno de los algoritmos vistos en clase.

| Personaje | Algoritmos | Comportamiento |
|---|---|---|
| **Zorro de las sombras** | **A\* interactivo**, patrones de movimiento, intercepción, línea de visión | Patrulla con un patrón de pasos; después rastrea al jugador con A\* sobre una cuadrícula, recalculando la ruta cada vez que el jugador cambia de celda. Con línea libre y a menos de 6 m, predice la posición futura del jugador y lo intercepta. |
| Búho guardián | Rutas (waypoints), ver al jugador, línea de visión | Recorre una ruta de puntos. Si ve al jugador (prueba de distancia cuadrada y prueba de ángulo) lo persigue; si lo pierde, va al último lugar donde lo vio y lo busca. |
| Murciélago | Persecución (mundos discretos) | Compara sus coordenadas X y Z con las del jugador. Movimiento en ángulos rectos y diagonales. |
| Luciérnagas | Ver al jugador, huida con línea de visión | Al ver al jugador huyen en dirección contraria; se recuperan cuando queda lejos. |
| Luciérnaga dorada | Huida (mundos discretos) | Ve en 360° y huye comparando coordenadas X y Z. |
| Cazador (jugador) | Máquina de estados, colisión con la cuadrícula | Estados quieto, caminar, correr y sigilo; se desliza a lo largo de los obstáculos. |
| Partida | Máquina de estados, distancia entre dos puntos | Portada, jugando, pausa, victoria y derrota; capturas y golpes por distancia (teorema de Pitágoras). |

### A\* (A estrella)

- El claro se representa como un **mundo discreto**: una cuadrícula de 39 × 39 celdas de 1 m; las celdas que tocan un obstáculo quedan bloqueadas.
- Cada nodo guarda **G** (costo desde el inicio), **H** (heurística hasta la meta), **F = G + H** y su **padre**. Se usan una **lista abierta** y una **lista cerrada**.
- Movimiento en 8 direcciones: costo **10** recto y **14** diagonal, sin cortar esquinas. Heurística de distancia diagonal (no sobreestima, así que la ruta es la más corta).
- **Interactivo:** la ruta se recalcula cuando el jugador cambia de celda (como máximo cada 0,12 s) y cada 0,35 s aunque no se mueva.
- En pantalla se ve la ruta (línea naranja); con `F1` también las celdas bloqueadas y los nodos que revisó A\*.

### Máquina de estados del zorro

```mermaid
stateDiagram-v2
    [*] --> Patron
    Patron --> Rastrear: Jugador fuera del santuario y patrón activo al menos 3 s
    Rastrear --> Aturdido: Alcanzar al jugador a 1,5 m
    Rastrear --> Retornar: Jugador entra al santuario
    Rastrear --> Interceptar: Jugador a menos de 6 m sin obstáculos en medio
    Interceptar --> Aturdido: Alcanzar al jugador a 1,5 m
    Interceptar --> Retornar: Jugador entra al santuario
    Interceptar --> Rastrear: Jugador a más de 8 m u obstáculo en medio
    Aturdido --> Rastrear: Pasan 2,5 s aturdido
    Retornar --> Rastrear: Jugador sale del santuario
    Retornar --> Patron: Llegar a menos de 0,6 m de la guarida
```

| Estado actual \ Nuevo estado | Patrón | Rastrear | Interceptar | Aturdido | Retornar |
|---|---|---|---|---|---|
| **Patrón** | — | Jugador fuera del santuario y patrón ≥ 3 s | | | |
| **Rastrear** | | — | Jugador < 6 m sin obstáculos | Alcanzar al jugador (1,5 m) | Jugador entra al santuario |
| **Interceptar** | | Jugador > 8 m u obstáculo en medio | — | Alcanzar al jugador (1,5 m) | Jugador entra al santuario |
| **Aturdido** | | Pasan 2,5 s | | — | |
| **Retornar** | Llegar a la guarida (< 0,6 m) | Jugador sale del santuario | | | — |

## Capturas

| | |
|---|---|
| ![A* en vivo](Capturas/07-aestrella.png) | ![Intercepción](Capturas/08-intercepcion.png) |
| ![Portada](Capturas/01-portada.png) | ![Juego](Capturas/02-juego.png) |
| ![Pausa](Capturas/03-pausa.png) | ![Estados de la IA](Capturas/04-estados.png) |
| ![Derrota](Capturas/05-derrota.png) | ![Victoria](Capturas/06-victoria.png) |

Vista aérea del claro con los obstáculos:

![Mapa](Capturas/09-mapa-aestrella.png)

## Estructura

```
Assets/
  Scripts/   Código del juego (algoritmos de IA, máquinas de estados, jugador, animaciones, interfaz)
  Editor/    Scripts de editor que construyen la escena y ejecutan las pruebas de lógica
Capturas/    Capturas de pantalla del juego
```

### Scripts principales

| Archivo | Qué hace |
|---|---|
| `AEstrella.cs` | Algoritmo A\* (lista abierta y cerrada, G, H, F, padre) |
| `Cuadricula.cs` | Mundo discreto: celdas libres y bloqueadas, línea libre entre dos puntos |
| `Obstaculo.cs` | Marca una zona rectangular como intransitable |
| `RastreadorIA.cs` | Zorro: máquina de estados con patrón, A\* interactivo, intercepción y retorno |
| `VisorAEstrella.cs` | Dibuja en el juego la ruta de A\*, las celdas bloqueadas y los nodos revisados |
| `MaquinaEstados.cs` | Máquina de estados finitos genérica (tabla de transiciones) |
| `AlgoritmosMovimiento.cs` | Ver al jugador, línea de visión, persecución discreta y rutas |
| `GuardianIA.cs` | Búho: rutas, visión, persecución, búsqueda y retorno |
| `PersecucionSimple.cs` | Murciélago: persecución de mundos discretos |
| `LuciernagaIA.cs` / `HuidaSimple.cs` | Luciérnagas: visión y huida (línea de visión / discreta) |
| `MovimientoJugador.cs` | Cazador: quieto, caminar, correr y sigilo |
| `ControlJuego.cs` | Partida: capturas, vidas, victoria, derrota, pausa y reinicio |
| `InterfazBosque.cs` | Interfaz, minimapa y laboratorio de IA (F1) |
| `Animacion*.cs`, `PulsoVisual.cs` | Animaciones por código con ondas senoidales |

### Pruebas

- `Editor/PruebasLogica.cs`: 29 verificaciones de la máquina de estados, la visión, el movimiento y A\* (ruta óptima, rodear muros, no cortar esquinas, recálculo, meta sin ruta).
- `ValidacionPartida.cs`: 25 pruebas sobre el juego compilado (`CazadorDeLuciernagas.exe -validar`), incluidas las del zorro: patrón → rastreo, ruta por celdas libres, recálculo cuando el jugador se mueve, intercepción y retorno al santuario.

## Cómo ejecutarlo

1. Abrir el proyecto con **Unity 6.3 (6000.3.x)**.
2. Cargar la escena `Assets/Escenas/BosqueLunar.unity`.
3. Presionar **Play**.
