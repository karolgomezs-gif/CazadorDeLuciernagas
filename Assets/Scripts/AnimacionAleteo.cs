/*
 * Archivo:      AnimacionAleteo.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Animación de aleteo realizada por código utilizando
 *               únicamente la rotación del componente Transform vista
 *               en clase. El objeto (un ala) rota hacia arriba y hacia
 *               abajo sobre su eje Z siguiendo una onda senoidal.
 *               El script se coloca en el "hombro" del ala (un objeto
 *               vacío que funciona como pivote) para que la rotación
 *               ocurra desde la unión con el cuerpo y no desde el
 *               centro del ala.
 *               La dirección permite que el ala izquierda y la derecha
 *               aleteen de forma simétrica (espejeada).
 */

using UnityEngine;

public class AnimacionAleteo : MonoBehaviour
{
    // Ángulo máximo del aleteo (en grados)
    public float angulo = 40f;

    // Qué tan rápido aletea
    public float frecuencia = 10f;

    // 1 para un ala y -1 para la otra, para que el aleteo sea simétrico
    public float direccion = 1f;

    // Desfase del aleteo. Se utiliza en la parte externa del ala para
    // que se mueva un poco después que la parte interna, lo que da la
    // sensación de que el ala se ondula al aletear
    public float fase = 0f;

    // Rotación local inicial en Z alrededor de la cual se aletea
    private float zBase = 0;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guardamos la rotación local inicial en Z del ala.
     */
    void Start()
    {
        zBase = transform.localEulerAngles.z;
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Calcula el ángulo del aleteo con una onda senoidal y lo asigna
     * a la rotación local del ala.
     */
    void Update()
    {
        // Ángulo actual del aleteo según el tiempo
        float a = Mathf.Sin(Time.time * frecuencia + fase) * angulo * direccion;

        // Asignamos la rotación local del ala sobre el eje Z
        transform.localEulerAngles = new Vector3(0, 0, zBase + a);
    }
}
