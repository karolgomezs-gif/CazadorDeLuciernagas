/*
 * Archivo:      ControlJuego.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Control general de la PARTIDA, también con una máquina de
 *               estados finitos:
 *
 *               PORTADA   Menú inicial con el tiempo detenido.
 *               JUGANDO   La partida corre normalmente.
 *               PAUSA     Escape detiene el tiempo.
 *               VICTORIA  Se capturaron todas las luciérnagas.
 *               DERROTA   El jugador perdió sus tres vidas.
 *
 *               En cada cuadro de juego revisa las capturas de
 *               luciérnagas y los golpes de los enemigos midiendo la
 *               distancia entre el cazador y cada uno (distancia entre
 *               dos puntos). Tras un golpe da 3 s de protección.
 *               La victoria se revisa antes que el daño, para que un
 *               golpe en el mismo cuadro nunca la cancele.
 *
 *               También administra el sonido, los avisos en pantalla,
 *               la vista de depuración (F1) y el reinicio con R.
 */

using UnityEngine;
using UnityEngine.SceneManagement;
/// FSM de la partida. Victoria se resuelve antes del daño y es terminal.
[DefaultExecutionOrder(-100)]
public class ControlJuego : MonoBehaviour
{
    // Estados de la máquina de estados de la partida
    public enum Estado { Portada,Jugando,Pausa,Victoria,Derrota }

    // Referencia global a la partida
    public static ControlJuego Instancia {get;private set;}

    // Verdadero solo mientras se está jugando (lo consultan todos los personajes)
    public static bool EnMarcha=>Instancia && Instancia.maquina!=null && Instancia.maquina.Actual==Estado.Jugando;

    // Cazador, luciérnagas y enemigos de la escena
    public Transform jugador;
    public Transform[] luciernagas,enemigos;

    // Distancias de captura y de golpe
    public float distanciaCaptura=1.6f,distanciaGolpe=1.4f;

    // Máquina de estados de la partida
    public MaquinaEstados<Estado> maquina {get;private set;}

    // Marcador, vidas, tiempo de juego y protección tras un golpe
    public int Capturadas {get;private set;}
    public int Vidas {get;private set;}=3;
    public float TiempoPartida {get;private set;}
    public float Proteccion {get;private set;}

    // Mensaje que se muestra en la parte inferior de la pantalla
    public string Aviso {get;private set;}="Encuentra las cinco luces del bosque";

    // Laboratorio de IA (F1) y ajustes
    public bool Depuracion;
    public bool Sonido=true,MovimientoSuave=true;
    public int Calidad=1;

    // Script de movimiento del cazador
    public MovimientoJugador Movimiento {get;private set;}

    // Eventos que disparan las transiciones de la partida
    bool iniciar,pausa,volver,derrota;

    // Tiempo restante del aviso actual
    float tiempoAviso;

    // Efectos de sonido
    AudioSource audioEfectos;
    AudioClip captura,golpe,victoria;

    /*
     * Awake se ejecuta antes que Start. Registra la instancia, carga los
     * ajustes guardados y los sonidos, y agrega la interfaz y el ambiente.
     */
    void Awake()
    {
        Instancia=this; Time.timeScale=1; Application.targetFrameRate=60;
        Sonido=PlayerPrefs.GetInt("Sonido",1)==1; MovimientoSuave=PlayerPrefs.GetInt("Suave",1)==1;
        audioEfectos=gameObject.AddComponent<AudioSource>(); audioEfectos.playOnAwake=false;
        captura=Resources.Load<AudioClip>("Audio/captura"); golpe=Resources.Load<AudioClip>("Audio/golpe"); victoria=Resources.Load<AudioClip>("Audio/victoria");
        if(!GetComponent<InterfazBosque>()) gameObject.AddComponent<InterfazBosque>();
        if(!GetComponent<AmbienteBosque>()) gameObject.AddComponent<AmbienteBosque>();
    }

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Construye la tabla de transiciones de la partida y deja el tiempo
     * detenido en la portada.
     */
    void Start()
    {
        Movimiento=jugador?jugador.GetComponent<MovimientoJugador>():null;
        maquina=new MaquinaEstados<Estado>(Estado.Portada);
        maquina.Agregar(Estado.Portada,Estado.Jugando,"Pulsar Comenzar o Enter",()=>iniciar);
        maquina.Agregar(Estado.Jugando,Estado.Victoria,"Capturar todas las luciérnagas",()=>luciernagas!=null && luciernagas.Length>0 && Capturadas==luciernagas.Length);
        maquina.Agregar(Estado.Jugando,Estado.Derrota,"Agotar tres vidas",()=>derrota);
        maquina.Agregar(Estado.Jugando,Estado.Pausa,"Pulsar Escape",()=>pausa);
        maquina.Agregar(Estado.Pausa,Estado.Jugando,"Reanudar con Escape o botón",()=>volver);
        // Al cambiar de estado: el tiempo solo corre al jugar, se limpian
        // los eventos y, en la victoria, se guarda el mejor tiempo
        maquina.Cambio+=(a,b)=>{
            Time.timeScale=b==Estado.Jugando?1:0;
            iniciar=pausa=volver=false;
            if(b==Estado.Victoria) { Reproducir(victoria); PlayerPrefs.SetInt("MejorTiempo",Mathf.Min(PlayerPrefs.GetInt("MejorTiempo",99999),Mathf.CeilToInt(TiempoPartida))); PlayerPrefs.Save(); }
        };
        Time.timeScale=0; AplicarAjustes();
    }

