using System;
using System.IO;
using System.Collections;
using UnityEngine;
/// Recorrido automático visible, solo con -demo, para registrar un video del ejecutable.
public class DemoPartida : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if(Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-demo"))
            new GameObject("Grabación de demostración").AddComponent<DemoPartida>();
    }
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
                Transform objetivo=null; float d=float.MaxValue;
                foreach(var l in j.luciernagas) if(l && l.gameObject.activeSelf)
                {
                    float nueva=AlgoritmosMovimiento.Distancia(l.position,j.jugador.position);
                    if(nueva<d) {d=nueva; objetivo=l;}
                }
                if(objetivo) j.Movimiento.EntradaPrueba=AlgoritmosMovimiento.Plano(objetivo.position-j.jugador.position).normalized;
            }
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(carpeta,frame.ToString("00000")+".jpg"),tex.EncodeToJPG(85)); Destroy(tex);
        }
        Time.captureFramerate=0; Application.Quit();
    }
}
