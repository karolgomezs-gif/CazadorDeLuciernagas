using System;
using System.IO;
using UnityEngine;
public static class PruebasLogica
{
    enum E { A,B,C }
    static int n;
    static void Check(bool b,string s) { if(!b) throw new Exception("PRUEBA FALLIDA: "+s); n++; }
    public static void Ejecutar()
    {
        var m=new MaquinaEstados<E>(E.A);
        m.Agregar(E.A,E.B,"prioridad",()=>true); m.Agregar(E.A,E.C,"secundaria",()=>true);
        m.Agregar(E.B,E.C,"temporizador",()=>m.Tiempo>=1);
        m.Actualizar(0); Check(m.Actual==E.A,"Pausa mantiene estado");
        m.Actualizar(.1f); Check(m.Actual==E.B,"Primera condición gana y solo hay un salto"); Check(m.Tiempo==0,"Transición reinicia reloj");
        m.Actualizar(.5f); Check(m.Actual==E.B,"Esperar umbral"); m.Actualizar(.5f); Check(m.Actual==E.C,"Cumplir umbral");
        m.Actualizar(20); Check(m.Actual==E.C,"Estado terminal estable");
        var a=new GameObject("testA"); var b=new GameObject("testB");
        a.transform.position=new Vector3(0,3,0); b.transform.position=new Vector3(0,0,5);
        Check(AlgoritmosMovimiento.Ver(a.transform,b.transform,6,45),"Visión sobre plano ignora altura del modelo");
        b.transform.position=new Vector3(0,0,-5); Check(!AlgoritmosMovimiento.Ver(a.transform,b.transform,6,45),"Fuera del campo visual");
        Check(!AlgoritmosMovimiento.Ver(a.transform,null,6,45),"Objetivo nulo seguro");
        AlgoritmosMovimiento.Mover(a.transform,Vector3.right*10,6,18,1); Check(Mathf.Abs(a.transform.position.x-6)<.001f,"Velocidad cardinal");
        a.transform.position=new Vector3(0,3,0); AlgoritmosMovimiento.Mover(a.transform,new Vector3(10,0,10),6,18,1);
        Check(Mathf.Abs(AlgoritmosMovimiento.Distancia(a.transform.position,Vector3.zero)-6)<.001f,"Diagonal sin ventaja");
        Check(a.transform.position.y==3,"Altura conservada");
        a.transform.position=new Vector3(17.9f,3,0); AlgoritmosMovimiento.Mover(a.transform,Vector3.right*10,6,18,1);
        Check(a.transform.position.x==18,"Límite del mapa");
        a.transform.position=Vector3.zero; AlgoritmosMovimiento.PerseguirDiscreto(a.transform,new Vector3(.1f,0,.1f),5,1);
        Check((a.transform.position-new Vector3(.1f,0,.1f)).sqrMagnitude<.001f,"Persecución sin sobrepasar destino");
        UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b);
        File.WriteAllText("Entrega/pruebas-logica.txt",n+" verificaciones correctas.\n"+DateTime.Now.ToString("s"));
    }
}
