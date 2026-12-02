/*
 * Archivo:      Obstaculo.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Marca una zona rectangular del escenario como
 *               intransitable para los personajes que caminan (el
 *               cazador y el zorro). Los personajes que vuelan (búho,
 *               murciélago y luciérnagas) no la toman en cuenta.
 *
 *               La cuadrícula del algoritmo A* lee todos los obstáculos
 *               de la escena al iniciar y bloquea las celdas cuyo
 *               centro queda dentro del rectángulo.
 */

using UnityEngine;

public class Obstaculo : MonoBehaviour
{
    // Ancho (X) y fondo (Z) de la zona bloqueada, en unidades del mundo
    public Vector2 tamano = new Vector2(1, 1);

    /*
     * Contiene
     * Indica si un punto del plano XZ queda dentro del rectángulo,
     * agrandado por un margen que representa el cuerpo del personaje.
     * Recibe: el punto y el margen.
     * Regresa: verdadero si el punto está bloqueado.
     */
    public bool Contiene(Vector3 punto, float margen)
    {
        Vector3 centro = transform.position;
        return Mathf.Abs(punto.x - centro.x) <= tamano.x / 2 + margen &&
               Mathf.Abs(punto.z - centro.z) <= tamano.y / 2 + margen;
    }

    /*
     * OnDrawGizmos dibuja el rectángulo en el editor para poder
     * acomodar los obstáculos visualmente.
     */
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, .3f, .2f, .5f);
        Gizmos.DrawWireCube(transform.position, new Vector3(tamano.x, .5f, tamano.y));
    }
}
