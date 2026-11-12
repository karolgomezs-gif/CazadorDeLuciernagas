using UnityEngine;
public class PersecucionSimple : MonoBehaviour
{
    public enum Estado { Patrullar,Perseguir,Retornar }
    public float velocidad=2f;
    public Transform objetivo;
    public MaquinaEstados<Estado> maquina {get;private set;}
    Vector3 hogar;
    float distancia;
    void Start()
    {
        hogar=transform.position; maquina=new MaquinaEstados<Estado>(Estado.Patrullar);
        maquina.Agregar(Estado.Patrullar,Estado.Perseguir,"Jugador dentro de 9 m",()=>distancia<9);
        maquina.Agregar(Estado.Perseguir,Estado.Retornar,"Jugador fuera de 13 m",()=>distancia>13);
        maquina.Agregar(Estado.Retornar,Estado.Perseguir,"Jugador vuelve a menos de 9 m",()=>distancia<9);
        maquina.Agregar(Estado.Retornar,Estado.Patrullar,"Regresar a menos de 0,4 m del hogar",()=>AlgoritmosMovimiento.Distancia(transform.position,hogar)<.4f);
    }
    void Update()
    {
        if(!objetivo || !ControlJuego.EnMarcha || maquina==null) return;
        distancia=AlgoritmosMovimiento.Distancia(transform.position,objetivo.position); maquina.Actualizar(Time.deltaTime);
        if(maquina.Actual==Estado.Perseguir) AlgoritmosMovimiento.PerseguirDiscreto(transform,objetivo.position,velocidad,Time.deltaTime);
        else
        {
            Vector3 destino=hogar;
            if(maquina.Actual==Estado.Patrullar) destino+=new Vector3(Mathf.Sin(Time.time*.5f)*3,0,Mathf.Cos(Time.time*.5f)*3);
            AlgoritmosMovimiento.Mover(transform,destino-transform.position,velocidad*.7f,18,Time.deltaTime);
        }
    }
}
