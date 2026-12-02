/*
 * Archivo:      MaquinaEstados.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Máquina de estados finitos genérica, la que dirige a
 *               todos los personajes y a la partida ("el director de la
 *               orquesta"; los algoritmos de movimiento son los
 *               instrumentos).
 *
 *               Los estados se definen con una enumeración (enum), como
 *               se vio en clase, y las transiciones se guardan en una
 *               lista que equivale a la TABLA DE TRANSICIONES: cada
 *               renglón dice el estado de origen, el estado de destino y
 *               la condición de transición.
 *
 *               En cada cuadro se revisan, en orden, las transiciones
 *               que salen del estado actual; la primera cuya condición se
 *               cumpla provoca el cambio de estado. Solo hay un cambio por
 *               cuadro, de manera que el comportamiento es predecible.
 *
 *               Como la tabla está guardada en una lista, el juego puede
 *               exportarla para generar las matrices de transición del
 *               documento.
 */

using System;
using System.Collections.Generic;
/// FSM determinista: una transición por tick en orden de prioridad. La lista genera las matrices.
public sealed class MaquinaEstados<T> where T : struct, Enum
{
    // Un renglón de la tabla de transiciones: origen, destino, la
    // descripción de la condición y la función que la evalúa
    public sealed class Transicion { public T origen,destino; public string condicion; internal Func<bool> evaluar; }

    // Estado actual de la máquina
    public T Actual {get;private set;}

    // Tiempo que lleva la máquina en el estado actual (se reinicia al cambiar)
    public float Tiempo {get;private set;}

    // Condición que provocó el último cambio de estado (se muestra con F1)
    public string UltimoCambio {get;private set;}="Inicio";

    // Tabla de transiciones
    public readonly List<Transicion> Transiciones=new List<Transicion>();

    // Evento que avisa cuando hay un cambio de estado (anterior, nuevo)
    public event Action<T,T> Cambio;

    /*
     * Constructor: la máquina inicia en el estado indicado.
     */
    public MaquinaEstados(T inicial) { Actual=inicial; }

    /*
     * Agregar
     * Agrega un renglón a la tabla de transiciones.
     * Recibe: estado de origen, estado de destino, la descripción de la
     *         condición (para las matrices) y la función que la evalúa.
     */
    public void Agregar(T origen,T destino,string descripcion,Func<bool> condicion)
    { Transiciones.Add(new Transicion{origen=origen,destino=destino,condicion=descripcion,evaluar=condicion}); }

    /*
     * Actualizar
     * Se llama en cada cuadro. Suma el tiempo en el estado y revisa las
     * transiciones que salen del estado actual, en el orden en que se
     * agregaron; al encontrar la primera condición verdadera cambia de
     * estado y deja de revisar. Si el juego está en pausa (dt = 0) no
     * hace nada.
     * Recibe: el tiempo transcurrido en el cuadro.
     */
    public void Actualizar(float dt)
    {
        if(dt<=0) return;
        Tiempo+=dt;
        foreach(var t in Transiciones)
            if(EqualityComparer<T>.Default.Equals(t.origen,Actual) && t.evaluar())
            { Cambiar(t.destino,t.condicion); break; }
    }

    /*
     * Cambiar
     * Realiza el cambio de estado: guarda el nuevo estado, reinicia el
     * tiempo, guarda la razón del cambio y avisa a quien esté escuchando
     * el evento Cambio. Si el estado es el mismo, no hace nada.
     * Recibe: el nuevo estado y la razón del cambio.
     */
    public void Cambiar(T siguiente,string razon)
    {
        if(EqualityComparer<T>.Default.Equals(Actual,siguiente)) return;
        T anterior=Actual; Actual=siguiente; Tiempo=0; UltimoCambio=razon; Cambio?.Invoke(anterior,siguiente);
    }
}
