/*
 * Archivo:      MovimientoJugador.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Movimiento del CAZADOR (el jugador), controlado por una
 *               máquina de estados finitos con cuatro estados:
 *
 *               QUIETO   Sin teclas de movimiento.
 *               CAMINAR  Velocidad normal.
 *               CORRER   Shift: 45 % más rápido, pero gasta energía; al
 *                        agotarse no puede volver a correr hasta
 *                        recuperar el 30 %.
 *               SIGILO   Ctrl: 45 % más lento, pero los enemigos y las
 *                        luciérnagas lo ven a menor distancia.
 *
 *               Se mueve con WASD o las flechas, con línea de visión
 *               (gira hacia donde camina) y respetando los obstáculos de
 *               la cuadrícula de A*. Las variables EntradaPrueba y
 *               ControlPrueba permiten que las pruebas automáticas lo
 *               muevan sin teclado.
 */

using UnityEngine;
public class MovimientoJugador : MonoBehaviour
{
    // Estados de la máquina de estados finitos
    public enum Estado { Quieto,Caminar,Correr,Sigilo }

    // Velocidad al caminar y límite del área de juego
    public float velocidad=6f,limite=18.5f;

    // Energía para correr, de 0 a 1 (la barra de resistencia)
    public float Energia {get;private set;}=1;

    // Indica si el jugador está en sigilo (lo consultan los enemigos)
    public bool Sigiloso=>maquina!=null && maquina.Actual==Estado.Sigilo;

    // Máquina de estados del jugador
    public MaquinaEstados<Estado> maquina {get;private set;}

    // Entrada simulada para las pruebas automáticas
    public Vector3 EntradaPrueba;
    public bool ControlPrueba;

    // Dirección pedida por el teclado y teclas presionadas
    Vector3 entrada;
    bool correr,sigilo,agotado;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Construye la tabla de transiciones: desde cualquier estado se
     * puede pasar a cualquier otro según las teclas presionadas.
     */
    void Start()
    {
        maquina=new MaquinaEstados<Estado>(Estado.Quieto);
        foreach(Estado e in System.Enum.GetValues(typeof(Estado)))
        {
            if(e!=Estado.Quieto) maquina.Agregar(e,Estado.Quieto,"Soltar controles de movimiento",()=>entrada.sqrMagnitude<.01f);
            if(e!=Estado.Sigilo) maquina.Agregar(e,Estado.Sigilo,"Moverse manteniendo Ctrl",()=>entrada.sqrMagnitude>.01f && sigilo);
            if(e!=Estado.Correr) maquina.Agregar(e,Estado.Correr,"Moverse con Shift y energía disponible, sin Ctrl",()=>entrada.sqrMagnitude>.01f && !sigilo && correr && !agotado);
            if(e!=Estado.Caminar) maquina.Agregar(e,Estado.Caminar,"Moverse sin sigilo ni carrera disponible",()=>entrada.sqrMagnitude>.01f && !sigilo && (!correr || agotado));
        }
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Lee el teclado, actualiza la máquina de estados, la energía y
     * mueve al cazador.
     */
    void Update()
    {
        if(!ControlJuego.EnMarcha || maquina==null) return;
        // Dirección deseada (de las teclas o de las pruebas), máximo 1
        entrada=ControlPrueba?EntradaPrueba:new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        entrada=Vector3.ClampMagnitude(entrada,1);
        correr=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        sigilo=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        // Agotado al quedarse sin energía; se recupera al llegar al 30 %
        if(Energia<=.01f) agotado=true;
        if(Energia>=.3f) agotado=false;
        maquina.Actualizar(Time.deltaTime);
        // Multiplicador de velocidad según el estado
        float factor=maquina.Actual==Estado.Correr?1.45f:Sigiloso?.55f:1;
        // Correr gasta energía; cualquier otro estado la recupera
        Energia=Mathf.Clamp01(Energia+Time.deltaTime*(maquina.Actual==Estado.Correr?-.3f:.2f));
        AlgoritmosMovimiento.MoverConObstaculos(transform,entrada*10,velocidad*factor,limite,Time.deltaTime);
    }
}
