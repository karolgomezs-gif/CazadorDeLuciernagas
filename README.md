# Cazador de Luciérnagas

Minijuego desarrollado en **Unity 6.3** con **C#** para la materia **Videojuegos II** (Universidad Madero, UMAD).

- **Autora:** Karol Nathalia Gómez Serrano
- **Profesor:** Nicolás Arrioja Landa Cosío

## El juego

Eres un explorador que entra de noche a un bosque para recuperar las cinco luces (luciérnagas) que se perdieron en el claro, sin que te atrapen el búho guardián ni el murciélago.

- Las luciérnagas huyen si te ven de frente: hay que acercarse por la espalda o en **sigilo** (`Ctrl`).
- El búho vigila girando sobre su eje; si entras en su cono de visión, te persigue.
- El murciélago te persigue de forma lenta pero constante durante toda la partida.
- Cuentas con tres vidas y una barra de resistencia para **correr** (`Shift`).

**Controles:** `W A S D` moverse · `Shift` correr · `Ctrl` sigilo · `Esc` pausa · `R` reiniciar · `F1` ver la IA.

## Algoritmos de inteligencia artificial (vistos en clase)

| Personaje | Algoritmo | Comportamiento |
|---|---|---|
| Murciélago | Persecución (mundos discretos) | Compara sus coordenadas X y Z contra las del jugador y se mueve en la dirección que lo acerque. Movimiento en ángulos rectos y diagonales. |
| Luciérnaga dorada | Huida (mundos discretos) | Mismo algoritmo en sentido contrario: huye siempre. |
| Búho guardián | Ver al jugador + línea de visión (persecución) | Prueba de distancia (distancia cuadrada) y prueba de ángulo contra su vector *forward*. Si lo ve, rota con `LookAt` y avanza con `Translate`. |
| Luciérnagas | Ver al jugador + línea de visión (huida) | Mismas dos pruebas de visión; al ver al jugador, se orienta hacia él, gira 180° y se aleja. |
| Capturas y golpes | Distancia entre dos puntos | Fórmula derivada del teorema de Pitágoras. |

Las animaciones (caminata, aleteo, flotación, parpadeo de luces) están hechas por código con ondas senoidales sobre el `Transform`.

## Capturas

| | |
|---|---|
| ![Portada](Capturas/01-portada.png) | ![Juego](Capturas/02-juego.png) |
| ![Pausa](Capturas/03-pausa.png) | ![Estados de la IA](Capturas/04-estados.png) |
| ![Derrota](Capturas/05-derrota.png) | ![Victoria](Capturas/06-victoria.png) |

## Estructura

```
Assets/
  Scripts/   Código del juego (algoritmos de IA, jugador, animaciones, interfaz, control de partida)
  Editor/    Scripts de editor que construyen la escena y ejecutan las pruebas de lógica
Capturas/    Capturas de pantalla del juego
```

### Scripts principales

| Archivo | Qué hace |
|---|---|
| `PersecucionSimple.cs` | Algoritmo de persecución de mundos discretos |
| `HuidaSimple.cs` | Algoritmo de huida de mundos discretos |
| `GuardianIA.cs` | Visión (distancia + ángulo) y línea de visión de persecución |
| `LuciernagaIA.cs` | Visión (distancia + ángulo) y línea de visión de huida |
| `MovimientoJugador.cs` | Movimiento del jugador con sus estados (quieto, caminar, correr, sigilo) |
| `ControlJuego.cs` | Conteo de luces, vidas, victoria, derrota y reinicio |
| `CamaraSeguir.cs` | Cámara que sigue al jugador |
| `Animacion*.cs` | Caminata, aleteo, flotación y parpadeo de luces por código |

## Cómo ejecutarlo

1. Abrir el proyecto con **Unity 6.3 (6000.3.x)**.
2. Cargar la escena `Assets/Escenas/BosqueLunar.unity`.
3. Presionar **Play**.
