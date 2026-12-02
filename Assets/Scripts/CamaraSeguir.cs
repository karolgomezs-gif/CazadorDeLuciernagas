/*
 * Archivo:      CamaraSeguir.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Cámara que sigue al cazador conservando siempre la misma
 *               distancia y ángulo (vista isométrica).
 *
 *               La posición destino es la del jugador más un vector de
 *               desplazamiento. La cámara se acerca a ese destino con
 *               Lerp usando el factor 1-e^(-suavizado*dt), que hace que el
 *               seguimiento sea suave e igual a cualquier cantidad de
 *               cuadros por segundo. Con la rueda del mouse se ajusta el
 *               acercamiento entre 7 y 14.
 *               Se usa LateUpdate para mover la cámara después de que el
 *               jugador ya se movió en ese cuadro.
 */

using UnityEngine;
/// Cámara isométrica con amortiguación independiente de FPS y zoom acotado.
public class CamaraSeguir : MonoBehaviour
{
    // Jugador al que sigue
    public Transform objetivo;

    // Distancia y altura respecto al jugador
    public Vector3 desplazamiento=new Vector3(0,16,-15);

    // Qué tan rápido alcanza su posición
    public float suavizado=4;

    // Componente cámara (para el acercamiento)
    Camera cam;

    /*
     * Start coloca la cámara directamente en su lugar al iniciar.
     */
    void Start() { cam=GetComponent<Camera>(); if(objetivo) transform.position=objetivo.position+desplazamiento; }

    /*
     * LateUpdate se ejecuta después de todos los Update del cuadro.
     */
    void LateUpdate()
    {
        if(!objetivo || !ControlJuego.EnMarcha) return;
        Vector3 destino=objetivo.position+desplazamiento;
        // Con "cámara suave" desactivada en ajustes, la cámara salta directo
        bool suave=!ControlJuego.Instancia || ControlJuego.Instancia.MovimientoSuave;
        transform.position=Vector3.Lerp(transform.position,destino,suave?1-Mathf.Exp(-suavizado*Time.deltaTime):1);
        // Acercamiento con la rueda del mouse, limitado entre 7 y 14
        if(cam && cam.orthographic) cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-Input.mouseScrollDelta.y*.5f,7,14);
    }
}
