using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class PedestrianNavProof {
 static T[] All<T>() where T:Component=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
 public static void Run(){try{foreach(var name in new[]{"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"}){EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");Physics.SyncTransforms();foreach(var surface in All<NavMeshSurface>().Where(s=>s.enabled))surface.AddData();int legs=0,fail=0;foreach(var walker in All<SidewalkPedestrian>()){for(int i=1;i<walker.sidewalkPoints.Length;i++){legs++;bool start=NavMesh.SamplePosition(walker.sidewalkPoints[i-1],out var a,.85f,1);bool end=NavMesh.SamplePosition(walker.sidewalkPoints[i],out var b,.85f,1);var path=new NavMeshPath();if(!start||!end||!NavMesh.CalculatePath(a.position,b.position,1,path)||path.status!=NavMeshPathStatus.PathComplete){fail++;File.AppendAllText("Docs/PedestrianNavigation/connectivity.txt",name+": incomplete "+walker.name+" leg "+i+"\n");}}}File.AppendAllText("Docs/PedestrianNavigation/connectivity.txt",name+": "+legs+" patrol legs checked, "+fail+" incomplete paths\n");if(fail>0)throw new Exception("NavMesh patrol connectivity failed");if(name=="AdaptiveModule"){var tri=NavMesh.CalculateTriangulation();var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=tri.vertices.Select(v=>v+Vector3.up*.035f).ToArray();mesh.triangles=tri.indices;mesh.RecalculateNormals();var g=new GameObject("Navigation proof overlay",typeof(MeshFilter),typeof(MeshRenderer));g.GetComponent<MeshFilter>().sharedMesh=mesh;var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",new Color(0,.8f,1));mat.SetFloat("_Cull",0);g.GetComponent<MeshRenderer>().sharedMaterial=mat;typeof(DistrictStreetPolish).GetMethod("Shot",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{"pedestrian-navmesh",new Vector3(95,35,-53),Quaternion.Euler(55,160,0),true,34f});}}
 EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");File.AppendAllText("Docs/PedestrianNavigation/connectivity.txt","PASS completed\n");EditorApplication.Exit(0);}catch(Exception e){File.AppendAllText("Docs/PedestrianNavigation/connectivity.txt","FAIL "+e);Debug.LogException(e);EditorApplication.Exit(1);}}
}
