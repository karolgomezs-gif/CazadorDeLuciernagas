/*
 * Archivo:      ValidacionPartida.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Pruebas automáticas del juego ya compilado. Solo se
 *               activan al abrir el ejecutable con el parámetro -validar;
 *               en la partida normal este script no hace nada.
 *
 *               Juega una partida de forma automática y comprueba que
 *               cada máquina de estados cambie de estado cuando debe
 *               (búho, luciérnagas, zorro con A*, partida, vidas y
 *               victoria). Guarda en la carpeta Evidencias:
 *               - integracion.txt: resultado PASS/FAIL de cada prueba.
 *               - matrices.json: la tabla de transiciones de cada
 *                 máquina de estados (origen, destino y condición).
 *               - Capturas de pantalla de cada situación.
 */

using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
/// Ejecutable únicamente con -validar. Pruebas de integración sin modificar la partida normal.
public class ValidacionPartida : MonoBehaviour
{
    // Carpeta de evidencias y lista de resultados
    string carpeta;
    List<string> resultados=new List<string>();

    // Renglón de la matriz de transiciones y lista de renglones (para JSON)
    [Serializable] public class Fila { public string maquina,origen,destino,condicion; }
    [Serializable] public class Matrices { public List<Fila> filas=new List<Fila>(); }

