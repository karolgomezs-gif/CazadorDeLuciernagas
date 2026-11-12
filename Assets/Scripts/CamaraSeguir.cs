using UnityEngine;
/// Cámara isométrica con amortiguación independiente de FPS y zoom acotado.
public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public Vector3 desplazamiento=new Vector3(0,16,-15);
    public float suavizado=4;
    Camera cam;
    void Start() { cam=GetComponent<Camera>(); if(objetivo) transform.position=objetivo.position+desplazamiento; }
    void LateUpdate()
    {
        if(!objetivo || !ControlJuego.EnMarcha) return;
        Vector3 destino=objetivo.position+desplazamiento;
        bool suave=!ControlJuego.Instancia || ControlJuego.Instancia.MovimientoSuave;
        transform.position=Vector3.Lerp(transform.position,destino,suave?1-Mathf.Exp(-suavizado*Time.deltaTime):1);
        if(cam && cam.orthographic) cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-Input.mouseScrollDelta.y*.5f,7,14);
    }
}