    /*
     * Update se ejecuta en cada cuadro.
     * Atiende las teclas globales y, durante el juego, revisa capturas,
     * golpes y actualiza la máquina de estados de la partida.
     */
    void Update()
    {
        if(maquina==null) return;
        // Teclas: F1 laboratorio de IA, M sonido, Enter comenzar,
        // Escape pausa, R reiniciar al terminar
        if(Input.GetKeyDown(KeyCode.F1)) Depuracion=!Depuracion;
        if(Input.GetKeyDown(KeyCode.M)) { Sonido=!Sonido; AplicarAjustes(); }
        if(Input.GetKeyDown(KeyCode.Return) && maquina.Actual==Estado.Portada) Iniciar();
        if(Input.GetKeyDown(KeyCode.Escape)) { if(EnMarcha) Pausar(); else if(maquina.Actual==Estado.Pausa) Reanudar(); }
        if(Input.GetKeyDown(KeyCode.R) && maquina.Actual!=Estado.Portada && maquina.Actual!=Estado.Jugando) Reiniciar();
        if(!EnMarcha) return;
        TiempoPartida+=Time.deltaTime; Proteccion=Mathf.Max(0,Proteccion-Time.deltaTime);
        tiempoAviso-=Time.deltaTime;
        if(tiempoAviso<=0) Aviso="Acércate con Ctrl para no asustarlas";
        // ---- Capturas: distancia entre el cazador y cada luciérnaga ----
        for(int i=0;i<luciernagas.Length;i++)
        {
            Transform l=luciernagas[i];
            if(!l || !l.gameObject.activeSelf) continue;
            if(AlgoritmosMovimiento.Distancia(jugador.position,l.position)<=distanciaCaptura)
            {
                Vector3 p=l.position;
                var ia=l.GetComponent<LuciernagaIA>();
                if(ia) ia.Capturar(); else l.gameObject.SetActive(false);
                Capturadas++; MostrarAviso("Luz recuperada · "+Capturadas+" de "+luciernagas.Length);
                Reproducir(captura); AmbienteBosque.Destello(p);
            }
        }
        // Cortocircuito: una victoria nunca puede ser sobrescrita por un golpe del mismo frame.
        maquina.Actualizar(.0001f);
        if(!EnMarcha) return;
        // ---- Golpes: distancia entre el cazador y cada enemigo ----
        if(Proteccion<=0)
            foreach(Transform e in enemigos)
                if(e && e.gameObject.activeInHierarchy && AlgoritmosMovimiento.Distancia(jugador.position,e.position)<=distanciaGolpe) { RecibirGolpe(); break; }
        maquina.Actualizar(Time.deltaTime);
    }

    // Eventos de la interfaz: activan la condición y actualizan la máquina
    public void Iniciar() { iniciar=true; maquina.Actualizar(.0001f); }
    public void Pausar() { pausa=true; maquina.Actualizar(.0001f); }
    public void Reanudar() { volver=true; maquina.Actualizar(.0001f); }

    // Vuelve a cargar la escena desde el principio
    public void Reiniciar() { Time.timeScale=1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

    /*
     * RecibirGolpe
     * Resta una vida y da 3 s de protección. Al llegar a cero vidas
     * activa la condición de derrota.
     */
    public void RecibirGolpe()
    {
        if(!EnMarcha || Proteccion>0) return;
        Vidas--; Proteccion=3; derrota=Vidas<=0;
        MostrarAviso(derrota?"El bosque espera tu regreso":"Te han visto · aléjate y recupera el sigilo");
        Reproducir(golpe); maquina.Actualizar(.0001f);
    }

    // Muestra un aviso en pantalla durante 3 s
    public void MostrarAviso(string s) { Aviso=s; tiempoAviso=3; }

    /*
     * AplicarAjustes
     * Aplica y guarda el volumen y la calidad gráfica (sombras y
     * suavizado de bordes).
     */
    public void AplicarAjustes()
    {
        AudioListener.volume=Sonido?.65f:0;
        PlayerPrefs.SetInt("Sonido",Sonido?1:0); PlayerPrefs.SetInt("Suave",MovimientoSuave?1:0);
        QualitySettings.shadows=Calidad==0?ShadowQuality.Disable:ShadowQuality.All;
        QualitySettings.antiAliasing=Calidad==0?0:4;
    }

    // Reproduce un efecto de sonido si existe
    void Reproducir(AudioClip c) { if(c) audioEfectos.PlayOneShot(c); }

    // Al destruir la escena se libera la instancia y se restaura el tiempo
    void OnDestroy() { if(Instancia==this) { Instancia=null; Time.timeScale=1; } }
}
