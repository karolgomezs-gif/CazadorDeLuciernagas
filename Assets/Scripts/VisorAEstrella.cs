/*
 * Archivo:      VisorAEstrella.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Dibuja en el juego lo que está calculando el algoritmo
 *               A* del zorro, para poder observarlo en tiempo real:
 *
 *               - Siempre: la ruta actual del zorro (línea naranja) o,
 *                 cuando intercepta, la línea hacia el punto futuro donde
 *                 predice que estará el jugador (línea azul).
 *               - Con F1 (laboratorio de IA): las celdas bloqueadas por
 *                 obstáculos (rojo) y los nodos que A* revisó en su
 *                 última búsqueda, es decir, la lista cerrada (azul).
 *
 *               La línea usa un LineRenderer y las celdas se dibujan con
 *               la clase GL de Unity sobre el piso.
 */

using System.Collections.Generic;
using UnityEngine;

public class VisorAEstrella : MonoBehaviour
{
    // Zorro cuyo A* se va a mostrar
    public RastreadorIA rastreador;

    // Material sencillo con transparencia para la línea y las celdas
    public Material material;

    // Altura sobre el piso a la que se dibuja todo
    public float altura = .16f;

    LineRenderer linea;
    List<Vector2Int> bloqueadas;
    readonly List<Vector3> puntos = new List<Vector3>();
    readonly Color colorRuta = new Color(1f, .55f, .15f, .9f);
    readonly Color colorIntercepcion = new Color(.35f, .85f, 1f, .9f);

    /*
     * Start crea el LineRenderer y guarda las celdas bloqueadas, que no
     * cambian durante la partida.
     */
    void Start()
    {
        GameObject g = new GameObject("Línea de la ruta A*");
        g.transform.SetParent(transform, false);
        linea = g.AddComponent<LineRenderer>();
        linea.sharedMaterial = material;
        linea.widthMultiplier = .13f;
        linea.numCornerVertices = 2;
        linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        linea.receiveShadows = false;
        linea.positionCount = 0;

        if (Cuadricula.Instancia) bloqueadas = Cuadricula.Instancia.CeldasBloqueadas();
    }

    /*
     * LateUpdate actualiza la línea después de que el zorro se movió.
     */
    void LateUpdate()
    {
        puntos.Clear();
        if (rastreador && rastreador.maquina != null && rastreador.isActiveAndEnabled)
        {
            var estado = rastreador.maquina.Actual;
            if (estado == RastreadorIA.Estado.Rastrear || estado == RastreadorIA.Estado.Retornar)
            {
                // Posición del zorro y los puntos que le faltan de la ruta
                puntos.Add(rastreador.transform.position);
                for (int i = rastreador.IndiceRuta; i < rastreador.Ruta.Count; i++) puntos.Add(rastreador.Ruta[i]);
                linea.startColor = colorRuta;
                linea.endColor = colorRuta;
            }
            else if (estado == RastreadorIA.Estado.Interceptar)
            {
                puntos.Add(rastreador.transform.position);
                puntos.Add(rastreador.PuntoIntercepcion);
                linea.startColor = colorIntercepcion;
                linea.endColor = colorIntercepcion;
            }
        }

        linea.positionCount = puntos.Count;
        for (int i = 0; i < puntos.Count; i++)
        {
            Vector3 p = puntos[i];
            p.y = altura;
            linea.SetPosition(i, p);
        }
    }

    /*
     * OnRenderObject dibuja las celdas con GL cuando está activo el
     * laboratorio de IA (F1).
     */
    void OnRenderObject()
    {
        if (!material || !ControlJuego.Instancia || !ControlJuego.Instancia.Depuracion) return;
        if (Camera.current != Camera.main) return;
        Cuadricula mapa = Cuadricula.Instancia;
        if (!mapa) return;

        material.SetPass(0);
        GL.PushMatrix();
        GL.Begin(GL.QUADS);

        // Celdas bloqueadas por obstáculos
        GL.Color(new Color(1f, .25f, .2f, .35f));
        if (bloqueadas != null) foreach (Vector2Int c in bloqueadas) Celda(mapa.Centro(c), .46f);

        // Nodos revisados por A* (lista cerrada de la última búsqueda)
        if (rastreador)
        {
            GL.Color(new Color(.3f, .6f, 1f, .22f));
            foreach (Vector2Int c in rastreador.Explorados) Celda(mapa.Centro(c), .4f);
        }

        GL.End();
        GL.PopMatrix();
    }

    // Dibuja un cuadrado horizontal centrado en un punto
    void Celda(Vector3 c, float r)
    {
        GL.Vertex3(c.x - r, altura, c.z - r);
        GL.Vertex3(c.x - r, altura, c.z + r);
        GL.Vertex3(c.x + r, altura, c.z + r);
        GL.Vertex3(c.x + r, altura, c.z - r);
    }
}
