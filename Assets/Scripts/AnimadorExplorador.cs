using UnityEngine;
/// Clips de KayKit con fundido, controlados por la FSM del jugador.
public class AnimadorExplorador : MonoBehaviour
{
    public string reposo,caminar,correr,sigilo;
    public MovimientoJugador jugador;
    Animation animacion;
    string anterior;
    void Start()
    {
        animacion=GetComponent<Animation>();
        if(animacion) { animacion.cullingType=AnimationCullingType.AlwaysAnimate; Cambiar(reposo); }
    }
    void Cambiar(string clip)
    {
        if(!animacion || string.IsNullOrEmpty(clip) || !animacion[clip] || clip==anterior) return;
        animacion[clip].wrapMode=WrapMode.Loop; animacion.CrossFade(clip,.18f); anterior=clip;
    }
    void Update()
    {
        if(!jugador || jugador.maquina==null) return;
        string clip=reposo;
        if(jugador.maquina.Actual==MovimientoJugador.Estado.Caminar) clip=caminar;
        if(jugador.maquina.Actual==MovimientoJugador.Estado.Correr) clip=correr;
        if(jugador.maquina.Actual==MovimientoJugador.Estado.Sigilo) clip=sigilo;
        Cambiar(clip);
    }
}
