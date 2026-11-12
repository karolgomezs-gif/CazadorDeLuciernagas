using UnityEngine;
/// Acciones de los estados: visión, persecución, huida y ruta.
public static class AlgoritmosMovimiento
{
    public static Vector3 Plano(Vector3 v) { v.y=0; return v; }
    public static float Distancia(Vector3 a,Vector3 b)=>Plano(a-b).magnitude;
    public static bool Ver(Transform agente,Transform objetivo,float rango,float semiangulo)
    {
        if(!objetivo) return false;
        Vector3 d=Plano(objetivo.position-agente.position);
        return d.sqrMagnitude<=rango*rango && (d.sqrMagnitude<.01f || Vector3.Angle(agente.forward,d)<=semiangulo);
    }
    public static void Mover(Transform agente,Vector3 direccion,float velocidad,float limite,float dt)
    {
        direccion=Plano(direccion);
        if(direccion.sqrMagnitude<.0001f || dt<=0) return;
        Vector3 p=agente.position+Vector3.ClampMagnitude(direccion,velocidad*dt);
        p.x=Mathf.Clamp(p.x,-limite,limite); p.z=Mathf.Clamp(p.z,-limite,limite);
        agente.position=p;
        agente.rotation=Quaternion.Slerp(agente.rotation,Quaternion.LookRotation(direccion),1-Mathf.Exp(-9*dt));
    }
    public static void PerseguirDiscreto(Transform agente,Vector3 objetivo,float velocidad,float dt)
    {
        Vector3 p=agente.position;
        p.x=Mathf.MoveTowards(p.x,objetivo.x,velocidad*dt); p.z=Mathf.MoveTowards(p.z,objetivo.z,velocidad*dt);
        agente.position=p;
    }
    public static Vector3[] Ruta(Vector3 centro,float radio,float limite)
    {
        Vector3[] r={centro+new Vector3(-radio,0,-radio),centro+new Vector3(radio,0,-radio),centro+new Vector3(radio,0,radio),centro+new Vector3(-radio,0,radio)};
        for(int i=0;i<r.Length;i++) { r[i].x=Mathf.Clamp(r[i].x,-limite,limite); r[i].z=Mathf.Clamp(r[i].z,-limite,limite); }
        return r;
    }
}
