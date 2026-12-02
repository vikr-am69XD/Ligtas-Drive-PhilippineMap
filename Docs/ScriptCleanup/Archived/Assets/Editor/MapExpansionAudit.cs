using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MapExpansionAudit
{
    [Serializable] class Item {public string name,path;public Vector3 position,size;}
    [Serializable] class Route {public string name;public Vector3[] controls,markers;}
    [Serializable] class Audit {public Item[] geometry,boundaries;public Route[] routes;}
    static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    public static void Run()
    {
        try{
            var s=EditorSceneManager.OpenScene("Assets/Scenes/AdaptiveModule.unity");var roots=s.GetRootGameObjects();
            var renderers=roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var data=new Audit{geometry=renderers.Where(r=>r.bounds.size.x>15||r.bounds.size.z>15||r.name.ToLower().Contains("ramp")).Select(r=>new Item{name=r.name,path=PathOf(r.transform),position=r.bounds.center,size=r.bounds.size}).ToArray(),boundaries=roots.SelectMany(r=>r.GetComponentsInChildren<PlayerOnlyBoundary>(true)).Select(b=>new Item{name=b.name,path=PathOf(b.transform),position=b.transform.position,size=b.GetComponent<Collider>().bounds.size}).ToArray(),routes=roots.SelectMany(r=>r.GetComponentsInChildren<UniformRoutePath>(true)).Select(r=>new Route{name=r.name,controls=r.roadControlPoints,markers=r.GetComponentsInChildren<CheckpointTrigger>(true).Select(c=>c.transform.position).ToArray()}).ToArray()};
            Directory.CreateDirectory("Docs/MapExpansion");File.WriteAllText("Docs/MapExpansion/map-audit.json",JsonUtility.ToJson(data,true));
            var camera=new GameObject("Audit camera").AddComponent<Camera>();camera.transform.position=new Vector3(-160,340,-160);camera.transform.rotation=Quaternion.Euler(90,0,0);camera.orthographic=true;camera.orthographicSize=220;camera.farClipPlane=700;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.18f,.2f);camera.cullingMask=~0;camera.useOcclusionCulling=false;
            var target=RenderTexture.GetTemporary(1600,1600,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(1600,1600,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,1600),0,0);texture.Apply();File.WriteAllBytes("Docs/MapExpansion/map-before.png",texture.EncodeToPNG());RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(camera.gameObject);
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
