/*
 * Archivo:      AnimadorExplorador.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Elige la animación del modelo del explorador (paquete
 *               KayKit) según el estado actual de la máquina de estados
 *               del jugador: reposo, caminar, correr o sigilo. El cambio
 *               entre animaciones se hace con un fundido (CrossFade) de
 *               0,18 s para que no se vea brusco.
 */

using UnityEngine;
/// Clips de KayKit con fundido, controlados por la FSM del jugador.
public class AnimadorExplorador : MonoBehaviour
{
    // Nombres de los clips de animación para cada estado
    public string reposo,caminar,correr,sigilo;

    // Movimiento del jugador (de ahí se lee su estado)
    public MovimientoJugador jugador;

    // Componente de animación y último clip reproducido
    Animation animacion;
    string anterior;

    /*
     * Start prepara el componente de animación e inicia en reposo.
     */
    void Start()
    {
        animacion=GetComponent<Animation>();
        if(animacion) { animacion.cullingType=AnimationCullingType.AlwaysAnimate; Cambiar(reposo); }
    }

    /*
     * Cambiar
     * Pasa a otro clip con fundido, solo si existe y es distinto al actual.
     */
    void Cambiar(string clip)
    {
        if(!animacion || string.IsNullOrEmpty(clip) || !animacion[clip] || clip==anterior) return;
        animacion[clip].wrapMode=WrapMode.Loop; animacion.CrossFade(clip,.18f); anterior=clip;
    }

    /*
     * Update elige el clip que corresponde al estado del jugador.
     */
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
