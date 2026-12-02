/*
 * Archivo:      PrepararRastreador.cs  (script de EDITOR)
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Agrega a la escena BosqueLunar todo lo necesario para el
 *               algoritmo A*: los obstáculos (troncos caídos, muros de
 *               piedra y los grupos de árboles), la cuadrícula, el visor
 *               de la ruta y el Zorro de las sombras con su máquina de
 *               estados. Después ejecuta las pruebas de lógica, toma una
 *               foto aérea del mapa y compila el juego.
 *
 *               Se puede ejecutar varias veces: primero borra lo que
 *               haya agregado antes.
 *
 *               Menú: Luciernagas > Preparar A* y construir
 */

using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class PrepararRastreador
{
    const string Escena = "Assets/Escenas/BosqueLunar.unity";
    const string Naturaleza = "Assets/External/Nature/";
    const string Materiales = "Assets/Materiales/Bosque/";

    // Tipos de obstáculo
    enum Tipo { Tronco, Piedra, Arboles }

    // Obstáculo: centro en el plano XZ, tamaño (ancho X, fondo Z) y tipo
    struct Definicion
    {
        public Vector2 centro, tamano; public Tipo tipo;
        public Definicion(float x, float z, float w, float d, Tipo t) { centro = new Vector2(x, z); tamano = new Vector2(w, d); tipo = t; }
    }

    // Distribución de obstáculos del claro. Deja libres el santuario,
    // las luciérnagas, la salida del cazador y la guarida del zorro.
    static readonly Definicion[] obstaculos =
    {
        new Definicion(-8f,   4f,  8, 1, Tipo.Tronco),   // tronco noroeste
        new Definicion( 8.5f, 4f,  7, 1, Tipo.Tronco),   // tronco noreste
        new Definicion(-5f, -11f,  1, 7, Tipo.Piedra),   // muro suroeste
        new Definicion( 5.5f,-11.5f,1, 6, Tipo.Piedra),  // muro sureste
        new Definicion( 0f, -15.5f,9, 1, Tipo.Piedra),   // muro sur (cierra la hondonada)
        new Definicion(-15f, 11f,  1, 6, Tipo.Piedra),   // muro oeste
        new Definicion(-1f,  10f,  6, 1, Tipo.Tronco),   // tronco del centro norte
        new Definicion( 8f,  13f,  1, 6, Tipo.Piedra),   // muro noreste
        new Definicion(15.5f, -4f, 5, 1, Tipo.Tronco),   // tronco este
        // Grupos de árboles que ya existían en la escena
        new Definicion(-15f, -3f, 3.4f, 3.4f, Tipo.Arboles),
        new Definicion( 15f,  1f, 3.4f, 3.4f, Tipo.Arboles),
        new Definicion( -9f, 15f, 3.4f, 3.4f, Tipo.Arboles),
        new Definicion( 15f, 15f, 3.4f, 3.4f, Tipo.Arboles),
        new Definicion(-17f,-15f, 3.4f, 3.4f, Tipo.Arboles),
    };

    static readonly Vector3 GuaridaZorro = new Vector3(14, 0, -14);
    static System.Random azar;

    [MenuItem("Luciernagas/Preparar A* y construir")]
    public static void Ejecutar()
    {
        azar = new System.Random(77);
        Directory.CreateDirectory("Entrega");
        EditorSceneManager.OpenScene(Escena);

        var juego = UnityEngine.Object.FindFirstObjectByType<ControlJuego>();
        if (!juego || !juego.jugador) throw new Exception("No se encontró ControlJuego o el jugador en " + Escena);

        // Borrar lo agregado en una ejecución anterior
        foreach (string nombre in new[] { "Obstáculos A*", "Zorro de las sombras", "Cuadrícula A*" })
        {
            var viejo = GameObject.Find(nombre);
            if (viejo) UnityEngine.Object.DestroyImmediate(viejo);
        }
        juego.enemigos = juego.enemigos.Where(e => e).ToArray();

        // ---- Obstáculos ----
        var raiz = new GameObject("Obstáculos A*").transform;
        Material piedra = Mat("Muro de piedra", new Color(.16f, .2f, .21f));
        int i = 0;
        foreach (var d in obstaculos)
        {
            var o = new GameObject(d.tipo + " " + (i++)).transform;
            o.SetParent(raiz);
            o.position = new Vector3(d.centro.x, 0, d.centro.y);
            o.gameObject.AddComponent<Obstaculo>().tamano = d.tamano;
            if (d.tipo == Tipo.Tronco) Troncos(o, d.tamano);
            else if (d.tipo == Tipo.Piedra) Muro(o, d.tamano, piedra);
        }

        // ---- Zorro de las sombras ----
        float y = juego.jugador.position.y;
        var zorro = CrearZorro(new Vector3(GuaridaZorro.x, y, GuaridaZorro.z));
        var ia = zorro.AddComponent<RastreadorIA>();
        ia.objetivo = juego.jugador;
        ia.refugio = new Vector3(0, y, 0);
        juego.enemigos = juego.enemigos.Concat(new[] { zorro.transform }).ToArray();
        EditorUtility.SetDirty(juego);

        // ---- Cuadrícula y visor de A* ----
        var cuadricula = new GameObject("Cuadrícula A*");
        cuadricula.AddComponent<Cuadricula>();
        var visor = cuadricula.AddComponent<VisorAEstrella>();
        visor.rastreador = ia;
        visor.material = MaterialRastro();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        // ---- Pruebas y foto aérea ----
        PruebasLogica.Ejecutar();
        FotoAerea("Entrega/mapa-aestrella.png");

        if (Environment.GetCommandLineArgs().Contains("-sinBuild")) return;
        var reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Escena },
            locationPathName = "Build/CazadorDeLuciernagas.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        File.WriteAllText("Entrega/build.txt", reporte.summary.result + "\nDuración: " + reporte.summary.totalTime + "\nBytes: " + reporte.summary.totalSize);
        if (reporte.summary.result != BuildResult.Succeeded) throw new Exception("La compilación falló: " + reporte.summary.result);
    }

    static float R(float a, float b) { return (float)(a + azar.NextDouble() * (b - a)); }

    // Material transparente para la línea de la ruta y las celdas de F1
    static Material MaterialRastro()
    {
        const string ruta = "Assets/Materiales/Rastro AEstrella.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (!m) { m = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(m, ruta); }
        return m;
    }

    // Instancia un modelo del kit de naturaleza con los materiales de la paleta del bosque
    static GameObject Modelo(string nombre, Transform padre)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Naturaleza + nombre + ".fbx");
        if (!prefab) return null;
        var o = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        o.transform.SetParent(padre, false);
        foreach (var r in o.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++)
            {
                string n = mats[k] ? mats[k].name : "default";
                var paleta = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "Nature " + n + ".mat");
                if (paleta) mats[k] = paleta;
            }
            r.sharedMaterials = mats;
        }
        o.isStatic = true;
        return o;
    }

    // Caja que envuelve a todos los renderers de un objeto
    static Bounds Caja(GameObject o)
    {
        var rs = o.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Ajusta un modelo para que su lado largo mida "largo", apoyado en el piso
    static void Ajustar(GameObject o, Vector3 centro, float largo, bool largoEnX, float giro)
    {
        o.transform.position = Vector3.zero; o.transform.rotation = Quaternion.identity; o.transform.localScale = Vector3.one;
        Bounds b = Caja(o);
        bool modeloEnX = b.size.x >= b.size.z;
        float escala = largo / Mathf.Max(b.size.x, b.size.z);
        float angulo = (modeloEnX == largoEnX ? 0 : 90) + giro;
        o.transform.localScale = Vector3.one * escala;
        o.transform.rotation = Quaternion.Euler(0, angulo, 0);
        b = Caja(o);
        o.transform.position = new Vector3(centro.x - (b.center.x), -b.min.y, centro.z - (b.center.z));
    }

    // Troncos caídos a lo largo de la zona bloqueada
    static void Troncos(Transform padre, Vector2 tamano)
    {
        bool enX = tamano.x >= tamano.y;
        float largo = Mathf.Max(tamano.x, tamano.y);
        int piezas = Mathf.Max(1, Mathf.RoundToInt(largo / 2.6f));
        float segmento = largo / piezas;
        for (int k = 0; k < piezas; k++)
        {
            var t = Modelo("log", padre);
            if (!t) return;
            float offset = -largo / 2 + segmento * (k + .5f);
            Vector3 c = padre.position + (enX ? new Vector3(offset, 0, R(-.15f, .15f)) : new Vector3(R(-.15f, .15f), 0, offset));
            Ajustar(t, c, segmento * 1.08f, enX, R(-6, 6));
        }
        // Un tocón en cada extremo
        for (int lado = -1; lado <= 1; lado += 2)
        {
            var s = Modelo("stump_round", padre);
            if (!s) continue;
            Vector3 c = padre.position + (enX ? new Vector3(lado * largo / 2, 0, 0) : new Vector3(0, 0, lado * largo / 2));
            Ajustar(s, c, .9f, true, R(0, 360));
        }
    }

    // Muro de piedra: base de piedra y rocas encima
    static void Muro(Transform padre, Vector2 tamano, Material piedra)
    {
        var baseMuro = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseMuro.name = "Base del muro";
        UnityEngine.Object.DestroyImmediate(baseMuro.GetComponent<Collider>());
        baseMuro.transform.SetParent(padre, false);
        baseMuro.transform.localPosition = new Vector3(0, .15f, 0);
        baseMuro.transform.localScale = new Vector3(tamano.x * .8f, .3f, tamano.y * .8f);
        if (piedra) baseMuro.GetComponent<Renderer>().sharedMaterial = piedra;
        baseMuro.isStatic = true;

        bool enX = tamano.x >= tamano.y;
        float largo = Mathf.Max(tamano.x, tamano.y);
        int rocas = Mathf.Max(2, Mathf.RoundToInt(largo / 1.15f));
        for (int k = 0; k < rocas; k++)
        {
            var r = Modelo(k % 3 == 2 ? "rock_smallA" : (k % 2 == 0 ? "rock_largeA" : "rock_largeB"), padre);
            if (!r) continue;
            float offset = -largo / 2 + largo * (k + .5f) / rocas;
            Vector3 c = padre.position + (enX ? new Vector3(offset, 0, 0) : new Vector3(0, 0, offset));
            Ajustar(r, c, R(1.5f, 1.9f), true, R(0, 360));
        }
    }

    // ---- Construcción del zorro con primitivas ----

    static Material Mat(string nombre, Color color, bool brilla = false)
    {
        string ruta = "Assets/Materiales/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, ruta); }
        m.color = color; m.SetFloat("_Glossiness", .1f);
        if (brilla) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * 2.2f); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, Vector3 rot = default(Vector3))
    {
        var g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    static Transform Pivote(string nombre, Transform padre, Vector3 pos)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false); g.localPosition = pos;
        return g;
    }

    static GameObject CrearZorro(Vector3 posicion)
    {
        Material pelaje = Mat("Zorro pelaje", new Color(.72f, .28f, .1f));
        Material oscuro = Mat("Zorro oscuro", new Color(.12f, .07f, .06f));
        Material crema = Mat("Zorro crema", new Color(.92f, .84f, .7f));
        Material ojos = Mat("Zorro ojos", new Color(.85f, 1f, .35f), true);

        var zorro = new GameObject("Zorro de las sombras");
        zorro.transform.position = posicion;
        // La raíz está a la altura del jugador; el suelo queda en Y local -0.5
        Transform cuerpo = Pivote("Cuerpo", zorro.transform, Vector3.zero);

        Pieza(PrimitiveType.Capsule, "Torso", cuerpo, new Vector3(0, .02f, 0), new Vector3(.5f, .56f, .46f), pelaje, new Vector3(90, 0, 0));
        Pieza(PrimitiveType.Sphere, "Pecho", cuerpo, new Vector3(0, -.06f, .36f), new Vector3(.34f, .3f, .3f), crema);
        Pieza(PrimitiveType.Sphere, "Cabeza", cuerpo, new Vector3(0, .26f, .62f), new Vector3(.38f, .34f, .4f), pelaje);
        Pieza(PrimitiveType.Cube, "Hocico", cuerpo, new Vector3(0, .2f, .86f), new Vector3(.14f, .12f, .26f), crema);
        Pieza(PrimitiveType.Sphere, "Nariz", cuerpo, new Vector3(0, .23f, .99f), new Vector3(.07f, .06f, .06f), oscuro);
        Pieza(PrimitiveType.Sphere, "Ojo izquierdo", cuerpo, new Vector3(-.1f, .31f, .78f), new Vector3(.07f, .07f, .05f), ojos);
        Pieza(PrimitiveType.Sphere, "Ojo derecho", cuerpo, new Vector3(.1f, .31f, .78f), new Vector3(.07f, .07f, .05f), ojos);
        Pieza(PrimitiveType.Cube, "Oreja izquierda", cuerpo, new Vector3(-.12f, .49f, .58f), new Vector3(.1f, .2f, .05f), oscuro, new Vector3(0, 0, 15));
        Pieza(PrimitiveType.Cube, "Oreja derecha", cuerpo, new Vector3(.12f, .49f, .58f), new Vector3(.1f, .2f, .05f), oscuro, new Vector3(0, 0, -15));

        // Cola que se mueve de lado a lado
        Transform cola = Pivote("Base de la cola", cuerpo, new Vector3(0, .12f, -.5f));
        Pieza(PrimitiveType.Capsule, "Cola", cola, new Vector3(0, .12f, -.25f), new Vector3(.17f, .3f, .17f), pelaje, new Vector3(-60, 0, 0));
        Pieza(PrimitiveType.Sphere, "Punta de la cola", cola, new Vector3(0, .25f, -.5f), new Vector3(.15f, .15f, .15f), crema);
        var meneo = cola.gameObject.AddComponent<AnimacionAleteo>();
        meneo.angulo = 22; meneo.frecuencia = 6; meneo.direccion = 1;

        // Patas: pivote en la cadera y el hombro para animar la caminata
        Transform[] patas = new Transform[4];
        Vector3[] apoyos = { new Vector3(-.15f, -.05f, -.32f), new Vector3(.15f, -.05f, -.32f), new Vector3(-.15f, -.05f, .34f), new Vector3(.15f, -.05f, .34f) };
        string[] nombres = { "Pata trasera izquierda", "Pata trasera derecha", "Pata delantera izquierda", "Pata delantera derecha" };
        for (int k = 0; k < 4; k++)
        {
            patas[k] = Pivote(nombres[k], cuerpo, apoyos[k]);
            Pieza(PrimitiveType.Cube, "Pierna", patas[k], new Vector3(0, -.21f, 0), new Vector3(.11f, .4f, .11f), k < 2 ? pelaje : oscuro);
            Pieza(PrimitiveType.Cube, "Pezuña", patas[k], new Vector3(0, -.42f, .03f), new Vector3(.13f, .06f, .17f), oscuro);
        }

        // Trote: AnimacionCaminar mueve en pares diagonales (trasera
        // izquierda con delantera derecha y viceversa)
        var caminar = zorro.AddComponent<AnimacionCaminar>();
        caminar.cuerpo = cuerpo;
        caminar.piernaIzquierda = patas[0];
        caminar.piernaDerecha = patas[1];
        caminar.brazoIzquierdo = patas[2];
        caminar.brazoDerecho = patas[3];
        caminar.anguloPiernas = 34; caminar.anguloBrazos = 34; caminar.frecuencia = 11; caminar.alturaRebote = .04f;
        return zorro;
    }

    // Foto desde arriba del claro para revisar la distribución de obstáculos
    static void FotoAerea(string ruta)
    {
        var g = new GameObject("Cámara aérea temporal");
        var cam = g.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 21; cam.farClipPlane = 200;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        g.transform.position = new Vector3(0, 80, 0); g.transform.rotation = Quaternion.Euler(90, 0, 0);
        var rt = new RenderTexture(1024, 1024, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); tex.Apply();
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(g);
    }
}
