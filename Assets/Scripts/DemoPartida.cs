/*
 * Archivo:      DemoPartida.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Recorrido automático de demostración. Solo se activa al
 *               abrir el juego con el parámetro -demo: el cazador camina
 *               solo hacia la luciérnaga más cercana durante 40 segundos
 *               y se guarda cada cuadro como imagen en la carpeta
 *               VideoFrames, para poder armar un video del juego.
 *               En la partida normal este script no hace nada.
 */

using System;
using System.IO;
using System.Collections;
using UnityEngine;
/// Recorrido automático visible, solo con -demo, para registrar un video del ejecutable.
public class DemoPartida : MonoBehaviour
{
    /*
     * Arrancar se ejecuta automáticamente al cargar la escena y crea el
     * objeto de demostración solo si se recibió el parámetro -demo.
     */
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if(Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-demo"))
            new GameObject("Grabación de demostración").AddComponent<DemoPartida>();
    }

    /*
     * Start como corrutina: 600 cuadros a 15 por segundo (40 s). Comienza
     * la partida, muestra un momento el laboratorio de IA y en cada
     * cuadro dirige al cazador hacia la luciérnaga activa más cercana.
     */
    IEnumerator Start()
    {
        string carpeta=Path.Combine(Path.GetDirectoryName(Application.dataPath),"VideoFrames"); Directory.CreateDirectory(carpeta);
        Time.captureFramerate=15; yield return null; yield return null;
        var j=ControlJuego.Instancia; j.Movimiento.ControlPrueba=true;
        int total=15*40;
        for(int frame=0;frame<total;frame++)
        {
            if(frame==45) j.Iniciar();
            if(frame==180) j.Depuracion=true;
            if(frame==270) j.Depuracion=false;
            if(ControlJuego.EnMarcha)
            {
                // Buscar la luciérnaga activa más cercana
                Transform objetivo=null; float d=float.MaxValue;
                foreach(var l in j.luciernagas) if(l && l.gameObject.activeSelf)
                {
                    float nueva=AlgoritmosMovimiento.Distancia(l.position,j.jugador.position);
                    if(nueva<d) {d=nueva; objetivo=l;}
                }
                if(objetivo) j.Movimiento.EntradaPrueba=AlgoritmosMovimiento.Plano(objetivo.position-j.jugador.position).normalized;
            }
            // Guardar el cuadro como imagen JPG
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(carpeta,frame.ToString("00000")+".jpg"),tex.EncodeToJPG(85)); Destroy(tex);
        }
        Time.captureFramerate=0; Application.Quit();
    }
}
