/*
 * Archivo:      PulsoVisual.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Animación por código del núcleo de las luciérnagas: su
 *               tamaño crece y se reduce un 7 % siguiendo una onda
 *               senoidal, como si respirara. La fase hace que cada
 *               luciérnaga palpite a su propio ritmo.
 */

using UnityEngine;
/// Pulso visual suave del núcleo, conserva el tamaño original.
public class PulsoVisual : MonoBehaviour
{
    // Tamaño original del objeto
    Vector3 escala;

    // Desfase de la onda
    public float fase;

    // Guarda el tamaño original al iniciar
    void Start() { escala=transform.localScale; }

    // Escala = original por (1 + 0,07 por seno del tiempo)
    void Update() { transform.localScale=escala*(1+.07f*Mathf.Sin(Time.time*3+fase)); }
}
