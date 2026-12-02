/*
 * Archivo:      AEstrella.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Algoritmo de búsqueda de rutas A* (A estrella) sobre la
 *               cuadrícula del escenario.
 *
 *               Cada celda es un NODO que guarda tres valores:
 *                 G = costo real del camino desde el inicio hasta el nodo
 *                 H = costo estimado (heurística) del nodo hasta la meta
 *                 F = G + H, el costo total estimado pasando por el nodo
 *               y una referencia a su PADRE, que es el nodo desde el que
 *               se llegó a él.
 *
 *               Se usan dos listas:
 *                 Lista abierta:  nodos descubiertos pendientes de revisar
 *                 Lista cerrada:  nodos ya revisados
 *
 *               Pasos del algoritmo:
 *                 1. Se agrega el nodo inicial a la lista abierta.
 *                 2. Se toma de la lista abierta el nodo con menor F.
 *                 3. Si es la meta, se reconstruye la ruta siguiendo a
 *                    los padres desde la meta hasta el inicio.
 *                 4. Si no, se pasa a la lista cerrada y se revisan sus
 *                    8 vecinos (horizontales, verticales y diagonales):
 *                    se ignoran los bloqueados o ya cerrados; si el vecino
 *                    es nuevo se calcula su G, H y F y se agrega a la
 *                    lista abierta; si ya estaba y el nuevo camino es más
 *                    barato, se actualizan su G y su padre.
 *                 5. Se repite desde el paso 2. Si la lista abierta se
 *                    vacía, no existe ruta.
 *
 *               Costos: 10 por movimiento recto y 14 por diagonal
 *               (aproximación entera de 10 por la raíz de 2). No se
 *               permite cortar esquinas: una diagonal solo es válida si
 *               las dos celdas rectas que la rodean están libres.
 *
 *               Heurística: distancia diagonal (octil), que nunca
 *               sobreestima el costo real, por lo que A* encuentra la
 *               ruta más corta.
 */

using System.Collections.Generic;
using UnityEngine;

public static class AEstrella
{
    // Costos de movimiento recto y diagonal
    public const int CostoRecto = 10;
    public const int CostoDiagonal = 14;

    /*
     * Nodo de la búsqueda. Es una clase (y no una estructura) porque
     * cada nodo guarda la referencia a su padre.
     */
    public class Nodo
    {
        public Vector2Int celda;
        public int g;
        public int h;
        public int F { get { return g + h; } }
        public Nodo padre;
    }

    // Cantidad de nodos revisados en la última búsqueda (para la interfaz)
    public static int UltimosExplorados { get; private set; }

    // Desplazamientos hacia los 8 vecinos
    static readonly Vector2Int[] vecinos =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    /*
     * Heuristica
     * Distancia diagonal entre dos celdas: se avanza en diagonal todo lo
     * posible y el resto en línea recta.
     * Recibe: las dos celdas.
     * Regresa: el costo estimado entre ellas.
     */
    public static int Heuristica(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dz = Mathf.Abs(a.y - b.y);
        return CostoRecto * (dx + dz) + (CostoDiagonal - 2 * CostoRecto) * Mathf.Min(dx, dz);
    }

    /*
     * Buscar
     * Ejecuta A* entre dos posiciones del mundo.
     * Recibe: la cuadrícula, la posición de inicio, la de la meta y,
     *         opcionalmente, una lista donde se guardan las celdas
     *         exploradas (lista cerrada) para poder dibujarlas.
     * Regresa: la lista de puntos del mundo que forman la ruta, desde
     *          la primera celda después del inicio hasta la meta. Si no
     *          hay ruta, regresa una lista vacía.
     */
    public static List<Vector3> Buscar(Cuadricula mapa, Vector3 inicio, Vector3 meta, List<Vector2Int> explorados = null)
    {
        List<Vector3> ruta = new List<Vector3>();
        if (explorados != null) explorados.Clear();
        UltimosExplorados = 0;
        if (!mapa) return ruta;

        // Si el inicio o la meta caen junto a un muro, usamos la celda
        // libre más cercana
        Vector2Int celdaInicio = mapa.CeldaLibreCercana(mapa.Celda(inicio));
        Vector2Int celdaMeta = mapa.CeldaLibreCercana(mapa.Celda(meta));
        if (!mapa.Transitable(celdaInicio) || !mapa.Transitable(celdaMeta)) return ruta;

        int n = mapa.Columnas;
        Nodo[,] nodos = new Nodo[n, n];        // nodo creado para cada celda
        bool[,] cerrada = new bool[n, n];      // lista cerrada
        List<Nodo> abierta = new List<Nodo>(); // lista abierta

        // Paso 1: el nodo inicial entra a la lista abierta
        Nodo primero = new Nodo { celda = celdaInicio, g = 0, h = Heuristica(celdaInicio, celdaMeta) };
        nodos[celdaInicio.x, celdaInicio.y] = primero;
        abierta.Add(primero);

        while (abierta.Count > 0)
        {
            // Paso 2: el nodo con menor F (en empate, el de menor H)
            Nodo actual = abierta[0];
            for (int i = 1; i < abierta.Count; i++)
            {
                Nodo candidato = abierta[i];
                if (candidato.F < actual.F || (candidato.F == actual.F && candidato.h < actual.h))
                    actual = candidato;
            }

            // Paso 3: ¿llegamos a la meta? Reconstruimos la ruta
            if (actual.celda == celdaMeta)
            {
                Nodo paso = actual;
                while (paso.padre != null)
                {
                    ruta.Add(mapa.Centro(paso.celda));
                    paso = paso.padre;
                }
                ruta.Reverse();
                return ruta;
            }

            // Paso 4: pasar el nodo a la lista cerrada y revisar vecinos
            abierta.Remove(actual);
            cerrada[actual.celda.x, actual.celda.y] = true;
            UltimosExplorados++;
            if (explorados != null) explorados.Add(actual.celda);

            foreach (Vector2Int d in vecinos)
            {
                Vector2Int v = actual.celda + d;
                if (!mapa.Transitable(v) || cerrada[v.x, v.y]) continue;

                bool diagonal = d.x != 0 && d.y != 0;
                if (diagonal)
                {
                    // Sin cortar esquinas
                    if (!mapa.Transitable(new Vector2Int(actual.celda.x + d.x, actual.celda.y)) ||
                        !mapa.Transitable(new Vector2Int(actual.celda.x, actual.celda.y + d.y)))
                        continue;
                }

                int nuevoG = actual.g + (diagonal ? CostoDiagonal : CostoRecto);
                Nodo vecino = nodos[v.x, v.y];
                if (vecino == null)
                {
                    // Nodo nuevo: calculamos sus valores y lo abrimos
                    vecino = new Nodo { celda = v, g = nuevoG, h = Heuristica(v, celdaMeta), padre = actual };
                    nodos[v.x, v.y] = vecino;
                    abierta.Add(vecino);
                }
                else if (nuevoG < vecino.g)
                {
                    // Encontramos un camino más barato hacia este nodo
                    vecino.g = nuevoG;
                    vecino.padre = actual;
                }
            }
        }

        // Paso 5: la lista abierta se vació, no hay ruta
        return ruta;
    }
}
