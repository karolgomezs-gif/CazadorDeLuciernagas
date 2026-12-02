/*
 * Archivo:      GuardianIA.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Inteligencia artificial del BÚHO GUARDIÁN, controlada por
 *               una máquina de estados finitos con cinco estados:
 *
 *               PATRULLAR  Algoritmo de rutas: recorre una lista de puntos
 *                          (waypoints); al llegar a uno toma como objetivo
 *                          el siguiente y al terminar regresa al primero.
 *               ALERTA     Detectó al jugador con el algoritmo de visión
 *                          (distancia y ángulo) y se le queda viendo;
 *                          si lo sigue viendo 0,65 s, lo persigue.
 *               PERSEGUIR  Línea de visión: gira hacia el jugador y avanza.
 *                          Si lo pierde de vista, va hacia el último
 *                          lugar donde lo vio (memoria).
 *               BUSCAR     Llega al último avistamiento y gira buscando.
 *               RETORNAR   Tras 3,5 s sin encontrarlo, vuelve a su hogar.
 *
 *               Cuando el jugador camina en sigilo, el rango de visión
 *               del búho se reduce al 55 %.
 */

using UnityEngine;
/// Búho: ruta cíclica, detección angular, anticipación y memoria.
public class GuardianIA : MonoBehaviour
{
    // Estados de la máquina de estados finitos
    public enum Estado { Patrullar, Alerta, Perseguir, Buscar, Retornar }

    // Velocidad, distancia y apertura de visión, giro al buscar y límite del mapa
    public float velocidad=4.5f,rangoVision=12f,anguloVision=45f,velocidadGiro=80f,limite=19f;

    // Jugador que vigila
    public Transform objetivo;

    // Puntos de la ruta de patrullaje (algoritmo de rutas)
    public Vector3[] ruta;

    // Máquina de estados del búho
    public MaquinaEstados<Estado> maquina {get;private set;}

    // Resultado del algoritmo de visión en este cuadro
    public bool VeJugador {get;private set;}

    // Índice del punto de la ruta al que se dirige
    public int IndiceRuta {get;private set;}

    // Hogar y último lugar donde vio al jugador (memoria)
    Vector3 hogar,ultimoAvistamiento;

    // Tiempo que lleva sin ver al jugador
    float sinVer;

    // Movimiento del jugador, para saber si está en sigilo
    MovimientoJugador jugador;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Prepara la ruta y construye la tabla de transiciones.
     */
    void Start()
    {
        hogar=transform.position; jugador=objetivo?objetivo.GetComponent<MovimientoJugador>():null;
        // Si no se asignó una ruta en el editor, se crea una cuadrada
        if(ruta==null || ruta.Length==0) ruta=AlgoritmosMovimiento.Ruta(hogar,5,limite);
        maquina=new MaquinaEstados<Estado>(Estado.Patrullar);
        maquina.Agregar(Estado.Patrullar,Estado.Alerta,"Jugador dentro de rango y ángulo de visión",()=>VeJugador);
        maquina.Agregar(Estado.Alerta,Estado.Perseguir,"Confirmar visión durante 0,65 s",()=>VeJugador && maquina.Tiempo>=.65f);
        maquina.Agregar(Estado.Alerta,Estado.Patrullar,"Perder visión antes de confirmar",()=>!VeJugador);
        maquina.Agregar(Estado.Perseguir,Estado.Buscar,"Sin avistamiento durante 1,4 s",()=>sinVer>=1.4f);
        maquina.Agregar(Estado.Buscar,Estado.Perseguir,"Volver a ver al jugador",()=>VeJugador);
        maquina.Agregar(Estado.Buscar,Estado.Retornar,"Buscar durante 3,5 s sin encontrarlo",()=>maquina.Tiempo>=3.5f);
        maquina.Agregar(Estado.Retornar,Estado.Alerta,"Detectar al jugador durante el regreso",()=>VeJugador);
        maquina.Agregar(Estado.Retornar,Estado.Patrullar,"Llegar a menos de 0,5 m del hogar",()=>AlgoritmosMovimiento.Distancia(transform.position,hogar)<.5f);
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Aplica el algoritmo de visión, actualiza la máquina de estados y
     * ejecuta el algoritmo del estado actual.
     */
    void Update()
    {
        if(maquina==null || !objetivo || !ControlJuego.EnMarcha) return;
        float dt=Time.deltaTime;
        // Algoritmo de visión; en sigilo el rango se reduce al 55 %
        VeJugador=AlgoritmosMovimiento.Ver(transform,objetivo,rangoVision*(jugador && jugador.Sigiloso?.55f:1),anguloVision);
        // Memoria: guardamos dónde lo vimos y contamos el tiempo sin verlo
        if(VeJugador) { ultimoAvistamiento=objetivo.position; sinVer=0; } else sinVer+=dt;
        maquina.Actualizar(dt);
        switch(maquina.Actual)
        {
            case Estado.Patrullar:
                // Algoritmo de rutas: ir al punto actual y, al llegar
                // (menos de 0,4 m), pasar al siguiente de forma cíclica
                Ir(ruta[IndiceRuta],velocidad*.46f,dt);
                if(AlgoritmosMovimiento.Distancia(transform.position,ruta[IndiceRuta])<.4f) IndiceRuta=(IndiceRuta+1)%ruta.Length;
                break;
            // Alerta: girar hacia el jugador sin moverse
            case Estado.Alerta: Mirar(objetivo.position,dt); break;
            // Perseguir: hacia el jugador o hacia el último avistamiento
            case Estado.Perseguir: Ir(VeJugador?objetivo.position:ultimoAvistamiento,velocidad,dt); break;
            case Estado.Buscar:
                // Llegar al último avistamiento y después girar buscando
                if(AlgoritmosMovimiento.Distancia(transform.position,ultimoAvistamiento)>1) Ir(ultimoAvistamiento,velocidad*.6f,dt);
                else transform.Rotate(0,velocidadGiro*dt,0); break;
            // Retornar: volver al hogar
            case Estado.Retornar: Ir(hogar,velocidad*.6f,dt); break;
        }
    }

    /*
     * Ir
     * Línea de visión hacia un punto con la velocidad indicada.
     */
    void Ir(Vector3 p,float v,float dt)=>AlgoritmosMovimiento.Mover(transform,p-transform.position,v,limite,dt);

    /*
     * Mirar
     * Gira poco a poco hacia un punto sin desplazarse (LookAt suavizado).
     */
    void Mirar(Vector3 p,float dt) { Vector3 d=AlgoritmosMovimiento.Plano(p-transform.position); if(d.sqrMagnitude>.001f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),dt*5); }

    /*
     * OnDrawGizmosSelected dibuja en el editor la ruta de patrullaje y el
     * rango de visión.
     */
    void OnDrawGizmosSelected()
    {
        Gizmos.color=Color.cyan;
        if(ruta!=null) for(int i=0;i<ruta.Length;i++) { Gizmos.DrawWireSphere(ruta[i],.4f); Gizmos.DrawLine(ruta[i],ruta[(i+1)%ruta.Length]); }
        Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(transform.position,rangoVision);
    }
}
