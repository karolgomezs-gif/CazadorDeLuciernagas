/*
 * Archivo:      PruebasLogica.cs  (script de EDITOR)
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Pruebas unitarias de la lógica del juego, que se ejecutan
 *               en el editor antes de compilar. Si una prueba falla, se
 *               detiene la compilación. Comprueban:
 *               - La máquina de estados: prioridad de las transiciones,
 *                 un solo cambio por cuadro, reinicio del tiempo y pausa.
 *               - El algoritmo de visión y los movimientos (velocidad
 *                 igual en diagonal, límites del mapa, altura).
 *               - El algoritmo A*: ruta óptima, rodear obstáculos, no
 *                 cortar esquinas, recálculo cuando la meta se mueve,
 *                 meta bloqueada y meta sin ruta posible.
 *               El resultado se guarda en Entrega/pruebas-logica.txt.
 */

using System;
using System.IO;
using UnityEngine;
public static class PruebasLogica
{
    // Estados de prueba para la máquina de estados
    enum E { A,B,C }
    // Número de verificaciones correctas
    static int n;
    // Si la condición es falsa detiene todo con el nombre de la prueba
    static void Check(bool b,string s) { if(!b) throw new Exception("PRUEBA FALLIDA: "+s); n++; }

    /*
     * Ejecutar corre todas las pruebas y guarda el resultado.
     */
    public static void Ejecutar()
    {
        // ---- Máquina de estados ----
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
        PruebasAEstrella();
        File.WriteAllText("Entrega/pruebas-logica.txt",n+" verificaciones correctas.\n"+DateTime.Now.ToString("s"));
    }

    // Costo real de una ruta de A* (10 recto, 14 diagonal), desde la celda de inicio
    static int Costo(Cuadricula m,Vector3 inicio,System.Collections.Generic.List<Vector3> ruta)
    {
        int costo=0; Vector2Int previa=m.Celda(inicio);
        foreach(var p in ruta)
        {
            Vector2Int c=m.Celda(p); Vector2Int d=c-previa;
            costo+=(d.x!=0 && d.y!=0)?AEstrella.CostoDiagonal:AEstrella.CostoRecto; previa=c;
        }
        return costo;
    }

    // Verifica que cada paso de la ruta sea a una celda vecina, libre y sin cortar esquinas
    static bool RutaValida(Cuadricula m,Vector3 inicio,System.Collections.Generic.List<Vector3> ruta)
    {
        Vector2Int previa=m.Celda(inicio);
        foreach(var p in ruta)
        {
            Vector2Int c=m.Celda(p); Vector2Int d=c-previa;
            if(Mathf.Abs(d.x)>1 || Mathf.Abs(d.y)>1 || d==Vector2Int.zero) return false;
            if(!m.Transitable(c)) return false;
            if(d.x!=0 && d.y!=0 && (!m.Transitable(new Vector2Int(previa.x+d.x,previa.y)) || !m.Transitable(new Vector2Int(previa.x,previa.y+d.y)))) return false;
            previa=c;
        }
        return true;
    }

    static void PruebasAEstrella()
    {
        var g=new GameObject("pruebaCuadricula"); var m=g.AddComponent<Cuadricula>();
        m.Construir(new Obstaculo[0]);
        Check(m.Columnas==39,"Cuadrícula de 39 x 39 celdas");
        Check(m.Celda(new Vector3(.49f,0,-.49f))==m.Celda(Vector3.zero) && m.Celda(new Vector3(.51f,0,0))!=m.Celda(Vector3.zero),"Conversión mundo-celda");

        var r=AEstrella.Buscar(m,Vector3.zero,new Vector3(5,0,0));
        Check(r.Count==5 && (r[4]-new Vector3(5,0,0)).sqrMagnitude<.001f,"A* en línea recta sin obstáculos");
        r=AEstrella.Buscar(m,Vector3.zero,new Vector3(3,0,3));
        Check(r.Count==3 && Costo(m,Vector3.zero,r)==42,"A* usa diagonales con costo 14");
        r=AEstrella.Buscar(m,new Vector3(-7,0,2),new Vector3(9,0,-4));
        Check(Costo(m,new Vector3(-7,0,2),r)==AEstrella.Heuristica(m.Celda(new Vector3(-7,0,2)),m.Celda(new Vector3(9,0,-4))),"Sin obstáculos el costo es igual a la heurística (ruta óptima)");
        Check(AEstrella.Buscar(m,Vector3.zero,Vector3.zero).Count==0,"Inicio igual a meta: ruta vacía");

        // Muro vertical en x=2 de z=-6 a z=6: hay que rodearlo
        for(int z=-6;z<=6;z++) m.Bloquear(m.Celda(new Vector3(2,0,z)),true);
        var muro=new System.Collections.Generic.List<Vector2Int>();
        r=AEstrella.Buscar(m,Vector3.zero,new Vector3(4,0,0),muro);
        Check(r.Count>0 && (r[r.Count-1]-new Vector3(4,0,0)).sqrMagnitude<.001f,"A* rodea el muro y llega a la meta");
        Check(RutaValida(m,Vector3.zero,r),"Ruta solo por celdas libres, vecinas y sin cortar esquinas");
        Check(Costo(m,Vector3.zero,r)==168,"Ruta alrededor del muro es la más corta (costo 168)");
        Check(muro.Count>0 && !muro.Exists(c=>!m.Transitable(c)),"Lista cerrada sin celdas bloqueadas");
        Check(!m.LineaLibre(Vector3.zero,new Vector3(4,0,0)) && m.LineaLibre(Vector3.zero,new Vector3(0,0,5)),"Línea libre detecta el muro");

        // Interactivo: la meta se mueve y la nueva ruta termina en la nueva posición
        r=AEstrella.Buscar(m,Vector3.zero,new Vector3(4,0,9));
        Check(r.Count>0 && (r[r.Count-1]-new Vector3(4,0,9)).sqrMagnitude<.001f && RutaValida(m,Vector3.zero,r),"Recalcular cuando la meta se mueve");

        // Meta dentro de un muro: se usa la celda libre más cercana
        r=AEstrella.Buscar(m,Vector3.zero,new Vector3(2,0,0));
        Check(r.Count>0 && m.Transitable(m.Celda(r[r.Count-1])),"Meta bloqueada usa la celda libre más cercana");

        // Meta encerrada: no existe ruta
        Vector3 encerrada=new Vector3(12,0,12);
        for(int dx=-1;dx<=1;dx++) for(int dz=-1;dz<=1;dz++) if(dx!=0 || dz!=0) m.Bloquear(m.Celda(encerrada+new Vector3(dx,0,dz)),true);
        Check(AEstrella.Buscar(m,Vector3.zero,encerrada).Count==0,"Sin ruta cuando la meta está encerrada");

        // Obstáculo rectangular con margen
        var o=new GameObject("pruebaObstaculo").AddComponent<Obstaculo>(); o.transform.position=new Vector3(-10,0,-10); o.tamano=new Vector2(4,1);
        m.Construir(new[]{o});
        Check(!m.Libre(new Vector3(-10,0,-10)) && !m.Libre(new Vector3(-12,0,-10)) && m.Libre(new Vector3(-10,0,-12)),"Obstáculo bloquea su rectángulo más el margen");
        UnityEngine.Object.DestroyImmediate(o.gameObject); UnityEngine.Object.DestroyImmediate(g);
    }
}
