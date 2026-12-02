/*
 * Archivo:      AmbienteBosque.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Ambientación del bosque: el sonido de fondo, el polvo de
 *               luz que flota en el claro y el destello que aparece al
 *               capturar una luciérnaga. Ambos efectos usan sistemas de
 *               partículas con una textura circular difuminada que se
 *               genera por código.
 */

using UnityEngine;
public class AmbienteBosque : MonoBehaviour
{
    // Material compartido por las partículas (se crea una sola vez)
    static Material particulas;

    /*
     * MaterialParticulas
     * Crea (solo la primera vez) una textura de 32 x 32 con un círculo
     * que se desvanece hacia la orilla y el material que la usa.
     * Regresa: el material de las partículas.
     */
    static Material MaterialParticulas()
    {
        if(particulas) return particulas;
        var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
        // La transparencia depende de la distancia de cada píxel al centro
        for(int y=0;y<32;y++) for(int x=0;x<32;x++) { float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15; tex.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2))); }
        tex.Apply();
        particulas=new Material(Resources.Load<Shader>("Brillo")); particulas.mainTexture=tex;
        particulas.renderQueue=3000;
        return particulas;
    }

    /*
     * Start inicia el sonido del bosque y crea el polvo de luz: 160
     * partículas doradas que flotan lentamente sobre todo el claro.
     */
    void Start()
    {
        var a=gameObject.AddComponent<AudioSource>(); a.clip=Resources.Load<AudioClip>("Audio/bosque");
        a.loop=true; a.volume=.34f; a.Play();
        var obj=new GameObject("Polvo de luz"); obj.transform.position=new Vector3(0,2,0);
        var ps=obj.AddComponent<ParticleSystem>(); var main=ps.main;
        main.startLifetime=12; main.startSpeed=.18f; main.startSize=.1f;
        main.startColor=new Color(.95f,.83f,.43f,.5f); main.maxParticles=160; main.simulationSpace=ParticleSystemSimulationSpace.World;
        // Las partículas nacen dentro de una caja de 38 x 4 x 38
        var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(38,4,38);
        var emission=ps.emission; emission.rateOverTime=12;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=MaterialParticulas();
        ps.Play();
    }

    /*
     * Destello
     * Explosión de 22 partículas doradas en el punto donde se capturó
     * una luciérnaga; el objeto se destruye a los 2 s.
     * Recibe: la posición de la captura.
     */
    public static void Destello(Vector3 p)
    {
        var obj=new GameObject("Captura luminosa"); obj.transform.position=p+Vector3.up*.6f;
        var ps=obj.AddComponent<ParticleSystem>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main; main.loop=false; main.startLifetime=.75f; main.startSpeed=2.8f; main.startSize=.22f;
        main.startColor=new Color(1,.85f,.3f); main.gravityModifier=-.1f;
        var emission=ps.emission; emission.rateOverTime=0; emission.SetBursts(new[]{new ParticleSystem.Burst(0,22)});
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=MaterialParticulas(); ps.Play(); Destroy(obj,2);
    }
}
