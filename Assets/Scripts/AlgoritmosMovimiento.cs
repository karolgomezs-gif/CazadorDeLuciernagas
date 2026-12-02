/*
 * Archivo:      AlgoritmosMovimiento.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Biblioteca de algoritmos de movimiento y percepción vistos
 *               en clase. Son las "acciones" que ejecutan los estados de
 *               las máquinas de estados finitos de cada personaje:
 *
 *               - Ver al jugador: prueba de distancia (distancia cuadrada)
 *                 y prueba de ángulo contra el vector forward.
 *               - Mover: línea de visión; gira hacia la dirección deseada
 *                 (como LookAt, suavizado) y avanza hacia ella.
 *               - MoverConObstaculos: igual que Mover pero respetando los
 *                 obstáculos de la cuadrícula de A*.
 *               - PerseguirDiscreto: persecución clásica de mundos
 *                 discretos, comparando las coordenadas X y Z.
 *               - Ruta: genera los puntos de una ruta cuadrada para el
 *                 algoritmo de rutas (waypoints).
 *
 *               Todos los cálculos se hacen sobre el plano XZ (el piso).
 */

using UnityEngine;
/// Acciones de los estados: visión, persecución, huida y ruta.
public static class AlgoritmosMovimiento
{
    /*
     * Plano
     * Quita la componente Y de un vector para trabajar solo en el piso.
     * Recibe: el vector. Regresa: el mismo vector con Y = 0.
     */
    public static Vector3 Plano(Vector3 v) { v.y=0; return v; }

    /*
     * Distancia
     * Distancia entre dos puntos sobre el plano XZ (teorema de Pitágoras,
     * calculado por Unity con la magnitud del vector diferencia).
     */
    public static float Distancia(Vector3 a,Vector3 b)=>Plano(a-b).magnitude;

    /*
     * Ver
     * Algoritmo para saber si un personaje ve a otro. Hace dos pruebas:
     *   1. Distancia: la distancia cuadrada debe ser menor o igual que el
     *      rango de visión al cuadrado (evita calcular la raíz cuadrada).
     *   2. Ángulo: el ángulo entre el forward del agente y el vector hacia
     *      el objetivo debe ser menor o igual que la mitad de la apertura.
     * Si el objetivo está prácticamente encima (menos de 0,1 m) se
     * considera visto sin revisar el ángulo.
     * Recibe: quien mira, a quién mira, el rango y el semiángulo de visión.
     * Regresa: verdadero si pasa las dos pruebas.
     */
    public static bool Ver(Transform agente,Transform objetivo,float rango,float semiangulo)
    {
        if(!objetivo) return false;
        // Vector que va del agente al objetivo
        Vector3 d=Plano(objetivo.position-agente.position);
        // Prueba de distancia (cuadrada) y prueba de ángulo
        return d.sqrMagnitude<=rango*rango && (d.sqrMagnitude<.01f || Vector3.Angle(agente.forward,d)<=semiangulo);
    }

    /*
     * Mover
     * Línea de visión: avanza en la dirección indicada sin pasar de la
     * velocidad permitida, sin salir del área de juego, y gira el
     * personaje hacia esa dirección de forma suave (el factor 1-e^(-9dt)
     * hace que el giro no dependa de los cuadros por segundo).
     * Recibe: el agente, la dirección, la velocidad, el límite del mapa
     *         y el tiempo del cuadro.
     */
    public static void Mover(Transform agente,Vector3 direccion,float velocidad,float limite,float dt)
    {
        direccion=Plano(direccion);
        // Sin dirección o con el tiempo detenido no hay movimiento
        if(direccion.sqrMagnitude<.0001f || dt<=0) return;
        // Avanzamos como máximo velocidad * dt
        Vector3 p=agente.position+Vector3.ClampMagnitude(direccion,velocidad*dt);
        // Límites del área de juego
        p.x=Mathf.Clamp(p.x,-limite,limite); p.z=Mathf.Clamp(p.z,-limite,limite);
        agente.position=p;
        // Giro suavizado hacia la dirección de movimiento (LookAt suave)
        agente.rotation=Quaternion.Slerp(agente.rotation,Quaternion.LookRotation(direccion),1-Mathf.Exp(-9*dt));
    }
    /*
     * MoverConObstaculos
     * Igual que Mover, pero respeta los obstáculos de la cuadrícula de
     * A*: si la nueva posición cae en una celda bloqueada, se intenta
     * avanzar solo en X o solo en Z para deslizarse a lo largo del muro;
     * si tampoco se puede, el personaje se queda donde estaba.
     * Lo usan los personajes que caminan (el cazador).
     */
    public static void MoverConObstaculos(Transform agente,Vector3 direccion,float velocidad,float limite,float dt)
    {
        Vector3 antes=agente.position;
        Mover(agente,direccion,velocidad,limite,dt);
        Cuadricula mapa=Cuadricula.Instancia;
        if(!mapa || mapa.Libre(agente.position)) return;
        Vector3 p=agente.position;
        Vector3 soloX=new Vector3(p.x,p.y,antes.z), soloZ=new Vector3(antes.x,p.y,p.z);
        agente.position=mapa.Libre(soloX)?soloX:mapa.Libre(soloZ)?soloZ:antes;
    }

    /*
     * PerseguirDiscreto
     * Algoritmo de persecución de los mundos discretos (años 70 y 80):
     * si la X del objetivo es mayor que la mía, aumento mi X; si es menor,
     * la disminuyo; y lo mismo con Z. MoveTowards hace esa comparación y
     * además evita pasarse del objetivo. Por eso el movimiento se ve en
     * ángulos rectos y diagonales de 45 grados.
     * Recibe: el agente, la posición objetivo, la velocidad y el tiempo.
     */
    public static void PerseguirDiscreto(Transform agente,Vector3 objetivo,float velocidad,float dt)
    {
        Vector3 p=agente.position;
        // Comparación independiente en X y en Z
        p.x=Mathf.MoveTowards(p.x,objetivo.x,velocidad*dt); p.z=Mathf.MoveTowards(p.z,objetivo.z,velocidad*dt);
        agente.position=p;
    }

    /*
     * Ruta
     * Genera los cuatro puntos de una ruta cuadrada alrededor de un
     * centro, para el algoritmo de rutas (el personaje los recorre en
     * orden y al llegar al último regresa al primero).
     * Recibe: el centro, la mitad del lado del cuadrado y el límite del mapa.
     * Regresa: el arreglo de puntos de la ruta, dentro del área de juego.
     */
    public static Vector3[] Ruta(Vector3 centro,float radio,float limite)
    {
        Vector3[] r={centro+new Vector3(-radio,0,-radio),centro+new Vector3(radio,0,-radio),centro+new Vector3(radio,0,radio),centro+new Vector3(-radio,0,radio)};
        // Ningún punto puede quedar fuera del área de juego
        for(int i=0;i<r.Length;i++) { r[i].x=Mathf.Clamp(r[i].x,-limite,limite); r[i].z=Mathf.Clamp(r[i].z,-limite,limite); }
        return r;
    }
}