    /*
     * Arrancar se ejecuta automáticamente al cargar la escena; crea el
     * objeto de validación solo si se recibió el parámetro -validar.
     */
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if(!Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-validar")) return;
        if(FindFirstObjectByType<ValidacionPartida>()) return;
        var o=new GameObject("Validación automatizada"); DontDestroyOnLoad(o); o.AddComponent<ValidacionPartida>();
    }
    // Registra el resultado de una prueba y lo guarda en el archivo
    void Check(bool condition,string mensaje)
    {
        resultados.Add((condition?"PASS ":"FAIL ")+mensaje);
        File.WriteAllLines(Path.Combine(carpeta,"integracion.txt"),resultados);
        if(!condition) Debug.LogError("PRUEBA FALLIDA: "+mensaje);
    }
    // Copia la tabla de transiciones de una máquina de estados a la matriz
    void Export<T>(Matrices m,string nombre,MaquinaEstados<T> fsm) where T:struct,Enum
    { foreach(var t in fsm.Transiciones) m.filas.Add(new Fila{maquina=nombre,origen=t.origen.ToString(),destino=t.destino.ToString(),condicion=t.condicion}); }
    // Toma una captura de pantalla al terminar de dibujar el cuadro
    IEnumerator Foto(string nombre)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta,nombre+".png"));
        yield return new WaitForSecondsRealtime(.3f);
    }
    /*
     * Start como corrutina: ejecuta todas las pruebas en orden, esperando
     * el tiempo necesario entre ellas, y al final cierra el juego con
     * código 0 si todo pasó o 1 si alguna falló.
     */
    IEnumerator Start()
    {
        carpeta=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Evidencias"); Directory.CreateDirectory(carpeta);
        yield return null; yield return null;
        var j=ControlJuego.Instancia; var g=FindFirstObjectByType<GuardianIA>(); var b=FindFirstObjectByType<PersecucionSimple>();
        var jugador=j.jugador; var mov=j.Movimiento;
        Check(FindFirstObjectByType<AnimadorExplorador>()!=null,"Explorador y controlador de animación presentes");
        Check(j.maquina.Actual==ControlJuego.Estado.Portada,"Inicio en portada y tiempo detenido");
        yield return Foto("01-portada");
        var m=new Matrices(); Export(m,"Partida",j.maquina); Export(m,"Jugador",mov.maquina); Export(m,"Guardian",g.maquina);
        Export(m,"Murcielago",b.maquina); Export(m,"Luciernaga",j.luciernagas[0].GetComponent<LuciernagaIA>().maquina);
        var z=FindFirstObjectByType<RastreadorIA>(); if(z) Export(m,"Zorro",z.maquina);
        File.WriteAllText(Path.Combine(carpeta,"matrices.json"),JsonUtility.ToJson(m,true));
        j.Iniciar(); yield return null;
        Check(ControlJuego.EnMarcha && Time.timeScale==1,"Comenzar reanuda simulación");
        mov.ControlPrueba=true; mov.EntradaPrueba=Vector3.right;
        var inicio=jugador.position; yield return new WaitForSeconds(.2f);
        float cardinal=AlgoritmosMovimiento.Distancia(inicio,jugador.position);
        mov.EntradaPrueba=new Vector3(1,0,1); inicio=jugador.position; yield return new WaitForSeconds(.2f);
        float diagonal=AlgoritmosMovimiento.Distancia(inicio,jugador.position);
        Check(Mathf.Abs(cardinal-diagonal)<.3f,"Movimiento diagonal no aumenta velocidad");
        mov.EntradaPrueba=Vector3.zero;
        yield return Foto("02-juego");
        j.Pausar(); var gp=g.transform.position; yield return new WaitForSecondsRealtime(.25f);
        Check(gp==g.transform.position && Time.timeScale==0,"Pausa congela IA"); yield return Foto("03-pausa"); j.Reanudar();
        // A* interactivo del zorro, con el daño y las capturas suspendidos.
        var mapa=Cuadricula.Instancia;
        Check(z && mapa && mapa.CeldasBloqueadas().Count>100,"Zorro y cuadrícula de A* con obstáculos presentes");
        j.enabled=false; mov.enabled=false;
        float py=jugador.position.y;
        jugador.position=new Vector3(-12,py,13);
        yield return new WaitForSeconds(3.3f);
        Check(z.maquina.Actual==RastreadorIA.Estado.Rastrear,"Zorro pasa de patrón a rastrear con A*");
        Check(z.Ruta.Count>0 && z.Ruta.TrueForAll(p=>mapa.Libre(p)),"Ruta A* hacia el jugador solo por celdas libres");
        Check(z.Ruta.Count>0 && AlgoritmosMovimiento.Distancia(z.Ruta[z.Ruta.Count-1],jugador.position)<1,"La ruta A* termina donde está el jugador");
        int recalculos=z.Recalculos;
        jugador.position=new Vector3(-1,py,13);
        yield return new WaitForSeconds(.4f);
        Check(z.Recalculos>recalculos && z.Ruta.Count>0 && AlgoritmosMovimiento.Distancia(z.Ruta[z.Ruta.Count-1],jugador.position)<1,"A* interactivo: recalcula la ruta cuando el jugador se mueve");
        yield return new WaitForSeconds(2.2f);
        j.Depuracion=true; yield return Foto("07-aestrella"); j.Depuracion=false;
        z.transform.position=new Vector3(10,z.transform.position.y,-10); jugador.position=new Vector3(10,py,-6);
        yield return new WaitForSeconds(.15f);
        Check(z.maquina.Actual==RastreadorIA.Estado.Interceptar,"Zorro intercepta cuando no hay obstáculos en medio");
        yield return Foto("08-intercepcion");
        jugador.position=new Vector3(0,py,0);
        yield return new WaitForSeconds(.15f);
        Check(z.maquina.Actual==RastreadorIA.Estado.Retornar,"Zorro regresa a su guarida si el jugador entra al santuario");
        j.enabled=true; mov.enabled=true; jugador.position=new Vector3(0,py,-7);
        // Escenarios de percepción reales con el control de colisiones suspendido.
        j.enabled=false; mov.enabled=false; b.enabled=false;
        var home=g.transform.position; float speed=g.velocidad; g.velocidad=0;
        jugador.position=g.transform.position+g.transform.forward*4;
        yield return new WaitForSeconds(.12f); Check(g.maquina.Actual==GuardianIA.Estado.Alerta,"Búho detecta y anticipa ataque");
        yield return new WaitForSeconds(.75f); Check(g.maquina.Actual==GuardianIA.Estado.Perseguir,"Búho confirma y persigue");
        j.Depuracion=true; yield return Foto("04-estados"); j.Depuracion=false;
        jugador.position=new Vector3(-18,jugador.position.y,-18);
        yield return new WaitForSeconds(1.6f); Check(g.maquina.Actual==GuardianIA.Estado.Buscar,"Búho conserva última posición y busca");
        yield return new WaitForSeconds(3.6f); Check(g.maquina.Actual==GuardianIA.Estado.Retornar,"Búho abandona búsqueda");
        g.transform.position=new Vector3(8,g.transform.position.y,6); yield return new WaitForSeconds(.1f);
        Check(g.maquina.Actual==GuardianIA.Estado.Patrullar,"Búho vuelve a ruta");
        g.velocidad=speed; g.enabled=false;
        var luz=j.luciernagas[0].GetComponent<LuciernagaIA>(); float lv=luz.velocidad; luz.velocidad=0;
        jugador.position=luz.transform.position+luz.transform.forward*3;
        yield return new WaitForSeconds(.15f); Check(luz.maquina.Actual==LuciernagaIA.Estado.Huir,"Luciérnaga detecta amenaza y huye");
        jugador.position=new Vector3(18,jugador.position.y,18);
        yield return new WaitForSeconds(.1f); Check(luz.maquina.Actual==LuciernagaIA.Estado.Recuperar,"Luciérnaga sale de huida al ganar distancia");
        yield return new WaitForSeconds(1.6f); Check(luz.maquina.Actual==LuciernagaIA.Estado.Explorar,"Luciérnaga recuperada explora");
        luz.velocidad=lv;
        j.enabled=true;
        foreach(var e in j.enemigos) e.position=new Vector3(18,e.position.y,-18);
        jugador.position=new Vector3(-18,jugador.position.y,18);
        j.RecibirGolpe(); j.RecibirGolpe(); Check(j.Vidas==2,"Invulnerabilidad impide daño duplicado");
        yield return new WaitForSeconds(3.1f); j.RecibirGolpe();
        yield return new WaitForSeconds(3.1f); j.RecibirGolpe();
        Check(j.maquina.Actual==ControlJuego.Estado.Derrota && j.Vidas==0,"Tres golpes válidos causan derrota");
        yield return Foto("05-derrota");
        j.Reiniciar(); yield return null; yield return null; yield return new WaitForSecondsRealtime(.4f);
        j=ControlJuego.Instancia; jugador=j.jugador; j.Movimiento.enabled=false;
        Check(j.Capturadas==0 && j.Vidas==3 && j.maquina.Actual==ControlJuego.Estado.Portada,"Reinicio restaura vidas capturas y menú");
        j.Iniciar();
        foreach(var e in j.enemigos) { foreach(var ai in e.GetComponents<MonoBehaviour>()) ai.enabled=false; e.position=new Vector3(18,e.position.y,-18); }
        for(int i=0;i<j.luciernagas.Length;i++)
        {
            var l=j.luciernagas[i]; l.GetComponent<LuciernagaIA>().enabled=false;
            jugador.position=new Vector3(l.position.x,jugador.position.y,l.position.z);
            if(i==j.luciernagas.Length-1) j.enemigos[0].position=jugador.position;
            yield return null; yield return null;
        }
        Check(j.Capturadas==j.luciernagas.Length,"Todas las capturas se cuentan una vez");
        Check(j.maquina.Actual==ControlJuego.Estado.Victoria,"Victoria gana prioridad frente a daño simultáneo");
        yield return Foto("06-victoria");
        resultados.Add("Finalizado "+DateTime.Now.ToString("s"));
        File.WriteAllLines(Path.Combine(carpeta,"integracion.txt"),resultados);
        Application.Quit(resultados.Exists(s=>s.StartsWith("FAIL"))?1:0);
    }
}
