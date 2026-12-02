/*
 * Archivo:      PersecucionSimple.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Inteligencia artificial del MURCIÉLAGO, controlada por una
 *               máquina de estados finitos con tres estados:
 *
 *               PATRULLAR  Vuela en círculos alrededor de su hogar
 *                          (posición calculada con seno y coseno).
 *               PERSEGUIR  Algoritmo de persecución de los mundos
 *                          discretos: compara sus coordenadas X y Z con
 *                          las del jugador. Se activa cuando el jugador
 *                          está a menos de 9 m.
 *               RETORNAR   Vuelve a su hogar cuando el jugador se aleja
 *                          más de 13 m, y si lo vuelve a tener cerca,
 *                          regresa a perseguirlo.
 */

using UnityEngine;
public class PersecucionSimple : MonoBehaviour
{
    // Estados de la máquina de estados finitos
    public enum Estado { Patrullar,Perseguir,Retornar }

    // Velocidad de vuelo
    public float velocidad=2f;

    // Jugador al que persigue
    public Transform objetivo;

    // Máquina de estados del murciélago
    public MaquinaEstados<Estado> maquina {get;private set;}

    // Posición inicial (hogar) y distancia actual al jugador
    Vector3 hogar;
    float distancia;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guarda el hogar y construye la tabla de transiciones.
     */
    void Start()
    {
        hogar=transform.position; maquina=new MaquinaEstados<Estado>(Estado.Patrullar);
        maquina.Agregar(Estado.Patrullar,Estado.Perseguir,"Jugador dentro de 9 m",()=>distancia<9);
        maquina.Agregar(Estado.Perseguir,Estado.Retornar,"Jugador fuera de 13 m",()=>distancia>13);
        maquina.Agregar(Estado.Retornar,Estado.Perseguir,"Jugador vuelve a menos de 9 m",()=>distancia<9);
        maquina.Agregar(Estado.Retornar,Estado.Patrullar,"Regresar a menos de 0,4 m del hogar",()=>AlgoritmosMovimiento.Distancia(transform.position,hogar)<.4f);
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Mide la distancia al jugador, actualiza la máquina de estados y
     * ejecuta el algoritmo del estado actual.
     */
    void Update()
    {
        if(!objetivo || !ControlJuego.EnMarcha || maquina==null) return;
        distancia=AlgoritmosMovimiento.Distancia(transform.position,objetivo.position); maquina.Actualizar(Time.deltaTime);
        // PERSEGUIR: persecución discreta comparando X y Z
        if(maquina.Actual==Estado.Perseguir) AlgoritmosMovimiento.PerseguirDiscreto(transform,objetivo.position,velocidad,Time.deltaTime);
        else
        {
            // RETORNAR: el destino es el hogar
            Vector3 destino=hogar;
            // PATRULLAR: el destino gira en un círculo de 3 m alrededor del hogar
            if(maquina.Actual==Estado.Patrullar) destino+=new Vector3(Mathf.Sin(Time.time*.5f)*3,0,Mathf.Cos(Time.time*.5f)*3);
            AlgoritmosMovimiento.Mover(transform,destino-transform.position,velocidad*.7f,18,Time.deltaTime);
        }
    }
}
