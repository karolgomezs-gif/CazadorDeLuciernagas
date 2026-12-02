/*
 * Archivo:      PrepararExplorador.cs  (script de EDITOR)
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Coloca el modelo animado del explorador (paquete KayKit,
 *               licencia CC0) dentro del objeto del jugador:
 *               1. Importa el modelo con animaciones de tipo Legacy y deja
 *                  solo los clips de reposo, caminar, correr y sigilo, en
 *                  ciclo.
 *               2. Oculta el cuerpo de primitivas anterior y agrega el
 *                  modelo con su textura.
 *               3. Le agrega el componente AnimadorExplorador, que elige
 *                  el clip según el estado del jugador, y una luz cálida
 *                  que funciona como farol.
 *               Lo llama PrepararBosque al construir la escena.
 */

using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class PrepararExplorador
{
    /*
     * Crear
     * Recibe: el transform del jugador donde se coloca el modelo.
     */
    public static void Crear(Transform jugador)
    {
        const string path="Assets/External/KayKit/RogueHooded.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(path);
        imp.animationType=ModelImporterAnimationType.Legacy;
        imp.importAnimation=true; imp.animationCompression=ModelImporterAnimationCompression.KeyframeReduction;
        var clips=imp.defaultClipAnimations;
        File.WriteAllText("Entrega/clips-kaykit.txt",string.Join("\n",clips.Select(c=>c.name)));
        var selected=clips.Where(c=>c.name.IndexOf("Idle",StringComparison.OrdinalIgnoreCase)>=0 || c.name.IndexOf("Walking",StringComparison.OrdinalIgnoreCase)>=0 || c.name.IndexOf("Running",StringComparison.OrdinalIgnoreCase)>=0 || c.name.IndexOf("Sneak",StringComparison.OrdinalIgnoreCase)>=0).ToArray();
        if(selected.Length==0) throw new Exception("No se encontraron animaciones KayKit");
        foreach(var c in selected) { c.loopTime=true; c.wrapMode=WrapMode.Loop; }
        imp.clipAnimations=selected; imp.SaveAndReimport();
        foreach(Transform child in jugador) child.gameObject.SetActive(false);
        var old=jugador.GetComponent<AnimacionCaminar>(); if(old) old.enabled=false;
        jugador.localScale=Vector3.one;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.name="Explorador KayKit"; model.transform.SetParent(jugador,false);
        model.transform.localPosition=new Vector3(0,-jugador.position.y,0); model.transform.localScale=Vector3.one*1.2f;
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/External/KayKit/Explorador.mat");
        if(!material) { material=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material,"Assets/External/KayKit/Explorador.mat"); }
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/KayKit/rogue_texture.png");
        material.color=Color.white; material.SetFloat("_Glossiness",.12f); EditorUtility.SetDirty(material);
        foreach(var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterial=material;
        var anim=model.GetComponent<Animation>(); if(!anim) anim=model.AddComponent<Animation>();
        var imported=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        foreach(var clip in imported) { clip.wrapMode=WrapMode.Loop; anim.AddClip(clip,clip.name); }
        string Buscar(string term)=>(imported.FirstOrDefault(c=>c.name.Equals(term,StringComparison.OrdinalIgnoreCase))??imported.FirstOrDefault(c=>c.name.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0))?.name;
        var driver=model.AddComponent<AnimadorExplorador>(); driver.jugador=jugador.GetComponent<MovimientoJugador>();
        driver.reposo=Buscar("Idle"); driver.caminar=Buscar("Walking_A"); driver.correr=Buscar("Running_A"); driver.sigilo=Buscar("Sneak")??driver.caminar;
        if(driver.reposo==null || driver.caminar==null || driver.correr==null) throw new Exception("Faltan clips esenciales");
        anim.clip=imported.First(c=>c.name==driver.reposo); anim.playAutomatically=true;
        anim.clip.SampleAnimation(model,0);
        var farol=new GameObject("Luz del explorador"); farol.transform.SetParent(jugador,false); farol.transform.localPosition=new Vector3(0,1.2f,.3f);
        var luz=farol.AddComponent<Light>(); luz.color=new Color(1,.76f,.38f); luz.intensity=1.7f; luz.range=4; luz.shadows=LightShadows.None;
    }
}
