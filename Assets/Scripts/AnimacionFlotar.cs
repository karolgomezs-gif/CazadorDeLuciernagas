/*
 * Archivo:      AnimacionFlotar.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Animación de flotación realizada por código utilizando
 *               únicamente el componente Transform visto en clase.
 *               El objeto sube y baja suavemente siguiendo una onda
 *               senoidal: la posición local en Y oscila alrededor de su
 *               valor inicial. La fase permite que varios objetos con
 *               esta animación no floten sincronizados.
 *               Se utiliza en las luciérnagas y en el cuerpo del
 *               murciélago para darle vida a la escena.
 */

using UnityEngine;

public class AnimacionFlotar : MonoBehaviour
{
    // Qué tanto sube y baja el objeto (en unidades)
    public float amplitud = 0.25f;

    // Qué tan rápido oscila la flotación
    public float frecuencia = 2f;

    // Desfase inicial para que cada objeto flote a su propio ritmo
    public float fase = 0f;

    // Posición local inicial en Y alrededor de la cual se flota
    private float yBase = 0;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guardamos la posición local inicial en Y del objeto.
     */
    void Start()
    {
        yBase = transform.localPosition.y;
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Calcula la nueva altura local con una onda senoidal.
     */
    void Update()
    {
        // Tomamos la posición local actual
        Vector3 pos = transform.localPosition;

        // La altura oscila alrededor de la base con el seno del tiempo
        pos.y = yBase + Mathf.Sin(Time.time * frecuencia + fase) * amplitud;

        // Asignamos la nueva posición local
        transform.localPosition = pos;
    }
}
