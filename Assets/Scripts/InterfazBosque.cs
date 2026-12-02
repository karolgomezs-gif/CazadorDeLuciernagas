/*
 * Archivo:      InterfazBosque.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Interfaz gráfica del juego, dibujada con OnGUI y diseñada
 *               para una pantalla de 1280 x 720 que se escala a cualquier
 *               resolución. Muestra, según el estado de la partida:
 *
 *               - Portada: título, botones de comenzar, ajustes y créditos.
 *               - HUD: luces recuperadas, resistencia, vidas, tiempo,
 *                 avisos de peligro (búho y zorro) y el minimapa con los
 *                 obstáculos y la ruta A* del zorro.
 *               - Ventanas de pausa, victoria y derrota.
 *               - Laboratorio de estados (F1): el estado actual de cada
 *                 máquina de estados y los datos del algoritmo A*.
 */

using UnityEngine;
/// Interfaz escalada a 1280x720. Sin búsquedas de escena por frame ni dependencias de paquetes.
public class InterfazBosque : MonoBehaviour
{
    // Referencias a la partida y a los personajes con IA
    ControlJuego juego;
    GuardianIA guardian;
    PersecucionSimple murcielago;
    RastreadorIA zorro;
    // Celdas bloqueadas de la cuadrícula de A* (para el minimapa)
    System.Collections.Generic.List<Vector2Int> bloqueadas;
    // Tipografías, textura circular para los puntos y estilos
    Font titulo,normal;
    Texture2D circulo;
    GUIStyle texto,boton;
    // Paneles abiertos en la portada
    bool ajustes,creditos;
    // Paleta de colores de la interfaz
    readonly Color tinta=new Color(.035f,.075f,.1f,.95f);
    readonly Color oro=new Color(.94f,.8f,.46f);
    readonly Color blanco=new Color(.9f,.95f,.91f);

