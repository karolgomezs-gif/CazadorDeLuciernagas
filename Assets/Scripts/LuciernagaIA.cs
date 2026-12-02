/*
 * Archivo:      LuciernagaIA.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Inteligencia artificial de las LUCIÉRNAGAS, controlada por
 *               una máquina de estados finitos con cuatro estados:
 *
 *               EXPLORAR   Vuela en círculos alrededor de su claro.
 *               HUIR       Detectó al cazador con el algoritmo de visión
 *                          (distancia y ángulo) y huye con línea de
 *                          visión en sentido contrario. Si se acerca a la
 *                          orilla del mapa, corrige la dirección para no
 *                          quedar acorralada.
 *               RECUPERAR  El cazador quedó a más de 9 m; se calma y gira
 *                          en su lugar durante 1,5 s.
 *               CAPTURADA  El cazador la atrapó; desaparece del juego.
 *
 *               En sigilo, el rango de visión se reduce a la mitad.
 *               La luciérnaga dorada (HuidaSimple) hereda esta clase y
 *               cambia la huida por la huida de mundos discretos.
 */

using UnityEngine;
public class LuciernagaIA : MonoBehaviour
{
    // Estados de la máquina de estados finitos
    public enum Estado { Explorar,Huir,Recuperar,Capturada }

    // Velocidad, distancia y apertura de visión, giro y límite del mapa
    public float velocidad=3.5f,rangoVision=8,anguloVision=70,velocidadGiro=50,limite=18;

    // Cazador del que huye
    public Transform objetivo;

    // Máquina de estados de la luciérnaga
    public MaquinaEstados<Estado> maquina {get;private set;}

    // Indica si ya fue atrapada
    public bool Capturada=>maquina!=null && maquina.Actual==Estado.Capturada;

    // Falso: huida con línea de visión. La luciérnaga dorada lo cambia a
    // verdadero para usar la huida discreta (comparando X y Z)
    protected virtual bool Discreta=>false;

    // Centro de su claro y desfase para que no todas giren igual
    Vector3 hogar;
    float fase;

    // Percepción del cazador y aviso de captura
    bool amenaza,capturaSolicitada;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guarda el hogar y construye la tabla de transiciones.
     */
    protected virtual void Start()
    {
        hogar=transform.position; fase=Mathf.Abs(hogar.x*1.7f+hogar.z);
        maquina=new MaquinaEstados<Estado>(Estado.Explorar);
        // Desde cualquier estado activo se puede pasar a Capturada
        foreach(Estado e in new[]{Estado.Explorar,Estado.Huir,Estado.Recuperar})
            maquina.Agregar(e,Estado.Capturada,"Contacto con el cazador a 1,6 m",()=>capturaSolicitada);
        maquina.Agregar(Estado.Explorar,Estado.Huir,"Detectar jugador en rango y ángulo",()=>amenaza);
        maquina.Agregar(Estado.Huir,Estado.Recuperar,"Jugador a más de 9 m",()=>objetivo && AlgoritmosMovimiento.Distancia(transform.position,objetivo.position)>9);
        maquina.Agregar(Estado.Recuperar,Estado.Huir,"Volver a detectar una amenaza",()=>amenaza);
        maquina.Agregar(Estado.Recuperar,Estado.Explorar,"Recuperarse durante 1,5 s",()=>maquina.Tiempo>=1.5f);
    }

    /*
     * Capturar
     * La llama ControlJuego cuando el cazador alcanza a la luciérnaga:
     * activa la condición de captura, actualiza la máquina para que pase
     * al estado Capturada y la desactiva.
     */
    public void Capturar()
    {
        if(maquina==null || Capturada) return;
        capturaSolicitada=true; maquina.Actualizar(.0001f); gameObject.SetActive(false);
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Aplica el algoritmo de visión, actualiza la máquina de estados y
     * ejecuta el comportamiento del estado actual.
     */
    protected virtual void Update()
    {
        if(maquina==null || !objetivo || !ControlJuego.EnMarcha || Capturada) return;
        var j=objetivo.GetComponent<MovimientoJugador>();
        // Visión: la mitad de rango en sigilo; la dorada ve en 360 grados
        amenaza=AlgoritmosMovimiento.Ver(transform,objetivo,rangoVision*(j && j.Sigiloso?.5f:1),Discreta?180:anguloVision);
        float dt=Time.deltaTime; maquina.Actualizar(dt);
        if(maquina.Actual==Estado.Explorar)
        {
            // EXPLORAR: seguir un punto que gira en un círculo de 1,8 m
            float t=Time.time*.45f+fase;
            AlgoritmosMovimiento.Mover(transform,hogar+new Vector3(Mathf.Sin(t)*1.8f,0,Mathf.Cos(t)*1.8f)-transform.position,.8f,limite,dt);
        }
        else if(maquina.Actual==Estado.Huir)
        {
            // HUIR: el vector que va del cazador hacia la luciérnaga
            // apunta en sentido contrario al cazador
            Vector3 d=AlgoritmosMovimiento.Plano(transform.position-objetivo.position);
            // Huida discreta: solo importa el signo en X y en Z
            if(Discreta) d=new Vector3(Mathf.Sign(d.x),0,Mathf.Sign(d.z));
            if(d.sqrMagnitude<.01f) d=transform.forward;
            // Cerca de la orilla del mapa se corrige la dirección
            Vector3 p=transform.position;
            if(Mathf.Abs(p.x)>limite-1 && Mathf.Sign(d.x)==Mathf.Sign(p.x)) d.x=-Mathf.Sign(p.x)*.5f;
            if(Mathf.Abs(p.z)>limite-1 && Mathf.Sign(d.z)==Mathf.Sign(p.z)) d.z=-Mathf.Sign(p.z)*.5f;
            AlgoritmosMovimiento.Mover(transform,d.normalized*10,velocidad,limite,dt);
        }
        // RECUPERAR: girar en su lugar
        else transform.Rotate(0,velocidadGiro*dt,0);
    }
}
