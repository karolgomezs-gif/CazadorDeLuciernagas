/*
 * Archivo:      RastreadorIA.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Inteligencia artificial del ZORRO DE LAS SOMBRAS, el
 *               rastreador del bosque. Es el único enemigo que camina,
 *               por lo que debe rodear los troncos y muros de piedra.
 *
 *               Su comportamiento lo dirige una MÁQUINA DE ESTADOS
 *               FINITOS (el "director de orquesta") y cada estado usa
 *               uno de los algoritmos vistos en el semestre (los
 *               "instrumentos"):
 *
 *               PATRON      Movimiento por patrones: repite una lista de
 *                           pasos (rotación, tiempo, velocidad lineal y
 *                           velocidad de rotación) alrededor de su
 *                           guarida.
 *               RASTREAR    A* interactivo: calcula la ruta más corta
 *                           hasta el jugador evitando obstáculos y la
 *                           vuelve a calcular continuamente, cada vez que
 *                           el jugador cambia de celda, para seguirlo
 *                           aunque se mueva.
 *               INTERCEPTAR Intercepción: cuando el jugador está cerca y
 *                           no hay obstáculos en medio, predice dónde va
 *                           a estar (velocidad relativa, tiempo de
 *                           encuentro y posición futura) y se lanza hacia
 *                           ese punto.
 *               ATURDIDO    Tras alcanzar al jugador se detiene unos
 *                           segundos para darle oportunidad de escapar.
 *               RETORNAR    A* de regreso a la guarida cuando el jugador
 *                           se refugia en el santuario del claro.
 *
 *               Los desplazamientos usan línea de visión: el zorro gira
 *               hacia el siguiente punto (como LookAt) y avanza hacia él.
 */

using System.Collections.Generic;
using UnityEngine;

public class RastreadorIA : MonoBehaviour
{
    // Estados de la máquina de estados finitos
    public enum Estado { Patron, Rastrear, Interceptar, Aturdido, Retornar }

    /*
     * Estructura de un paso del patrón de movimiento, como se vio en
     * clase: es solamente un contenedor de variables, sin métodos.
     */
    [System.Serializable]
    public struct SMovimiento
    {
        public float rotacion;           // hacia dónde mirar (grados sobre Y)
        public float tiempo;             // cuánto dura el paso
        public float velocidad;          // velocidad lineal
        public float velocidadRotacion;  // qué tan rápido gira

        public SMovimiento(float rotacion, float tiempo, float velocidad, float velocidadRotacion)
        {
            this.rotacion = rotacion;
            this.tiempo = tiempo;
            this.velocidad = velocidad;
            this.velocidadRotacion = velocidadRotacion;
        }
    }

    // Jugador al que rastrea
    public Transform objetivo;

    // Velocidad al rastrear con A*
    public float velocidad = 3.4f;

    // Cada cuánto se vuelve a calcular la ruta aunque el jugador no haya
    // cambiado de celda, y tiempo mínimo entre dos cálculos
    public float intervaloRecalculo = .35f;
    public float recalculoMinimo = .12f;

    // Distancias de la intercepción
    public float distanciaIntercepcion = 6f;
    public float distanciaAbandonar = 8f;

    // Distancia a la que alcanza al jugador y tiempo que queda aturdido
    public float distanciaAlcance = 1.5f;
    public float tiempoAturdido = 2.5f;

    // Santuario del claro donde el jugador está a salvo del zorro
    public Vector3 refugio = Vector3.zero;
    public float radioRefugio = 2.4f;

    // Límite del área de juego
    public float limite = 18.5f;

    // Máquina de estados del zorro
    public MaquinaEstados<Estado> maquina { get; private set; }

    // Datos del A* para dibujarlos en pantalla
    public List<Vector3> Ruta { get; private set; } = new List<Vector3>();
    public List<Vector2Int> Explorados { get; private set; } = new List<Vector2Int>();
    public int Recalculos { get; private set; }
    public int IndiceRuta { get; private set; }

    // Punto calculado por la intercepción
    public Vector3 PuntoIntercepcion { get; private set; }

