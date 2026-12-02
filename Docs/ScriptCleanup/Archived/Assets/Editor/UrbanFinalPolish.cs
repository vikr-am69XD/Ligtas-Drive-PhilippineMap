using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class UrbanFinalPolish {
 public static void Run(){try{foreach(var name in new[]{"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"}){
 var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");var roots=scene.GetRootGameObjects();
 foreach(var old in roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Clean speed"))old.gameObject.SetActive(false);
 foreach(var i in roots.SelectMany(r=>r.GetComponentsInChildren<MockDataInjector>(true))){i.injectFakeData=false;i.enabled=false;}
 foreach(var end in roots.SelectMany(r=>r.GetComponentsInChildren<EndZoneTrigger>(true))){end.transform.SetPositionAndRotation(new Vector3(-88,.126f,-71.8f),Quaternion.LookRotation(Vector3.left));end.transform.localScale=Vector3.one;var box=end.GetComponent<BoxCollider>();box.center=Vector3.up*1.5f;box.size=new Vector3(3.8f,3,8);box.isTrigger=true;}
 foreach(var e in roots.SelectMany(r=>r.GetComponentsInChildren<RouteBYieldEncounter>(true)).Where(e=>e.name=="Roadwork junction give way")){e.trafficStart=new Vector3(68.2f,e.trafficStart.y,e.trafficStart.z);e.trafficEnd=new Vector3(68.2f,e.trafficEnd.y,e.trafficEnd.z);}
 EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed: "+name);
 }AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
