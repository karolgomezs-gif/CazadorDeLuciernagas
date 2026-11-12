using UnityEngine;
/// Búho: ruta cíclica, detección angular, anticipación y memoria.
public class GuardianIA : MonoBehaviour
{
    public enum Estado { Patrullar, Alerta, Perseguir, Buscar, Retornar }
    public float velocidad=4.5f,rangoVision=12f,anguloVision=45f,velocidadGiro=80f,limite=19f;
    public Transform objetivo;
    public Vector3[] ruta;
    public MaquinaEstados<Estado> maquina {get;private set;}
    public bool VeJugador {get;private set;}
    public int IndiceRuta {get;private set;}
    Vector3 hogar,ultimoAvistamiento;
    float sinVer;
    MovimientoJugador jugador;
    void Start()
    {
        hogar=transform.position; jugador=objetivo?objetivo.GetComponent<MovimientoJugador>():null;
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
    void Update()
    {
        if(maquina==null || !objetivo || !ControlJuego.EnMarcha) return;
        float dt=Time.deltaTime;
        VeJugador=AlgoritmosMovimiento.Ver(transform,objetivo,rangoVision*(jugador && jugador.Sigiloso?.55f:1),anguloVision);
        if(VeJugador) { ultimoAvistamiento=objetivo.position; sinVer=0; } else sinVer+=dt;
        maquina.Actualizar(dt);
        switch(maquina.Actual)
        {
            case Estado.Patrullar:
                Ir(ruta[IndiceRuta],velocidad*.46f,dt);
                if(AlgoritmosMovimiento.Distancia(transform.position,ruta[IndiceRuta])<.4f) IndiceRuta=(IndiceRuta+1)%ruta.Length;
                break;
            case Estado.Alerta: Mirar(objetivo.position,dt); break;
            case Estado.Perseguir: Ir(VeJugador?objetivo.position:ultimoAvistamiento,velocidad,dt); break;
            case Estado.Buscar:
                if(AlgoritmosMovimiento.Distancia(transform.position,ultimoAvistamiento)>1) Ir(ultimoAvistamiento,velocidad*.6f,dt);
                else transform.Rotate(0,velocidadGiro*dt,0); break;
            case Estado.Retornar: Ir(hogar,velocidad*.6f,dt); break;
        }
    }
    void Ir(Vector3 p,float v,float dt)=>AlgoritmosMovimiento.Mover(transform,p-transform.position,v,limite,dt);
    void Mirar(Vector3 p,float dt) { Vector3 d=AlgoritmosMovimiento.Plano(p-transform.position); if(d.sqrMagnitude>.001f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),dt*5); }
    void OnDrawGizmosSelected()
    {
        Gizmos.color=Color.cyan;
        if(ruta!=null) for(int i=0;i<ruta.Length;i++) { Gizmos.DrawWireSphere(ruta[i],.4f); Gizmos.DrawLine(ruta[i],ruta[(i+1)%ruta.Length]); }
        Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(transform.position,rangoVision);
    }
}