    // Indica si el jugador está dentro del santuario
    public bool JugadorEnRefugio { get; private set; }

    // ---- Variables del patrón de movimiento ----
    List<SMovimiento> patron;
    int pasos;
    int indice;
    float tiempo;

    // ---- Variables de apoyo ----
    Cuadricula mapa;
    Vector3 hogar;
    float altura;
    float relojRecalculo;
    float relojMinimo;
    Vector2Int celdaMetaAnterior = new Vector2Int(-1, -1);
    Vector3 metaRuta;
    Vector3 posicionJugadorAnterior;
    Vector3 velocidadJugador;
    float distanciaJugador;
    bool alcanzo;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Construye el patrón de movimiento y la máquina de estados con su
     * tabla de transiciones.
     */
    void Start()
    {
        mapa = Cuadricula.Instancia;
        hogar = transform.position;
        altura = transform.position.y;
        if (objetivo) posicionJugadorAnterior = Plano(objetivo.position);

        // Patrón de movimiento: un recorrido cuadrado alrededor de la
        // guarida y una pausa para "olfatear" al final
        patron = new List<SMovimiento>();
        patron.Add(new SMovimiento(0, 2f, 2.2f, 3));      // hacia el norte
        patron.Add(new SMovimiento(270, 2f, 2.2f, 3));    // hacia el oeste
        patron.Add(new SMovimiento(180, 2f, 2.2f, 3));    // hacia el sur
        patron.Add(new SMovimiento(90, 2f, 2.2f, 3));     // hacia el este
        patron.Add(new SMovimiento(45, 1.2f, 0, 4));      // se detiene a olfatear
        pasos = patron.Count;
        indice = 0;

        // Máquina de estados: las transiciones se revisan en orden de
        // prioridad, de arriba hacia abajo
        maquina = new MaquinaEstados<Estado>(Estado.Patron);
        maquina.Agregar(Estado.Patron, Estado.Rastrear, "Jugador fuera del santuario y patrón activo al menos 3 s",
                        () => !JugadorEnRefugio && maquina.Tiempo >= 3);

        maquina.Agregar(Estado.Rastrear, Estado.Aturdido, "Alcanzar al jugador a 1,5 m", () => alcanzo);
        maquina.Agregar(Estado.Rastrear, Estado.Retornar, "Jugador entra al santuario", () => JugadorEnRefugio);
        maquina.Agregar(Estado.Rastrear, Estado.Interceptar, "Jugador a menos de 6 m sin obstáculos en medio",
                        () => distanciaJugador < distanciaIntercepcion && mapa && mapa.LineaLibre(transform.position, objetivo.position));

        maquina.Agregar(Estado.Interceptar, Estado.Aturdido, "Alcanzar al jugador a 1,5 m", () => alcanzo);
        maquina.Agregar(Estado.Interceptar, Estado.Retornar, "Jugador entra al santuario", () => JugadorEnRefugio);
        maquina.Agregar(Estado.Interceptar, Estado.Rastrear, "Jugador a más de 8 m u obstáculo en medio",
                        () => distanciaJugador > distanciaAbandonar || (mapa && !mapa.LineaLibre(transform.position, objetivo.position)));

        maquina.Agregar(Estado.Aturdido, Estado.Rastrear, "Pasan 2,5 s aturdido", () => maquina.Tiempo >= tiempoAturdido);

        maquina.Agregar(Estado.Retornar, Estado.Rastrear, "Jugador sale del santuario", () => !JugadorEnRefugio);
        maquina.Agregar(Estado.Retornar, Estado.Patron, "Llegar a menos de 0,6 m de la guarida",
                        () => AlgoritmosMovimiento.Distancia(transform.position, hogar) < .6f);

        // Al entrar a un estado preparamos sus variables
        maquina.Cambio += (anterior, nuevo) =>
        {
            if (nuevo == Estado.Patron) { indice = 0; tiempo = 0; }
            if (nuevo == Estado.Rastrear || nuevo == Estado.Retornar)
            {
                relojRecalculo = 0;
                celdaMetaAnterior = new Vector2Int(-1, -1);
            }
            if (nuevo != Estado.Rastrear && nuevo != Estado.Retornar) Ruta.Clear();
        };
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Actualiza las percepciones, la máquina de estados y ejecuta el
     * algoritmo del estado actual.
     */
    void Update()
    {
        if (maquina == null || !objetivo || !ControlJuego.EnMarcha) return;
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        if (!mapa) mapa = Cuadricula.Instancia;

        // Velocidad del jugador (se necesita para la intercepción): la
        // diferencia de posiciones entre el tiempo transcurrido
        Vector3 posicionJugador = Plano(objetivo.position);
        Vector3 velocidadMedida = (posicionJugador - posicionJugadorAnterior) / dt;
        velocidadJugador = Vector3.Lerp(velocidadJugador, velocidadMedida, .25f);
        posicionJugadorAnterior = posicionJugador;

        // Percepciones que usan las condiciones de transición
        distanciaJugador = AlgoritmosMovimiento.Distancia(transform.position, objetivo.position);
        alcanzo = distanciaJugador <= distanciaAlcance;
        JugadorEnRefugio = AlgoritmosMovimiento.Distancia(objetivo.position, refugio) <= radioRefugio;

        maquina.Actualizar(dt);

        switch (maquina.Actual)
        {
            case Estado.Patron: Patron(dt); break;
            case Estado.Rastrear: Rastrear(objetivo.position, velocidad, dt, true); break;
            case Estado.Interceptar: Interceptar(dt); break;
            case Estado.Aturdido: transform.Rotate(0, 220 * dt, 0); break;
            case Estado.Retornar: Rastrear(hogar, velocidad * .8f, dt, true); break;
        }

        // Conservamos la altura original
        Vector3 p = transform.position;
        p.y = altura;
        transform.position = p;
    }

    /*
     * Patron
     * Movimiento por patrones visto en clase: se cuenta el tiempo del
     * paso actual y, cuando se cumple, se avanza al siguiente paso; al
     * terminar la lista se regresa al primero. En cada cuadro se gira
     * poco a poco hacia la rotación del paso (Quaternion.AngleAxis sobre
     * el eje Y) y se avanza hacia el frente con su velocidad lineal.
     */
    void Patron(float dt)
    {
        tiempo = tiempo + dt;
        if (tiempo > patron[indice].tiempo)
        {
            tiempo = 0;
            indice++;
            if (indice >= pasos) indice = 0;
        }

        SMovimiento paso = patron[indice];
        transform.rotation = Quaternion.Slerp(transform.rotation,
                                              Quaternion.AngleAxis(paso.rotacion, Vector3.up),
                                              paso.velocidadRotacion * dt);

        Vector3 nueva = transform.position + transform.forward * paso.velocidad * dt;
        bool dentro = Mathf.Abs(nueva.x) <= limite && Mathf.Abs(nueva.z) <= limite;
        if (dentro && (!mapa || mapa.Libre(nueva)))
        {
            transform.position = nueva;
        }
        else
        {
            // Si el paso choca con un obstáculo, se salta al siguiente
            tiempo = paso.tiempo + 1;
        }
    }

    /*
     * Rastrear
     * A* interactivo. La ruta se vuelve a calcular cuando la meta cambia
     * de celda (el jugador se movió) o cuando pasa el intervalo de
     * recálculo, de manera que el zorro siempre sigue la ruta más corta
     * hacia la posición ACTUAL de la meta. Después recorre los puntos de
     * la ruta uno por uno, igual que el algoritmo de rutas visto en clase.
     * Recibe: la meta, la velocidad, el tiempo del cuadro y si al final de
     *         la ruta debe ir directamente a la meta.
     */
    void Rastrear(Vector3 meta, float rapidez, float dt, bool irALaMeta)
    {
        relojRecalculo -= dt;
        relojMinimo -= dt;
        Vector2Int celdaMeta = mapa ? mapa.Celda(meta) : Vector2Int.zero;
        bool metaSeMovio = celdaMeta != celdaMetaAnterior;

        if ((metaSeMovio && relojMinimo <= 0) || relojRecalculo <= 0)
        {
            Recalcular(meta);
        }
        metaRuta = meta;

        // Avanzamos el índice cuando llegamos a un punto de la ruta, con
        // una distancia de tolerancia en lugar de comparar con ==
        while (IndiceRuta < Ruta.Count && AlgoritmosMovimiento.Distancia(transform.position, Ruta[IndiceRuta]) < .3f)
        {
            IndiceRuta++;
        }

        Vector3 destino;
        if (IndiceRuta < Ruta.Count) destino = Ruta[IndiceRuta];
        else if (irALaMeta) destino = metaRuta;
        else return;

        Avanzar(destino, rapidez, dt);
    }

    /*
     * Recalcular
     * Ejecuta A* desde la posición del zorro hasta la meta y reinicia el
     * recorrido de la ruta.
     */
    public void Recalcular(Vector3 meta)
    {
        Ruta = AEstrella.Buscar(mapa, transform.position, meta, Explorados);
        IndiceRuta = 0;
        Recalculos++;
        relojRecalculo = intervaloRecalculo;
        relojMinimo = recalculoMinimo;
        celdaMetaAnterior = mapa ? mapa.Celda(meta) : Vector2Int.zero;
    }

    /*
     * Interceptar
     * Algoritmo de intercepción visto en clase:
     *   1. Velocidad relativa = velocidad del jugador - velocidad propia
     *   2. Distancia relativa = posición del jugador - posición propia
     *   3. Tiempo de encuentro = distancia relativa / velocidad relativa
     *   4. Posición futura = posición del jugador + velocidad del jugador
     *                        por el tiempo de encuentro
     * y el zorro se dirige hacia esa posición futura.
     */
    void Interceptar(float dt)
    {
        Vector3 velocidadPropia = Plano(transform.forward) * velocidad;
        Vector3 velocidadRelativa = velocidadJugador - velocidadPropia;
        Vector3 distanciaRelativa = Plano(objetivo.position - transform.position);

        float tiempoEncuentro = 0;
        if (velocidadRelativa.magnitude > .1f)
        {
            tiempoEncuentro = distanciaRelativa.magnitude / velocidadRelativa.magnitude;
        }
        tiempoEncuentro = Mathf.Clamp(tiempoEncuentro, 0, 1.5f);

        Vector3 futura = Plano(objetivo.position) + velocidadJugador * tiempoEncuentro;
        futura.x = Mathf.Clamp(futura.x, -limite, limite);
        futura.z = Mathf.Clamp(futura.z, -limite, limite);

        // Si el punto futuro queda detrás de un obstáculo, vamos directo
        if (mapa && !mapa.LineaLibre(transform.position, futura)) futura = Plano(objetivo.position);

        futura.y = altura;
        PuntoIntercepcion = futura;
        Avanzar(futura, velocidad * 1.15f, dt);
    }

    /*
     * Avanzar
     * Línea de visión: gira hacia el destino (como LookAt, pero suavizado
     * para que el modelo no gire de golpe en las esquinas de la ruta) y
     * avanza hacia él sin pasarse ni atravesar obstáculos.
     */
    void Avanzar(Vector3 destino, float rapidez, float dt)
    {
        Vector3 direccion = Plano(destino - transform.position);
        if (direccion.sqrMagnitude < .0004f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation,
                                              Quaternion.LookRotation(direccion),
                                              1 - Mathf.Exp(-12 * dt));

        float paso = Mathf.Min(rapidez * dt, direccion.magnitude);
        Vector3 nueva = transform.position + direccion.normalized * paso;
        if (!mapa || mapa.Libre(nueva)) transform.position = nueva;
    }

    // Quita la componente Y de un vector para trabajar en el plano XZ
    static Vector3 Plano(Vector3 v)
    {
        v.y = 0;
        return v;
    }

    /*
     * OnDrawGizmosSelected dibuja en el editor la ruta actual, el punto
     * de intercepción y el santuario.
     */
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, .5f, .1f);
        for (int i = 0; i + 1 < Ruta.Count; i++) Gizmos.DrawLine(Ruta[i], Ruta[i + 1]);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(PuntoIntercepcion, .4f);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(refugio, radioRefugio);
    }
}
