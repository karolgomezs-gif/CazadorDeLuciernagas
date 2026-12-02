/*
 * Archivo:      AnimacionBrillo.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Animación del parpadeo de una luz, hecha por código con
 *               una onda senoidal, igual que las demás animaciones del
 *               proyecto pero aplicada a la intensidad de la luz en
 *               lugar de aplicarse al transform.
 *
 *               El seno regresa valores entre -1 y 1, por lo que se
 *               convierte al rango de 0 a 1 con la operación
 *               (seno + 1) / 2, y con ese valor se interpola entre la
 *               intensidad mínima y la máxima.
 *
 *               Se utiliza en las luciérnagas, para que su luz palpite
 *               como la de una luciérnaga real, y en el farol del
 *               cazador, para simular el titileo de la llama.
 */

using UnityEngine;

public class AnimacionBrillo : MonoBehaviour
{
    // Intensidad mínima y máxima que alcanza la luz
    public float intensidadMinima = 1.2f;
    public float intensidadMaxima = 2.6f;

    // Qué tan rápido palpita la luz
    public float frecuencia = 3f;

    // Desfase inicial para que cada luz palpite a su propio ritmo
    public float fase = 0f;

    // Referencia al componente Light del objeto
    private Light luz;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Obtenemos el componente de luz que tiene este objeto.
     */
    void Start()
    {
        luz = GetComponent<Light>();
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Calcula la intensidad de la luz con una onda senoidal.
     */
    void Update()
    {
        if (luz == null)
        {
            return;
        }

        // Convertimos el seno del rango -1 a 1 al rango 0 a 1
        float t = (Mathf.Sin(Time.time * frecuencia + fase) + 1f) / 2f;

        // Interpolamos entre la intensidad mínima y la máxima
        luz.intensity = intensidadMinima + (intensidadMaxima - intensidadMinima) * t;
    }
}
