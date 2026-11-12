using UnityEngine;
public class MovimientoJugador : MonoBehaviour
{
    public enum Estado { Quieto,Caminar,Correr,Sigilo }
    public float velocidad=6f,limite=18.5f;
    public float Energia {get;private set;}=1;
    public bool Sigiloso=>maquina!=null && maquina.Actual==Estado.Sigilo;
    public MaquinaEstados<Estado> maquina {get;private set;}
    public Vector3 EntradaPrueba;
    public bool ControlPrueba;
    Vector3 entrada;
    bool correr,sigilo,agotado;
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
    void Update()
    {
        if(!ControlJuego.EnMarcha || maquina==null) return;
        entrada=ControlPrueba?EntradaPrueba:new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        entrada=Vector3.ClampMagnitude(entrada,1);
        correr=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        sigilo=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        if(Energia<=.01f) agotado=true;
        if(Energia>=.3f) agotado=false;
        maquina.Actualizar(Time.deltaTime);
        float factor=maquina.Actual==Estado.Correr?1.45f:Sigiloso?.55f:1;
        Energia=Mathf.Clamp01(Energia+Time.deltaTime*(maquina.Actual==Estado.Correr?-.3f:.2f));
        AlgoritmosMovimiento.Mover(transform,entrada*10,velocidad*factor,limite,Time.deltaTime);
    }
}
