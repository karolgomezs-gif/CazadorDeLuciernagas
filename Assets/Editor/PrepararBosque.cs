/*
 * Archivo:      PrepararBosque.cs  (script de EDITOR)
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Construye la escena BosqueLunar a partir de la escena
 *               original Juego: conserva los personajes y su lógica y
 *               sustituye el paisaje de primitivas por el bosque con
 *               modelos del kit de naturaleza (licencia CC0):
 *               - Borde boscoso de 96 árboles y 48 rocas, vegetación baja
 *                 que no bloquea el paso y un sendero serpenteante con
 *                 textura de ruido generada por código.
 *               - El santuario de piedra con cristales en el centro.
 *               - Las posiciones y parámetros de los personajes, la ruta
 *                 del búho, la iluminación nocturna, la niebla y la cámara.
 *               Después ejecuta las pruebas de lógica y compila el juego.
 *               Los números aleatorios usan una semilla fija (2026) para
 *               que el bosque siempre quede igual.
 *
 *               Menú: Luciernagas > Preparar bosque y construir
 */

using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
public static class PrepararBosque
{
    // Objeto que agrupa todo el paisaje
    static Transform arte;
    // Generador de números aleatorios con semilla fija
    static System.Random random=new System.Random(2026);
    // Carpeta y materiales del bosque
    static string mats="Assets/Materiales/Bosque";
    static Material suelo,piedra,musgo,brillo,camino;
    // Materiales ya convertidos a la paleta del bosque, por nombre
    static System.Collections.Generic.Dictionary<string,Material> paleta=new System.Collections.Generic.Dictionary<string,Material>();
    // Número aleatorio entre a y b
    static float R(float a,float b)=>(float)(a+random.NextDouble()*(b-a));

