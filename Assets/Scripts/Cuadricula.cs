/*
 * Archivo:      Cuadricula.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Representa el escenario como un MUNDO DISCRETO, igual
 *               que el tablero de ajedrez visto en clase: el área de
 *               juego se divide en celdas de 1 x 1 unidades y cada celda
 *               puede estar libre o bloqueada por un obstáculo.
 *
 *               El algoritmo A* trabaja sobre esta cuadrícula para
 *               encontrar la ruta, aunque después los personajes se
 *               desplazan de forma continua entre los centros de las
 *               celdas (lógica discreta, movimiento fluido).
 *
 *               También ofrece funciones de apoyo: convertir entre
 *               posiciones del mundo y celdas, saber si un punto es
 *               transitable y saber si una línea recta entre dos puntos
 *               cruza algún obstáculo (línea libre).
 */

using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public class Cuadricula : MonoBehaviour
{
    // Referencia global para que cualquier script consulte la cuadrícula
    public static Cuadricula Instancia { get; private set; }

    // Mitad del tamaño del área de juego (de -limite a +limite)
    public int limite = 19;

    // Margen que se agrega a cada obstáculo para que el cuerpo del
    // personaje no se encime con él
    public float margen = .45f;

    // Celdas por lado y matriz de celdas bloqueadas
    public int Columnas { get; private set; }
    bool[,] bloqueada;

    /*
     * Awake se ejecuta antes que Start de los demás scripts, para que la
     * cuadrícula ya exista cuando los personajes la consulten.
     */
    void Awake()
    {
        Instancia = this;
        Construir(FindObjectsByType<Obstaculo>(FindObjectsSortMode.None));
    }

    /*
     * Construir
     * Crea la matriz de celdas y marca como bloqueadas las que caen
     * dentro de algún obstáculo.
     * Recibe: los obstáculos de la escena.
     */
    public void Construir(Obstaculo[] obstaculos)
    {
        Columnas = limite * 2 + 1;
        bloqueada = new bool[Columnas, Columnas];
        for (int x = 0; x < Columnas; x++)
        {
            for (int z = 0; z < Columnas; z++)
            {
                Vector3 centro = Centro(new Vector2Int(x, z));
                foreach (Obstaculo o in obstaculos)
                {
                    if (o && o.Contiene(centro, margen))
                    {
                        bloqueada[x, z] = true;
                        break;
                    }
                }
            }
        }
    }

    /*
     * Bloquear
     * Cambia el estado de una celda (se usa en las pruebas).
     */
    public void Bloquear(Vector2Int c, bool valor)
    {
        if (Dentro(c)) bloqueada[c.x, c.y] = valor;
    }

    /*
     * Celda
     * Convierte una posición del mundo en la celda que la contiene.
     */
    public Vector2Int Celda(Vector3 p)
    {
        return new Vector2Int(Mathf.FloorToInt(p.x + .5f) + limite, Mathf.FloorToInt(p.z + .5f) + limite);
    }

    /*
     * Centro
     * Convierte una celda en la posición del mundo de su centro.
     */
    public Vector3 Centro(Vector2Int c)
    {
        return new Vector3(c.x - limite, 0, c.y - limite);
    }

    // Indica si la celda existe dentro de la cuadrícula
    public bool Dentro(Vector2Int c)
    {
        return c.x >= 0 && c.y >= 0 && c.x < Columnas && c.y < Columnas;
    }

    // Indica si la celda existe y no está bloqueada
    public bool Transitable(Vector2Int c)
    {
        return Dentro(c) && !bloqueada[c.x, c.y];
    }

    // Indica si un punto del mundo está en una celda transitable
    public bool Libre(Vector3 p)
    {
        return Transitable(Celda(p));
    }

    /*
     * LineaLibre
     * Revisa si se puede ir en línea recta de un punto a otro sin
     * pisar celdas bloqueadas, tomando muestras cada cuarto de unidad.
     * Recibe: el punto de partida y el de llegada.
     * Regresa: verdadero si no hay obstáculos en medio.
     */
    public bool LineaLibre(Vector3 a, Vector3 b)
    {
        a.y = 0; b.y = 0;
        float distancia = Vector3.Distance(a, b);
        int muestras = Mathf.CeilToInt(distancia / .25f);
        for (int i = 0; i <= muestras; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, muestras == 0 ? 0 : (float)i / muestras);
            if (!Libre(p)) return false;
        }
        return true;
    }

    /*
     * CeldaLibreCercana
     * Si una celda está bloqueada (por ejemplo, el jugador pegado a un
     * muro), busca la celda libre más cercana recorriendo anillos cada
     * vez más grandes alrededor de ella.
     */
    public Vector2Int CeldaLibreCercana(Vector2Int c)
    {
        if (Transitable(c)) return c;
        for (int radio = 1; radio < Columnas; radio++)
        {
            for (int dx = -radio; dx <= radio; dx++)
            {
                for (int dz = -radio; dz <= radio; dz++)
                {
                    if (Mathf.Abs(dx) != radio && Mathf.Abs(dz) != radio) continue;
                    Vector2Int v = new Vector2Int(c.x + dx, c.y + dz);
                    if (Transitable(v)) return v;
                }
            }
        }
        return c;
    }

    /*
     * CeldasBloqueadas
     * Regresa la lista de celdas bloqueadas (para dibujarlas en el
     * minimapa y en la vista de depuración).
     */
    public List<Vector2Int> CeldasBloqueadas()
    {
        List<Vector2Int> lista = new List<Vector2Int>();
        for (int x = 0; x < Columnas; x++)
            for (int z = 0; z < Columnas; z++)
                if (bloqueada[x, z]) lista.Add(new Vector2Int(x, z));
        return lista;
    }
}
