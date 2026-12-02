/*
 * Archivo:      AnimacionCaminar.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Ciclo de caminata realizado por código, utilizando
 *               únicamente rotaciones y posiciones del componente
 *               Transform vistas en clase.
 *
 *               El script se coloca en el objeto raíz del personaje y
 *               recibe las referencias de los pivotes de sus piernas y
 *               brazos (objetos vacíos colocados en la cadera y en el
 *               hombro, para que el giro ocurra desde la unión con el
 *               cuerpo y no desde el centro de la extremidad).
 *
 *               En cada cuadro se calcula la rapidez del personaje
 *               comparando su posición actual contra la del cuadro
 *               anterior. Si se está moviendo, se avanza un contador de
 *               ciclo y las extremidades rotan siguiendo una onda
 *               senoidal: las piernas se mueven en sentido contrario
 *               entre sí y los brazos en sentido contrario a las
 *               piernas, tal como ocurre al caminar. El cuerpo además
 *               rebota con el valor absoluto del seno, que produce dos
 *               rebotes por cada ciclo completo (uno por cada paso).
 *
 *               Cuando el personaje se detiene, la variable de mezcla
 *               disminuye poco a poco y las extremidades regresan
 *               suavemente a su posición de reposo.
 */

using UnityEngine;

public class AnimacionCaminar : MonoBehaviour
{
    // Pivotes de las extremidades (objetos vacíos en cadera y hombro)
    public Transform piernaIzquierda;
    public Transform piernaDerecha;
    public Transform brazoIzquierdo;
    public Transform brazoDerecho;

    // Objeto que agrupa al cuerpo, para hacerlo rebotar al caminar
    public Transform cuerpo;

    // Ángulo máximo que giran las piernas y los brazos (en grados)
    public float anguloPiernas = 38f;
    public float anguloBrazos = 28f;

    // Qué tan rápido es el ciclo de pasos
    public float frecuencia = 8f;

    // Qué tanto sube y baja el cuerpo en cada paso
    public float alturaRebote = 0.07f;

    // Rapidez mínima para considerar que el personaje está caminando
    public float rapidezMinima = 0.2f;

    // Contador del ciclo de caminata
    private float ciclo = 0f;

    // Mezcla entre estar quieto (0) y caminar (1)
    private float mezcla = 0f;

    // Posición del cuadro anterior, para calcular la rapidez
    private Vector3 posicionAnterior;

    // Altura local original del cuerpo
    private float yCuerpoBase = 0f;

    /*
     * Start se ejecuta una sola vez al iniciar el juego.
     * Guardamos la posición inicial y la altura original del cuerpo.
     */
    void Start()
    {
        posicionAnterior = transform.position;

        if (cuerpo != null)
        {
            yCuerpoBase = cuerpo.localPosition.y;
        }
    }

    /*
     * Update se ejecuta en cada cuadro de animación.
     * Calcula la rapidez del personaje y anima las extremidades.
     */
    void Update()
    {
        // Si el tiempo está detenido (fin del juego) no animamos nada
        if (Time.deltaTime <= 0)
        {
            return;
        }

        // Distancia recorrida desde el cuadro anterior
        float distancia = Vector3.Distance(transform.position, posicionAnterior);
        posicionAnterior = transform.position;

        // La rapidez es la distancia entre el tiempo transcurrido
        float rapidez = distancia / Time.deltaTime;

        // Ajustamos la mezcla: sube si camina y baja si está quieto,
        // de esta forma la transición no es brusca
        if (rapidez > rapidezMinima)
        {
            mezcla += Time.deltaTime * 8f;
            ciclo += Time.deltaTime * frecuencia;
        }
        else
        {
            mezcla -= Time.deltaTime * 8f;
        }
        mezcla = Mathf.Clamp01(mezcla);

        // Onda que controla el vaivén de las extremidades
        float onda = Mathf.Sin(ciclo);

        // Las piernas se mueven en sentido contrario entre sí
        if (piernaIzquierda != null)
        {
            piernaIzquierda.localEulerAngles =
                new Vector3(onda * anguloPiernas * mezcla, 0, 0);
        }
        if (piernaDerecha != null)
        {
            piernaDerecha.localEulerAngles =
                new Vector3(-onda * anguloPiernas * mezcla, 0, 0);
        }

        // Los brazos se mueven en sentido contrario a las piernas
        if (brazoIzquierdo != null)
        {
            brazoIzquierdo.localEulerAngles =
                new Vector3(-onda * anguloBrazos * mezcla, 0, 0);
        }
        if (brazoDerecho != null)
        {
            brazoDerecho.localEulerAngles =
                new Vector3(onda * anguloBrazos * mezcla, 0, 0);
        }

        // El cuerpo rebota dos veces por ciclo (una por cada paso),
        // por eso utilizamos el valor absoluto del seno
        if (cuerpo != null)
        {
            Vector3 pos = cuerpo.localPosition;
            pos.y = yCuerpoBase + Mathf.Abs(onda) * alturaRebote * mezcla;
            cuerpo.localPosition = pos;
        }
    }
}