    /*
     * Ejecutar construye la escena, la guarda, corre las pruebas y compila.
     */
    [MenuItem("Luciernagas/Preparar bosque y construir")]
    public static void Ejecutar()
    {
        random=new System.Random(2026); paleta.Clear(); Directory.CreateDirectory("Entrega"); Directory.CreateDirectory(mats);
        EditorSceneManager.OpenScene("Assets/Escenas/Juego.unity");
        var juego=UnityEngine.Object.FindFirstObjectByType<ControlJuego>();
        if(!juego || !juego.jugador || juego.luciernagas.Length==0) throw new Exception("Faltan referencias esenciales de la escena original");
        string resumen=string.Join("\n",UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>!t.parent).Select(t=>t.name+" "+t.position+" "+t.localScale));
        File.WriteAllText("Entrega/escena-original.txt",resumen);
        // Conservamos personajes y sus rigs originales; sustituimos el paisaje de primitivas.
        foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t && !t.parent && new[]{"Arbol","Arbusto","Roca","Estrella"}.Contains(t.name)) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var mini=GameObject.Find("CamaraAerea"); if(mini) UnityEngine.Object.DestroyImmediate(mini);
        arte=new GameObject("Bosque · dirección artística").transform;
        suelo=Mat("Musgo profundo",new Color(.045f,.105f,.082f));
        piedra=Mat("Piedra azul",new Color(.21f,.31f,.35f));
        musgo=Mat("Helechos",new Color(.13f,.35f,.29f));
        camino=Mat("Sendero",new Color(.15f,.20f,.15f));
        brillo=Mat("Ámbar luminoso",new Color(1,.77f,.29f),true);
        var piso=GameObject.Find("Piso");
        if(piso) { piso.GetComponent<Renderer>().sharedMaterial=suelo; piso.transform.localScale=new Vector3(5.4f,1,5.4f); }
        // Borde boscoso denso, con siluetas distintas y claros interiores legibles.
        string[] trees={"tree_pineTallA_detailed","tree_pineRoundA","tree_oak","tree_detailed"};
        for(int i=0;i<96;i++)
        {
            float a=i*Mathf.PI*2/96, radio=R(23,29);
            var t=Modelo(trees[i%trees.Length],new Vector3(Mathf.Cos(a)*radio,0,Mathf.Sin(a)*radio),R(2.7f,4.4f));
            if(t) t.rotation=Quaternion.Euler(0,R(0,360),0);
        }
        for(int i=0;i<48;i++)
        {
            float a=R(0,Mathf.PI*2),r=R(19.8f,22.7f);
            Modelo(i%2==0?"rock_largeA":"rock_largeB",new Vector3(Mathf.Cos(a)*r,-.1f,Mathf.Sin(a)*r),R(1.2f,2.2f));
        }
        // Vegetación baja no bloquea rutas ni oculta objetivos.
        for(int i=0;i<165;i++)
        {
            var p=new Vector3(R(-21,21),.02f,R(-21,21));
            if(p.magnitude<3) continue;
            string n=i%8==0?"flower_purpleA":i%5==0?"mushroom_redGroup":i%3==0?"plant_bushDetailed":"grass_large";
            Modelo(n,p,R(.45f,1.1f));
        }
        // Sendero continuo con bordes irregulares y suelo texturizado.
        var tex=new Texture2D(256,256,TextureFormat.RGB24,true);
        for(int y=0;y<256;y++) for(int x=0;x<256;x++)
        {
            float v=.7f+Mathf.PerlinNoise(x*.08f,y*.08f)*.35f+Mathf.PerlinNoise(x*.4f,y*.4f)*.12f;
            tex.SetPixel(x,y,new Color(v,v,v));
        }
        tex.Apply(); File.WriteAllBytes("Assets/Materiales/Bosque/Suelo.png",tex.EncodeToPNG());
        AssetDatabase.ImportAsset("Assets/Materiales/Bosque/Suelo.png");
        suelo.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materiales/Bosque/Suelo.png");
        suelo.mainTextureScale=new Vector2(12,12); camino.mainTexture=suelo.mainTexture; camino.mainTextureScale=new Vector2(2,12);
        Sendero();
        Vector3[] grupos={new Vector3(-15,0,-3),new Vector3(15,0,1),new Vector3(-9,0,15),new Vector3(15,0,15),new Vector3(-17,0,-15)};
        foreach(var centro in grupos) for(int k=0;k<3;k++) Modelo(trees[k%4],centro+new Vector3(R(-1.5f,1.5f),0,R(-1.5f,1.5f)),R(2.6f,3.4f));
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.PI/8;
            Forma(PrimitiveType.Cube,"Piedra del claro",new Vector3(Mathf.Cos(a)*2.1f,.13f,Mathf.Sin(a)*2.1f),new Vector3(.5f,.26f,.6f),piedra).rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
        }
        Forma(PrimitiveType.Cylinder,"Santuario",new Vector3(0,.06f,0),new Vector3(3.5f,.07f,3.5f),piedra);
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI*2/5;
            Vector3 p=new Vector3(Mathf.Cos(a)*1.25f,.4f,Mathf.Sin(a)*1.25f);
            Forma(PrimitiveType.Cube,"Cristal del santuario",p,new Vector3(.13f,.45f,.13f),brillo).rotation=Quaternion.Euler(0,45,15);
        }
        // Referencias de juego conservadas con posiciones balanceadas.
        float py=juego.jugador.position.y; juego.jugador.position=new Vector3(0,py,-7);
        juego.jugador.localScale*=1.25f;
        var mov=juego.jugador.GetComponent<MovimientoJugador>(); mov.velocidad=5.7f; mov.limite=18.5f;
        PrepararExplorador.Crear(juego.jugador);
        var guardian=UnityEngine.Object.FindFirstObjectByType<GuardianIA>();
        guardian.transform.position=new Vector3(8,guardian.transform.position.y,6);
        guardian.velocidad=4.1f; guardian.rangoVision=10; guardian.anguloVision=42;
        guardian.ruta=new[]{new Vector3(5,guardian.transform.position.y,3),new Vector3(12,guardian.transform.position.y,3),new Vector3(12,guardian.transform.position.y,12),new Vector3(5,guardian.transform.position.y,12)};
        var bat=UnityEngine.Object.FindFirstObjectByType<PersecucionSimple>();
        bat.transform.position=new Vector3(-10,bat.transform.position.y,9); bat.velocidad=2.2f;
        Vector2[] ubicaciones={new Vector2(-10,-7),new Vector2(10,-7),new Vector2(-12,8),new Vector2(12,10),new Vector2(0,15)};
        for(int i=0;i<juego.luciernagas.Length;i++)
        {
            var l=juego.luciernagas[i]; l.position=new Vector3(ubicaciones[i].x,l.position.y,ubicaciones[i].y);
            var ia=l.GetComponent<LuciernagaIA>(); ia.velocidad=i==4?3.2f:2.6f; ia.rangoVision=6; ia.limite=18;
            var trail=l.gameObject.AddComponent<TrailRenderer>(); trail.time=.5f; trail.startWidth=.1f; trail.endWidth=0;
            trail.sharedMaterial=brillo; trail.startColor=new Color(1,.85f,.4f,.5f); trail.endColor=new Color(1,.8f,.3f,0);
            var c=Forma(PrimitiveType.Cylinder,"Marca de claro "+i,new Vector3(ubicaciones[i].x,.03f,ubicaciones[i].y),new Vector3(2.6f,.03f,2.6f),camino);
        }
        foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if(l.type==LightType.Directional) { l.intensity=.8f; l.color=new Color(.66f,.81f,1); l.transform.rotation=Quaternion.Euler(48,-32,0); l.shadows=LightShadows.Soft; l.shadowStrength=.65f; }
            else { l.shadows=LightShadows.None; l.renderMode=LightRenderMode.Auto; l.range=Mathf.Min(l.range,5); }
        }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.15f,.23f,.30f);
        RenderSettings.ambientEquatorColor=new Color(.09f,.16f,.19f);
        RenderSettings.ambientGroundColor=new Color(.035f,.065f,.055f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.07f,.16f,.21f); RenderSettings.fogDensity=.012f;
        var cam=Camera.main; cam.orthographic=true; cam.orthographicSize=9.5f; cam.farClipPlane=120;
        cam.backgroundColor=RenderSettings.fogColor; cam.clearFlags=CameraClearFlags.SolidColor;
        cam.transform.rotation=Quaternion.Euler(47,0,0);
        var follow=cam.GetComponent<CamaraSeguir>(); follow.desplazamiento=new Vector3(0,18,-17); follow.suavizado=5;
        cam.transform.position=juego.jugador.position+follow.desplazamiento;
        // Anima suavemente núcleos; los rigs de brazos, piernas y alas siguen los originales.
        foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t.name=="Nucleo") t.gameObject.AddComponent<PulsoVisual>().fase=R(0,6);
            else if(t.name=="Halo") t.gameObject.SetActive(false);
        QualitySettings.pixelLightCount=4; QualitySettings.shadowDistance=45; QualitySettings.antiAliasing=4;
        PlayerSettings.companyName="Karol Nathalia Gomez"; PlayerSettings.productName="Cazador de Luciérnagas";
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed; PlayerSettings.runInBackground=true;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Escenas/BosqueLunar.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Escenas/BosqueLunar.unity",true)};
        AssetDatabase.SaveAssets();
        Captura(cam,"Entrega/bosque-editor.png");
        PruebasLogica.Ejecutar();
        if(Environment.GetCommandLineArgs().Contains("-sinBuild")) return;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Escenas/BosqueLunar.unity"},locationPathName="Build/CazadorDeLuciernagas.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        File.WriteAllText("Entrega/build.txt",report.summary.result+"\nDuración: "+report.summary.totalTime+"\nBytes: "+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Build falló: "+report.summary.result);
    }
    // Crea o actualiza un material mate con el color indicado (opcionalmente luminoso)
    static Material Mat(string nombre,Color color,bool emitir=false)
    {
        var old=AssetDatabase.LoadAssetAtPath<Material>(mats+"/"+nombre+".mat");
        var mat=old?old:new Material(Shader.Find("Standard")); mat.name=nombre; mat.color=color;
        mat.SetFloat("_Glossiness",.08f); mat.enableInstancing=true;
        if(emitir) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",color*1.5f); }
        string path=mats+"/"+nombre+".mat"; if(!old) AssetDatabase.CreateAsset(mat,path); else EditorUtility.SetDirty(mat); return mat;
    }
    // Instancia un modelo del kit de naturaleza y cambia sus materiales por
    // los de la paleta del bosque según el nombre (madera, hojas, etc.)
    static Transform Modelo(string nombre,Vector3 p,float escala)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/External/Nature/"+nombre+".fbx");
        if(!prefab) return null;
        var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab); o.transform.SetParent(arte);
        o.transform.position=p; o.transform.localScale=Vector3.one*escala; o.transform.rotation=Quaternion.Euler(0,R(0,360),0);
        foreach(var renderer in o.GetComponentsInChildren<Renderer>())
        {
            var materiales=renderer.sharedMaterials;
            for(int i=0;i<materiales.Length;i++)
            {
                string n=materiales[i]?materiales[i].name:"default";
                if(!paleta.TryGetValue(n,out var material))
                {
                    string key=n.ToLowerInvariant(); Color c;
                    if(key.Contains("wood") || key.Contains("dirt")) c=new Color(.22f,.14f,.095f);
                    else if(key.Contains("leaf") || key.Contains("grass")) c=new Color(.065f,.24f,.155f);
                    else if(key.Contains("purple")) c=new Color(.48f,.32f,.65f);
                    else if(key.Contains("red")) c=new Color(.63f,.26f,.16f);
                    else if(key.Contains("white") || key.Contains("tan")) c=new Color(.6f,.56f,.36f);
                    else c=new Color(.20f,.28f,.29f);
                    material=Mat("Nature "+n,c); paleta[n]=material;
                }
                materiales[i]=material;
            }
            renderer.sharedMaterials=materiales;
        }
        o.isStatic=true;
        return o.transform;
    }
    // Crea una primitiva decorativa sin colisionador
    static Transform Forma(PrimitiveType tipo,string nombre,Vector3 p,Vector3 escala,Material mat)
    {
        var g=GameObject.CreatePrimitive(tipo); g.name=nombre; g.transform.SetParent(arte);
        g.transform.position=p; g.transform.localScale=escala; g.GetComponent<Renderer>().sharedMaterial=mat;
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic=true; return g.transform;
    }
    // Genera la malla del sendero: 81 pares de vértices a lo largo de Z que
    // ondulan en X con una función seno y tienen un ancho variable
    static void Sendero()
    {
        var vertices=new Vector3[162]; var uv=new Vector2[162]; var tris=new int[80*6];
        for(int i=0;i<=80;i++)
        {
            float z=-22+i*.55f, x=Mathf.Sin(z*.19f)*4, w=.75f+Mathf.Sin(i*1.9f)*.12f;
            vertices[i*2]=new Vector3(x-w,.025f,z); vertices[i*2+1]=new Vector3(x+w,.025f,z);
            uv[i*2]=new Vector2(0,i/80f); uv[i*2+1]=new Vector2(1,i/80f);
            if(i<80) { int k=i*6,v=i*2; tris[k]=v; tris[k+1]=v+2; tris[k+2]=v+1; tris[k+3]=v+1; tris[k+4]=v+2; tris[k+5]=v+3; }
        }
        var mesh=new Mesh{name="Sendero serpenteante",vertices=vertices,uv=uv,triangles=tris}; mesh.RecalculateNormals();
        string path=mats+"/Sendero.asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old) { EditorUtility.CopySerialized(mesh,old); UnityEngine.Object.DestroyImmediate(mesh); mesh=old; } else AssetDatabase.CreateAsset(mesh,path);
        var o=new GameObject("Sendero"); o.transform.SetParent(arte); o.AddComponent<MeshFilter>().sharedMesh=mesh; o.AddComponent<MeshRenderer>().sharedMaterial=camino;
    }
    // Guarda en un archivo PNG lo que ve la cámara (1280 x 720)
    static void Captura(Camera cam,string path)
    {
        var rt=new RenderTexture(1280,720,24); cam.targetTexture=rt; cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
        File.WriteAllBytes(path,tex.EncodeToPNG()); cam.targetTexture=null; RenderTexture.active=null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
    }
}
