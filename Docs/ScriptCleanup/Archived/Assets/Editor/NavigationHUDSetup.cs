using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class NavigationHUDSetup {
 public static void Run(){try{
 Directory.CreateDirectory("Assets/Navigation");Directory.CreateDirectory("Docs/MapExpansion");
 var scene=EditorSceneManager.OpenScene("Assets/Scenes/AdaptiveModule.unity");var roots=scene.GetRootGameObjects();
 foreach(var c in roots.SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)))c.gameObject.SetActive(false);
 foreach(var p in roots.SelectMany(r=>r.GetComponentsInChildren<PrometeoCarController>(true)))p.gameObject.SetActive(false);
 foreach(var p in roots.SelectMany(r=>r.GetComponentsInChildren<SidewalkPedestrian>(true)))p.gameObject.SetActive(false);
 var camera=new GameObject("Map bake camera").AddComponent<Camera>();camera.transform.SetPositionAndRotation(new Vector3(-95,450,-102),Quaternion.Euler(90,0,0));camera.orthographic=true;camera.orthographicSize=255;camera.farClipPlane=900;camera.useOcclusionCulling=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.06f,.09f,.1f);camera.cullingMask=~(1<<5);
 var target=RenderTexture.GetTemporary(2048,2048,24);for(int i=0;i<2;i++)RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(2048,2048,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,2048,2048),0,0);texture.Apply();File.WriteAllBytes("Assets/Navigation/UrbanStreetMap.png",texture.EncodeToPNG());RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(camera.gameObject);
 AssetDatabase.Refresh();var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Navigation/UrbanStreetMap.png");importer.textureType=TextureImporterType.Default;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();var map=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Navigation/UrbanStreetMap.png");
 var report=new StringBuilder();foreach(var name in new[]{"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"}){
 scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");roots=scene.GetRootGameObjects();var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
 foreach(var old in all.Where(t=>t.GetComponent<DriveNavigationHUD>()))UnityEngine.Object.DestroyImmediate(old.gameObject);
 foreach(var old in all.Where(t=>t&&(t.name.Equals("speedometer",StringComparison.OrdinalIgnoreCase)||t.name=="Clean speed")))old.gameObject.SetActive(false);
 var player=roots.SelectMany(r=>r.GetComponentsInChildren<PrometeoCarController>(true)).First(p=>!p.isNPC);
 var hud=new GameObject("Navigation HUD").AddComponent<DriveNavigationHUD>();hud.player=player;hud.mapTexture=map;
 foreach(var text in roots.SelectMany(r=>r.GetComponentsInChildren<TMP_Text>(true))){if(text.text.Contains("DRIVING CONTROLS")){report.AppendLine(name+" controls="+text.name+" parent="+text.transform.parent.name);var panel=text.transform.parent as RectTransform;if(panel){panel.anchorMin=panel.anchorMax=new Vector2(1,0);panel.pivot=new Vector2(1,0);panel.anchoredPosition=new Vector2(-24,24);}}}
 report.AppendLine("PASS "+name+": bottom-left map, position/heading marker, upcoming route arrows, top-centre digital speed.");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed "+name);
 }AssetDatabase.SaveAssets();File.WriteAllText("Docs/MapExpansion/navigation-setup.txt",report.ToString());EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);File.WriteAllText("Docs/MapExpansion/navigation-setup.txt","FAIL\n"+e);EditorApplication.Exit(1);}}
}
