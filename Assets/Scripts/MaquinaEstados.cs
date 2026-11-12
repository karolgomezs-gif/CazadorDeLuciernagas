using System;
using System.Collections.Generic;
/// FSM determinista: una transición por tick en orden de prioridad. La lista genera las matrices.
public sealed class MaquinaEstados<T> where T : struct, Enum
{
    public sealed class Transicion { public T origen,destino; public string condicion; internal Func<bool> evaluar; }
    public T Actual {get;private set;}
    public float Tiempo {get;private set;}
    public string UltimoCambio {get;private set;}="Inicio";
    public readonly List<Transicion> Transiciones=new List<Transicion>();
    public event Action<T,T> Cambio;
    public MaquinaEstados(T inicial) { Actual=inicial; }
    public void Agregar(T origen,T destino,string descripcion,Func<bool> condicion)
    { Transiciones.Add(new Transicion{origen=origen,destino=destino,condicion=descripcion,evaluar=condicion}); }
    public void Actualizar(float dt)
    {
        if(dt<=0) return;
        Tiempo+=dt;
        foreach(var t in Transiciones)
            if(EqualityComparer<T>.Default.Equals(t.origen,Actual) && t.evaluar())
            { Cambiar(t.destino,t.condicion); break; }
    }
    public void Cambiar(T siguiente,string razon)
    {
        if(EqualityComparer<T>.Default.Equals(Actual,siguiente)) return;
        T anterior=Actual; Actual=siguiente; Tiempo=0; UltimoCambio=razon; Cambio?.Invoke(anterior,siguiente);
    }
}