    /*
     * Start obtiene las referencias una sola vez (no en cada cuadro),
     * carga las tipografías y genera la textura circular del minimapa.
     */
    void Start()
    {
        juego=GetComponent<ControlJuego>();
        guardian=FindFirstObjectByType<GuardianIA>(); murcielago=FindFirstObjectByType<PersecucionSimple>();
        zorro=FindFirstObjectByType<RastreadorIA>();
        if(Cuadricula.Instancia) bloqueadas=Cuadricula.Instancia.CeldasBloqueadas();
        titulo=Resources.Load<Font>("Fonts/Cinzel"); normal=Resources.Load<Font>("Fonts/Nunito");
        circulo=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++) for(int x=0;x<64;x++) { float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f)); circulo.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31-d))); }
        circulo.Apply();
    }

    // Crea los estilos de texto y botón (solo la primera vez)
    void Estilos()
    {
        if(texto!=null) return;
        texto=new GUIStyle(GUI.skin.label){font=normal,fontSize=18,wordWrap=true};
        boton=new GUIStyle(GUI.skin.button){font=normal,fontSize=18,alignment=TextAnchor.MiddleCenter};
        boton.normal.background=Texture2D.whiteTexture; boton.hover.background=Texture2D.whiteTexture;
        boton.active.background=Texture2D.whiteTexture; boton.focused.background=Texture2D.whiteTexture;
        boton.normal.textColor=tinta; boton.hover.textColor=tinta; boton.active.textColor=tinta; boton.focused.textColor=tinta;
    }
    // Dibuja un rectángulo de color
    void Rect(float x,float y,float w,float h,Color c) { GUI.color=c; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white; }
    // Dibuja un texto con tamaño, color y tipografía (serif = títulos)
    void Label(float x,float y,float w,float h,string s,int size,Color c,bool serif=false)
    {
        texto.font=serif?titulo:normal; texto.fontSize=size; texto.normal.textColor=c;
        GUI.Label(new Rect(x,y,w,h),s,texto);
    }
    // Dibuja un botón dorado (más claro al pasar el mouse y con marco al
    // tener el foco del teclado). Regresa verdadero si se presionó
    bool Button(float x,float y,float w,string s)
    {
        var area=new Rect(x,y,w,47);
        if(GUI.GetNameOfFocusedControl()==s) Rect(x-3,y-3,w+6,53,blanco);
        GUI.SetNextControlName(s);
        GUI.backgroundColor=area.Contains(Event.current.mousePosition)?new Color(1,.9f,.65f):oro;
        bool clicked=GUI.Button(area,s,boton);
        GUI.backgroundColor=Color.white; return clicked;
    }
    // Dibuja un punto circular (personajes en el minimapa)
    void Dot(float x,float y,float r,Color c) { GUI.color=c; GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),circulo); GUI.color=Color.white; }
    /*
     * OnGUI dibuja la interfaz. Escala todo desde 1280 x 720 al tamaño de
     * la ventana y elige qué mostrar según el estado de la partida.
     */
    void OnGUI()
    {
        if(!juego || juego.maquina==null) return;
        Estilos(); Matrix4x4 previa=GUI.matrix;
        float escala=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*escala)/2,(Screen.height-720*escala)/2),Quaternion.identity,Vector3.one*escala);
        var estado=juego.maquina.Actual;
        if(estado==ControlJuego.Estado.Portada) Portada();
        else { HUD(); if(estado!=ControlJuego.Estado.Jugando) Modal(estado); }
        if(juego.Depuracion) DebugPanel();
        GUI.matrix=previa; GUI.color=Color.white;
    }
    // Pantalla de inicio: título, botones y controles
    void Portada()
    {
        Rect(0,0,560,720,new Color(.025f,.06f,.085f,.94f));
        Rect(48,92,44,2,oro);
        Label(48,111,470,32,"UNA AVENTURA ENTRE SOMBRAS Y LUZ",13,oro);
        Label(44,171,520,90,"CAZADOR",57,blanco,true);
        Label(48,247,455,50,"DE LUCIÉRNAGAS",35,blanco,true);
        Label(50,325,420,70,"El bosque guarda cinco luces.\nRecupéralas sin despertar a sus guardianes.",19,blanco);
        if(Button(50,422,350,"Comenzar la expedición    →")) { ajustes=false; creditos=false; juego.Iniciar(); }
        if(Button(50,482,168,"Ajustes")) { ajustes=!ajustes; creditos=false; }
        if(Button(232,482,168,"Créditos")) { creditos=!creditos; ajustes=false; }
        Label(50,563,440,80,"WASD / Flechas   Moverte      Ctrl   Sigilo\nShift   Correr      Esc   Pausa      F1   Ver IA",15,blanco);
        Label(50,677,455,24,"KAROL NATHALIA GOMEZ  /  VIDEOJUEGOS II",12,oro);
        Label(941,665,300,35,"EL CLARO DE LAS LUCES",15,blanco,true);
        if(ajustes) Ajustes(648,150);
        if(creditos) Creditos(648,150);
    }
    // Información durante el juego: marcador, resistencia, vidas,
    // tiempo, minimapa, avisos y alertas de los enemigos
    void HUD()
    {
        Rect(28,26,315,104,tinta); Rect(28,26,3,104,oro);
        Label(49,38,285,26,"LUCES DEL BOSQUE",13,oro);
        Label(47,65,245,50,juego.Capturadas+" / "+juego.luciernagas.Length+" recuperadas",25,blanco,true);
        Rect(375,26,304,78,tinta);
        Label(394,36,250,22,"RESISTENCIA",12,blanco);
        Rect(395,69,262,6,new Color(.17f,.26f,.28f));
        Rect(395,69,262*(juego.Movimiento?juego.Movimiento.Energia:1),6,oro);
        Rect(712,26,235,78,tinta);
        Label(728,36,202,23,"VIDAS  "+new string('●',juego.Vidas)+new string('○',3-juego.Vidas),17,blanco);
        Label(728,65,208,25,Tiempo(juego.TiempoPartida)+"  ·  "+(juego.Movimiento && juego.Movimiento.Sigiloso?"SIGILO":"EXPLORACIÓN"),13,oro);
        if(Button(1113,27,139,"Pausa · Esc")) { if(ControlJuego.EnMarcha) juego.Pausar(); }
        Minimap();
        Rect(340,639,600,52,tinta);
        Label(361,650,558,34,juego.Aviso,17,blanco);
        Label(30,668,300,30,"Ctrl  Sigilo   ·   Shift  Correr   ·   F1  IA",13,blanco);
        if(juego.Proteccion>0 && ControlJuego.EnMarcha)
            Label(451,125,600,35,"PROTECCIÓN  "+juego.Proteccion.ToString("0.0")+" s",18,oro);
        if(ControlJuego.EnMarcha)
        {
            // Alerta del búho según su estado (tiene prioridad)
            string s="";
            if(guardian && guardian.maquina!=null)
            {
                var e=guardian.maquina.Actual;
                s=e==GuardianIA.Estado.Alerta?"!  EL GUARDIÁN SOSPECHA":e==GuardianIA.Estado.Perseguir?"!  TE ESTÁ PERSIGUIENDO":"";
            }
            // Aviso del zorro: rastreo con A* o intercepción
            if(s=="" && zorro && zorro.maquina!=null)
            {
                var z=zorro.maquina.Actual;
                s=z==RastreadorIA.Estado.Interceptar?"!  EL ZORRO VA A INTERCEPTARTE":z==RastreadorIA.Estado.Rastrear?"!  EL ZORRO TE RASTREA · CORRE AL SANTUARIO":"";
            }
            if(s!="") { Rect(380,570,520,46,tinta); Label(398,580,489,28,s,17,oro); }
        }
    }
    // Convierte segundos al formato mm:ss
    public static string Tiempo(float t)=>((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
    /*
     * Minimapa: vista desde arriba del claro con cuadrícula de guía,
     * obstáculos, ruta del zorro, luciérnagas, enemigos y el cazador.
     * Cada unidad del mundo equivale a 4,1 píxeles.
     */
    void Minimap()
    {
        float x=1051,y=96,w=200;
        Rect(x,y,w,222,tinta); Label(x+16,y+10,175,25,"EL CLARO       N ↑",12,oro);
        for(int i=1;i<4;i++) { Rect(x+14+i*43,y+42,1,165,new Color(.2f,.3f,.3f,.45f)); Rect(x+14,y+42+i*40,172,1,new Color(.2f,.3f,.3f,.45f)); }
        // Obstáculos de la cuadrícula de A*
        if(bloqueadas!=null && Cuadricula.Instancia)
            foreach(var c in bloqueadas) { Vector3 p=Cuadricula.Instancia.Centro(c); Rect(x+100+p.x*4.1f-2,y+122-p.z*4.1f-2,4,4,new Color(.42f,.52f,.55f,.8f)); }
        // Ruta que está siguiendo el zorro (A*)
        if(zorro && zorro.maquina!=null && (zorro.maquina.Actual==RastreadorIA.Estado.Rastrear || zorro.maquina.Actual==RastreadorIA.Estado.Retornar))
            for(int i=zorro.IndiceRuta;i<zorro.Ruta.Count;i++) MapDot(zorro.Ruta[i],x,y,1.6f,new Color(1,.55f,.15f));
        // Luciérnagas (doradas), enemigos (rojos) y cazador (blanco)
        foreach(var l in juego.luciernagas) if(l && l.gameObject.activeSelf) MapDot(l.position,x,y,4,oro);
        foreach(var e in juego.enemigos) if(e) MapDot(e.position,x,y,5,new Color(.94f,.44f,.42f));
        if(juego.jugador) MapDot(juego.jugador.position,x,y,5,blanco);
        Label(x+13,y+191,180,23,"Tú · Luces · Guardianes",10,blanco);
    }
    // Convierte una posición del mundo a un punto del minimapa
    void MapDot(Vector3 p,float x,float y,float r,Color c) { Dot(x+100+p.x*4.1f,y+122-p.z*4.1f,r,c); }
    // Ventana de pausa, victoria o derrota con sus botones
    void Modal(ControlJuego.Estado e)
    {
        Rect(0,0,1280,720,new Color(0,.025f,.04f,.68f));
        Rect(376,128,528,470,tinta); Rect(408,161,46,2,oro);
        string title=e==ControlJuego.Estado.Pausa?"Un respiro":e==ControlJuego.Estado.Victoria?"El bosque brilla":"La noche continúa";
        Label(407,185,460,75,title,34,blanco,true);
        string desc=e==ControlJuego.Estado.Pausa?"Tu expedición está en pausa.":e==ControlJuego.Estado.Victoria?"Las cinco luces están a salvo.\nTiempo de expedición: "+Tiempo(juego.TiempoPartida):"Los guardianes te encontraron.\nObserva su ruta y acércate en silencio.";
        Label(410,265,450,77,desc,19,blanco);
        if(e==ControlJuego.Estado.Pausa)
        {
            if(Button(410,360,460,"Continuar · Esc")) juego.Reanudar();
            if(Button(410,421,460,juego.Sonido?"Sonido activado · M":"Sonido desactivado · M")) { juego.Sonido=!juego.Sonido; juego.AplicarAjustes(); }
        }
        else if(Button(410,360,460,"Volver al bosque · R")) juego.Reiniciar();
        if(Button(410,490,460,"Menú principal")) juego.Reiniciar();
    }
    // Panel de ajustes: sonido, cámara suave y calidad gráfica
    void Ajustes(float x,float y)
    {
        Rect(x,y,505,405,tinta); Label(x+28,y+25,450,55,"Ajustes de expedición",27,blanco,true);
        if(Button(x+28,y+101,445,juego.Sonido?"Sonido: activado":"Sonido: desactivado")) { juego.Sonido=!juego.Sonido; juego.AplicarAjustes(); }
        if(Button(x+28,y+166,445,juego.MovimientoSuave?"Cámara suave: activada":"Cámara suave: desactivada")) { juego.MovimientoSuave=!juego.MovimientoSuave; juego.AplicarAjustes(); }
        if(Button(x+28,y+231,445,juego.Calidad==1?"Calidad: alta":"Calidad: ligera")) { juego.Calidad=1-juego.Calidad; juego.AplicarAjustes(); }
        Label(x+28,y+311,440,60,"M cambia el sonido en cualquier momento.\nLa calidad ligera desactiva las sombras.",15,blanco);
    }
    // Panel de créditos
    void Creditos(float x,float y)
    {
        Rect(x,y,505,405,tinta); Label(x+28,y+25,450,55,"Créditos",30,blanco,true);
        Label(x+28,y+104,445,286,"Proyecto: Karol Nathalia Gomez\nVideojuegos II\nDocente: Nicolás Arrioja Landa Cosío\n\nEntorno: Kenney Nature Kit · CC0\nExplorador y animación: KayKit · CC0\nTipografías: Cinzel y Nunito Sans · OFL\nAudio y efectos: síntesis original\nDesarrollo asistido por Codex",16,blanco);
    }
    /*
     * Laboratorio de estados (F1): muestra el estado actual de cada
     * máquina de estados, cuánto tiempo lleva en él, la razón del último
     * cambio del búho y los datos del A* del zorro.
     */
    void DebugPanel()
    {
        Rect(27,160,500,440,tinta); Label(45,173,460,31,"LABORATORIO DE ESTADOS · F1",17,oro);
        string s="Partida: "+juego.maquina.Actual;
        if(juego.Movimiento && juego.Movimiento.maquina!=null) s+="\nJugador: "+juego.Movimiento.maquina.Actual;
        if(guardian && guardian.maquina!=null) s+="\nBúho: "+guardian.maquina.Actual+" · "+guardian.maquina.Tiempo.ToString("0.0")+" s\n  "+guardian.maquina.UltimoCambio;
        if(murcielago && murcielago.maquina!=null) s+="\nMurciélago: "+murcielago.maquina.Actual;
        if(zorro && zorro.maquina!=null)
            s+="\nZorro: "+zorro.maquina.Actual+" · "+zorro.maquina.Tiempo.ToString("0.0")+" s\n  A*: ruta "+zorro.Ruta.Count+" nodos · revisados "+zorro.Explorados.Count+" · recálculos "+zorro.Recalculos;
        foreach(var l in juego.luciernagas) if(l) { var a=l.GetComponent<LuciernagaIA>(); if(a && a.maquina!=null) s+="\n"+l.name+": "+a.maquina.Actual; }
        Label(45,214,465,375,s,16,blanco);
    }
    // Libera la textura creada por código
    void OnDestroy() { if(circulo) Destroy(circulo); }
}
