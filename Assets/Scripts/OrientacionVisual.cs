/*
 * Archivo:      OrientacionVisual.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Gira el modelo visual de un personaje hacia la dirección
 *               en la que se está desplazando, utilizando la función
 *               transform.LookAt vista en clase.
 *
 *               Este script es importante porque se aplica al MODELO
 *               (un objeto hijo) y no al objeto raíz. De esta manera el
 *               algoritmo de persecución clásico, que trabaja sobre el
 *               objeto raíz comparando las coordenadas X y Z, se
 *               conserva exactamente como se vio en clase, sin agregarle
 *               ninguna rotación; lo único que gira es la apariencia del
 *               personaje, para que no se vea desplazándose de lado.
 *
 *               La dirección se obtiene restando la posición del cuadro
 *               anterior a la posición actual del objeto raíz, y se
 *               anula su componente en Y para que el personaje solo gire
 *               sobre el plano XZ.
 */

using UnityEngine;

public class OrientacionVisual : MonoBehaviour
{
    // Objeto raíz cuyo desplazamiento vamos a seguir
    public Transform raiz;

    // Posición del raíz en el cuadro anterior
    private Vector3 posicionAnterior;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guardamos la posición inicial del objeto raíz.
     */
    void Start()
    {
        if (raiz != null)
        {
            posicionAnterior = raiz.position;
        }
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Calcula la dirección del movimiento y orienta el modelo.
     */
    void Update()
    {
        if (raiz == null)
        {
            return;
        }

        // Dirección del desplazamiento de este cuadro
        Vector3 direccion = raiz.position - posicionAnterior;
        posicionAnterior = raiz.position;

        // Solo nos interesa el giro sobre el plano XZ
        direccion.y = 0;

        // Si hubo desplazamiento, miramos hacia esa dirección
        if (direccion.sqrMagnitude > 0.000001f)
        {
            transform.LookAt(transform.position + direccion);
        }
    }
}
