using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad] public static class DistrictPolishBridge {
 static double next;static bool busy;
 static DistrictPolishBridge(){EditorApplication.update+=Tick;}
 static void Tick(){if(busy||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+1;var file="Temp/DistrictPolishRequest.txt";if(!File.Exists(file))return;var command=File.ReadAllText(file).Trim();if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}File.Delete(file);busy=true;try{if(command=="audit")Audit();else DistrictPolishJobs.Run(command);}catch(Exception e){Directory.CreateDirectory("Docs/DistrictPolish");File.WriteAllText("Docs/DistrictPolish/error.txt",e.ToString());Debug.LogException(e);}finally{busy=false;}}
 [Serializable] class MaterialInfo {public string name,path,shader,texture;public Vector2 scale,offset;}
 [Serializable] class Item {public string name,path,mesh;public bool active;public Vector3 center,size,localCenter,localSize,rotation,scale;public MaterialInfo[] materials;}
 [Serializable] class Report {public string scene;public bool dirty;public Item[] items;}
 static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
 static void Audit(){if(string.IsNullOrEmpty(SceneManager.GetActiveScene().path)&&!SceneManager.GetActiveScene().isDirty)EditorSceneManager.OpenScene("Assets/Scenes/AdaptiveModule.unity");var scene=SceneManager.GetActiveScene();var rs=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true));var report=new Report{scene=scene.path,dirty=scene.isDirty,items=rs.Where(r=>r.GetComponent<MeshFilter>()&&r.GetComponent<MeshFilter>().sharedMesh).Select(r=>{var m=r.GetComponent<MeshFilter>().sharedMesh;return new Item{name=r.name,path=PathOf(r.transform),active=r.gameObject.activeInHierarchy,center=r.bounds.center,size=r.bounds.size,localCenter=m.bounds.center,localSize=m.bounds.size,rotation=r.transform.eulerAngles,scale=r.transform.lossyScale,mesh=AssetDatabase.GetAssetPath(m),materials=r.sharedMaterials.Select(x=>new MaterialInfo{name=x?x.name:"null",path=AssetDatabase.GetAssetPath(x),shader=x?x.shader.name:"",texture=x&&x.mainTexture?AssetDatabase.GetAssetPath(x.mainTexture):"",scale=x?x.mainTextureScale:Vector2.one,offset=x?x.mainTextureOffset:Vector2.zero}).ToArray()};}).ToArray()};Directory.CreateDirectory("Docs/DistrictPolish");File.WriteAllText("Docs/DistrictPolish/asset-audit.json",JsonUtility.ToJson(report,true));}
}
// Implementation is installed after the source asset inventory is reviewed.
public static class DistrictPolishJobs {public static void Run(string command){var active=SceneManager.GetActiveScene();if(active.isDirty)throw new Exception("Unsaved scene changes must be preserved before switching scenes.");if(command=="open-menu")EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");else if(command=="open-tutorial")EditorSceneManager.OpenScene("Assets/Scenes/TutorialModule.unity");else if(command=="open-polished")EditorSceneManager.OpenScene("Assets/Scenes/AdaptiveModule.unity");else throw new Exception("Unknown district job: "+command);Directory.CreateDirectory("Docs/DistrictPolish");File.WriteAllText("Docs/DistrictPolish/editor-status.txt",command+" completed "+DateTime.Now.ToString("O"));}}



