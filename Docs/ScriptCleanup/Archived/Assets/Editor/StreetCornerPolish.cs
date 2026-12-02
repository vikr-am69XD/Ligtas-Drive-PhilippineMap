using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class StreetCornerPolish {
 static readonly Vector3[] corners={P(110,-75.5f),P(110,-155),P(20,-155),P(20,-75.5f),P(-52.24f,62),P(74,62),P(74,-75.5f)};
 static Vector3 P(float x,float z)=>new Vector3(x,.286f,z);
 static T[] All<T>() where T:Component=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
 static object Call(string method,params object[] args)=>typeof(DistrictStreetPolish).GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
 static void Set(string field,object value)=>typeof(DistrictStreetPolish).GetField(field,BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,value);
 static void Row(string n,Vector3 a,Vector3 b,Vector3 face,int seed)=>Call("Row",n,a,b,face,seed);
 public static void Run(){try{Directory.CreateDirectory("Docs/StreetCorners/Before");foreach(var name in new[]{"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"}){string path="Assets/Scenes/"+name+".unity",backup="Docs/StreetCorners/Before/"+name+".unity";if(!File.Exists(backup))File.Copy(path,backup);var scene=EditorSceneManager.OpenScene(path);var sig=(string)Call("CourseSignature");var district=scene.GetRootGameObjects().First(g=>g.name=="Philippine Urban Districts").transform;int removed=0;var dense=district.Find("Continuous urban frontage");foreach(Transform child in dense.Cast<Transform>().ToArray()){var r=child.GetComponentInChildren<MeshRenderer>();if(r&&corners.Any(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(r.bounds.center.x,r.bounds.center.z))<36)){UnityEngine.Object.DestroyImmediate(child.gameObject);removed++;}}
 var previous=district.Find("Street corner layouts");if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);var blocks=new GameObject("Street corner layouts").transform;blocks.SetParent(district,false);Set("district",district);Set("blocks",blocks);Set("streets",new List<Vector3[]>{UrbanMapGeometry.Rounded(new[]{P(-15,-75.5f),P(110,-75.5f),P(110,-155),P(20,-155),P(20,-75.5f),P(-5,-75.5f)},14).ToArray(),UrbanMapGeometry.Rounded(new[]{P(-52.24f,-15),P(-52.24f,62),P(74,62),P(74,-75.5f),P(58,-75.5f)},14).ToArray()});Call("InstallSources");Set("occupied",All<MeshRenderer>().Where(r=>r.gameObject.activeInHierarchy&&r.bounds.size.y>1&&r.bounds.size.x>1&&r.bounds.size.z>1&&!r.GetComponentInParent<PrometeoCarController>()&&(r.transform.root.name=="buildings and others"||r.transform.IsChildOf(district))).Select(r=>r.bounds).ToList());
 // Every infill facade follows a straight street; collision-aware packing leaves the curved corner sightlines open.
 Row("Rizal north",P(1,-68.2f),P(102,-68.2f),Vector3.back,3);Row("Rizal south",P(29,-82.8f),P(97,-82.8f),Vector3.forward,8);
 Row("Market west outer",P(12.7f,-145),P(12.7f,-89),Vector3.right,12);Row("Market west inner",P(27.3f,-142),P(27.3f,-93),Vector3.left,4);
 Row("School outer",P(118.5f,-143),P(118.5f,-88),Vector3.left,5);Row("School inner",P(102.7f,-142),P(102.7f,-91),Vector3.right,7);
 Row("Market south outer",P(29,-162.3f),P(104,-162.3f),Vector3.forward,9);Row("Market south inner",P(33,-147.7f),P(97,-147.7f),Vector3.back,14);
 Row("Barangay west outer",P(-59.55f,-8),P(-59.55f,52),Vector3.right,1);Row("Barangay west inner",P(-44.8f,0),P(-44.8f,48),Vector3.left,4);
 Row("Barangay north outer",P(-44,69.3f),P(67,69.3f),Vector3.back,6);Row("Barangay north inner",P(-38,54.7f),P(60,54.7f),Vector3.forward,8);
 Row("Barangay east outer",P(81.3f,-64),P(81.3f,52),Vector3.left,11);Row("Barangay east inner",P(66.7f,-54),P(66.7f,47),Vector3.right,3);
 // Use the original compact corner store only where its whole footprint fits, with no facade intersections.
 var type=typeof(DistrictStreetPolish).GetNestedType("Prototype",BindingFlags.NonPublic);var proto=Activator.CreateInstance(type);type.GetField("renderer").SetValue(proto,All<MeshRenderer>().First(r=>r.transform.root.name=="buildings and others"&&r.name=="tripo_node_ab98f90b"));type.GetField("front").SetValue(proto,Vector3.back);type.GetField("name").SetValue(proto,"tripo_node_ab98f90b");
 foreach(var pair in new[]{new[]{P(92,-94),Vector3.forward},new[]{P(92,-137),Vector3.back},new[]{P(38,-137),Vector3.back},new[]{P(-34,44),Vector3.forward},new[]{P(56,44),Vector3.forward}})Call("Place",proto,pair[0],pair[1],"Set-back corner shop",.6f);
 Physics.SyncTransforms();if(sig!=(string)Call("CourseSignature"))throw new Exception("Course data changed");int added=blocks.childCount;Set("placed",73+added);Call("Validate",name);EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed");AssetDatabase.SaveAssets();File.AppendAllText("Docs/StreetCorners/validation.txt",name+": PASS; removed "+removed+" curved/overlapping infills; "+added+" fitted street-aligned buildings. Course unchanged, routes and walkers clear.\n");if(name=="AdaptiveModule"){Call("Shot","street-corners",new Vector3(139,48,-57),Quaternion.Euler(58,220,0),true,31f);Call("Shot","street-corners-overview",new Vector3(91,72,-191),Quaternion.Euler(58,-25,0),true,60f);Call("Shot","street-corners-driver",new Vector3(108.2f,1.8f,-91),Quaternion.LookRotation(Vector3.back),false,75f);Call("BakeMinimap");}}
 EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");File.AppendAllText("Docs/StreetCorners/validation.txt","PASS completed\n");EditorApplication.Exit(0);}catch(Exception e){Directory.CreateDirectory("Docs/StreetCorners");File.AppendAllText("Docs/StreetCorners/validation.txt","FAIL "+e);Debug.LogException(e);EditorApplication.Exit(1);}}
}
