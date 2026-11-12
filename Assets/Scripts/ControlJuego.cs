using UnityEngine;
using UnityEngine.SceneManagement;
/// FSM de la partida. Victoria se resuelve antes del daño y es terminal.
[DefaultExecutionOrder(-100)]
public class ControlJuego : MonoBehaviour
{
    public enum Estado { Portada,Jugando,Pausa,Victoria,Derrota }
    public static ControlJuego Instancia {get;private set;}
    public static bool EnMarcha=>Instancia && Instancia.maquina!=null && Instancia.maquina.Actual==Estado.Jugando;
    public Transform jugador;
    public Transform[] luciernagas,enemigos;
    public float distanciaCaptura=1.6f,distanciaGolpe=1.4f;
    public MaquinaEstados<Estado> maquina {get;private set;}
    public int Capturadas {get;private set;}
    public int Vidas {get;private set;}=3;
    public float TiempoPartida {get;private set;}
    public float Proteccion {get;private set;}
    public string Aviso {get;private set;}="Encuentra las cinco luces del bosque";
    public bool Depuracion;
    public bool Sonido=true,MovimientoSuave=true;
    public int Calidad=1;
    public MovimientoJugador Movimiento {get;private set;}
    bool iniciar,pausa,volver,derrota;
    float tiempoAviso;
    AudioSource audioEfectos;
    AudioClip captura,golpe,victoria;
    void Awake()
    {
        Instancia=this; Time.timeScale=1; Application.targetFrameRate=60;
        Sonido=PlayerPrefs.GetInt("Sonido",1)==1; MovimientoSuave=PlayerPrefs.GetInt("Suave",1)==1;
        audioEfectos=gameObject.AddComponent<AudioSource>(); audioEfectos.playOnAwake=false;
        captura=Resources.Load<AudioClip>("Audio/captura"); golpe=Resources.Load<AudioClip>("Audio/golpe"); victoria=Resources.Load<AudioClip>("Audio/victoria");
        if(!GetComponent<InterfazBosque>()) gameObject.AddComponent<InterfazBosque>();
        if(!GetComponent<AmbienteBosque>()) gameObject.AddComponent<AmbienteBosque>();
    }
    void Start()
    {
        Movimiento=jugador?jugador.GetComponent<MovimientoJugador>():null;
        maquina=new MaquinaEstados<Estado>(Estado.Portada);
        maquina.Agregar(Estado.Portada,Estado.Jugando,"Pulsar Comenzar o Enter",()=>iniciar);
        maquina.Agregar(Estado.Jugando,Estado.Victoria,"Capturar todas las luciérnagas",()=>luciernagas!=null && luciernagas.Length>0 && Capturadas==luciernagas.Length);
        maquina.Agregar(Estado.Jugando,Estado.Derrota,"Agotar tres vidas",()=>derrota);
        maquina.Agregar(Estado.Jugando,Estado.Pausa,"Pulsar Escape",()=>pausa);
        maquina.Agregar(Estado.Pausa,Estado.Jugando,"Reanudar con Escape o botón",()=>volver);
        maquina.Cambio+=(a,b)=>{
            Time.timeScale=b==Estado.Jugando?1:0;
            iniciar=pausa=volver=false;
            if(b==Estado.Victoria) { Reproducir(victoria); PlayerPrefs.SetInt("MejorTiempo",Mathf.Min(PlayerPrefs.GetInt("MejorTiempo",99999),Mathf.CeilToInt(TiempoPartida))); PlayerPrefs.Save(); }
        };
        Time.timeScale=0; AplicarAjustes();
    }
    void Update()
    {
        if(maquina==null) return;
        if(Input.GetKeyDown(KeyCode.F1)) Depuracion=!Depuracion;
        if(Input.GetKeyDown(KeyCode.M)) { Sonido=!Sonido; AplicarAjustes(); }
        if(Input.GetKeyDown(KeyCode.Return) && maquina.Actual==Estado.Portada) Iniciar();
        if(Input.GetKeyDown(KeyCode.Escape)) { if(EnMarcha) Pausar(); else if(maquina.Actual==Estado.Pausa) Reanudar(); }
        if(Input.GetKeyDown(KeyCode.R) && maquina.Actual!=Estado.Portada && maquina.Actual!=Estado.Jugando) Reiniciar();
        if(!EnMarcha) return;
        TiempoPartida+=Time.deltaTime; Proteccion=Mathf.Max(0,Proteccion-Time.deltaTime);
        tiempoAviso-=Time.deltaTime;
        if(tiempoAviso<=0) Aviso="Acércate con Ctrl para no asustarlas";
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
        if(Proteccion<=0)
            foreach(Transform e in enemigos)
                if(e && e.gameObject.activeInHierarchy && AlgoritmosMovimiento.Distancia(jugador.position,e.position)<=distanciaGolpe) { RecibirGolpe(); break; }
        maquina.Actualizar(Time.deltaTime);
    }
    public void Iniciar() { iniciar=true; maquina.Actualizar(.0001f); }
    public void Pausar() { pausa=true; maquina.Actualizar(.0001f); }
    public void Reanudar() { volver=true; maquina.Actualizar(.0001f); }
    public void Reiniciar() { Time.timeScale=1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void RecibirGolpe()
    {
        if(!EnMarcha || Proteccion>0) return;
        Vidas--; Proteccion=3; derrota=Vidas<=0;
        MostrarAviso(derrota?"El bosque espera tu regreso":"Te han visto · aléjate y recupera el sigilo");
        Reproducir(golpe); maquina.Actualizar(.0001f);
    }
    public void MostrarAviso(string s) { Aviso=s; tiempoAviso=3; }
    public void AplicarAjustes()
    {
        AudioListener.volume=Sonido?.65f:0;
        PlayerPrefs.SetInt("Sonido",Sonido?1:0); PlayerPrefs.SetInt("Suave",MovimientoSuave?1:0);
        QualitySettings.shadows=Calidad==0?ShadowQuality.Disable:ShadowQuality.All;
        QualitySettings.antiAliasing=Calidad==0?0:4;
    }
    void Reproducir(AudioClip c) { if(c) audioEfectos.PlayOneShot(c); }
    void OnDestroy() { if(Instancia==this) { Instancia=null; Time.timeScale=1; } }
}
