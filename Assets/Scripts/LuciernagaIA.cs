using UnityEngine;
public class LuciernagaIA : MonoBehaviour
{
    public enum Estado { Explorar,Huir,Recuperar,Capturada }
    public float velocidad=3.5f,rangoVision=8,anguloVision=70,velocidadGiro=50,limite=18;
    public Transform objetivo;
    public MaquinaEstados<Estado> maquina {get;private set;}
    public bool Capturada=>maquina!=null && maquina.Actual==Estado.Capturada;
    protected virtual bool Discreta=>false;
    Vector3 hogar;
    float fase;
    bool amenaza,capturaSolicitada;
    protected virtual void Start()
    {
        hogar=transform.position; fase=Mathf.Abs(hogar.x*1.7f+hogar.z);
        maquina=new MaquinaEstados<Estado>(Estado.Explorar);
        foreach(Estado e in new[]{Estado.Explorar,Estado.Huir,Estado.Recuperar})
            maquina.Agregar(e,Estado.Capturada,"Contacto con el cazador a 1,6 m",()=>capturaSolicitada);
        maquina.Agregar(Estado.Explorar,Estado.Huir,"Detectar jugador en rango y ángulo",()=>amenaza);
        maquina.Agregar(Estado.Huir,Estado.Recuperar,"Jugador a más de 9 m",()=>objetivo && AlgoritmosMovimiento.Distancia(transform.position,objetivo.position)>9);
        maquina.Agregar(Estado.Recuperar,Estado.Huir,"Volver a detectar una amenaza",()=>amenaza);
        maquina.Agregar(Estado.Recuperar,Estado.Explorar,"Recuperarse durante 1,5 s",()=>maquina.Tiempo>=1.5f);
    }
    public void Capturar()
    {
        if(maquina==null || Capturada) return;
        capturaSolicitada=true; maquina.Actualizar(.0001f); gameObject.SetActive(false);
    }
    protected virtual void Update()
    {
        if(maquina==null || !objetivo || !ControlJuego.EnMarcha || Capturada) return;
        var j=objetivo.GetComponent<MovimientoJugador>();
        amenaza=AlgoritmosMovimiento.Ver(transform,objetivo,rangoVision*(j && j.Sigiloso?.5f:1),Discreta?180:anguloVision);
        float dt=Time.deltaTime; maquina.Actualizar(dt);
        if(maquina.Actual==Estado.Explorar)
        {
            float t=Time.time*.45f+fase;
            AlgoritmosMovimiento.Mover(transform,hogar+new Vector3(Mathf.Sin(t)*1.8f,0,Mathf.Cos(t)*1.8f)-transform.position,.8f,limite,dt);
        }
        else if(maquina.Actual==Estado.Huir)
        {
            Vector3 d=AlgoritmosMovimiento.Plano(transform.position-objetivo.position);
            if(Discreta) d=new Vector3(Mathf.Sign(d.x),0,Mathf.Sign(d.z));
            if(d.sqrMagnitude<.01f) d=transform.forward;
            Vector3 p=transform.position;
            if(Mathf.Abs(p.x)>limite-1 && Mathf.Sign(d.x)==Mathf.Sign(p.x)) d.x=-Mathf.Sign(p.x)*.5f;
            if(Mathf.Abs(p.z)>limite-1 && Mathf.Sign(d.z)==Mathf.Sign(p.z)) d.z=-Mathf.Sign(p.z)*.5f;
            AlgoritmosMovimiento.Mover(transform,d.normalized*10,velocidad,limite,dt);
        }
        else transform.Rotate(0,velocidadGiro*dt,0);
    }
}
