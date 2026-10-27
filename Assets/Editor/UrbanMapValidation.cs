using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class UrbanMapValidation {
 static T[] All<T>() where T:Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
 public static void Run(){try{
 var output=new StringBuilder();Directory.CreateDirectory("Docs/MapExpansion/Previews");
 foreach(var name in new[]{"AdaptiveModule","TutorialModule","TrafficSignModule","PedestrianAndYieldingModule"}){
 EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");Physics.SyncTransforms();var roads=All<MeshCollider>().Where(RoadSurfaceRegistry.IsRoad).Cast<Collider>().ToArray();
 foreach(var path in All<UniformRoutePath>()){
 var points=path.roadControlPoints.Select(p=>new Vector3(p.x,1.15f,p.z)).ToArray();var samples=UrbanMapExpansion.Resample(points,1);int bad=0;
 for(int i=0;i<samples.Count;i++){var direction=samples[Mathf.Min(i+1,samples.Count-1)]-samples[Mathf.Max(0,i-1)];if(!RoadTrafficSurface.Contains(samples[i],Quaternion.LookRotation(direction),4.5f,1.85f,roads)){if(bad++<80)output.AppendLine(name+" "+path.name+" car footprint outside road "+samples[i].ToString("F2"));}}
 output.AppendLine(name+" "+path.name+": "+bad+" / "+samples.Count+" footprint samples failed");}
 foreach(var p in All<SidewalkPedestrian>().Where(p=>p.name.StartsWith("Urban wandering"))){int bad=0;foreach(var v in UrbanMapExpansion.Resample(p.sidewalkPoints,1))if(!PedestrianSidewalkSurface.Contains(v)||!PedestrianSidewalkSurface.Clearance(v))bad++;output.AppendLine(name+" "+p.name+": "+bad+" unsafe sidewalk samples");}
 foreach(var d in All<RoadTrafficDriver>()){
 int bad=0;var samples=UrbanMapExpansion.Resample(d.path,1);for(int i=0;i<samples.Count;i++){var direction=samples[Mathf.Min(i+1,samples.Count-1)]-samples[Mathf.Max(0,i-1)];var position=new Vector3(samples[i].x,1.15f,samples[i].z);if(!RoadTrafficSurface.Contains(position,Quaternion.LookRotation(direction),d.length,d.width,roads)){if(bad++<5)output.AppendLine(name+" NPC "+d.name+" outside road "+position);}}
 output.AppendLine(name+" NPC "+d.name+": "+bad+" unsafe road samples");}
 if(name=="AdaptiveModule"){
 

 Shot("overview",new Vector3(-95,450,-102),Quaternion.Euler(90,0,0),true,255);
 Shot("market",new Vector3(2,2,-77.3f),Quaternion.LookRotation(Vector3.right),false,60);
 Shot("school",new Vector3(108.2f,2,-88),Quaternion.LookRotation(Vector3.back),false,65);
 Shot("barangay",new Vector3(-50.44f,2,1),Quaternion.LookRotation(Vector3.forward),false,65);
 }
 }
 File.WriteAllText("Docs/MapExpansion/clearance-validation.txt",output.ToString());EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);File.WriteAllText("Docs/MapExpansion/validation-error.txt",e.ToString());EditorApplication.Exit(1);}}
 static void Shot(string name,Vector3 position,Quaternion rotation,bool ortho,float size){
 var camera=new GameObject("Preview camera").AddComponent<Camera>();camera.transform.SetPositionAndRotation(position,rotation);camera.orthographic=ortho;camera.orthographicSize=size;camera.fieldOfView=size;camera.nearClipPlane=.1f;camera.farClipPlane=900;camera.useOcclusionCulling=false;camera.clearFlags=CameraClearFlags.Skybox;
 var target=RenderTexture.GetTemporary(1600,1000,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();File.WriteAllBytes("Docs/MapExpansion/Previews/"+name+".png",texture.EncodeToPNG());RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(camera.gameObject);
 }
}
