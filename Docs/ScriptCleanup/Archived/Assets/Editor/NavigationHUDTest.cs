using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
[InitializeOnLoad] public static class NavigationHUDTest {
 static readonly string[] scenes={"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"};static int index,stage;static double after;static StringBuilder log=new StringBuilder();
 static NavigationHUDTest(){EditorApplication.update+=Tick;}
 public static void Run(){SessionState.SetBool("NavigationHUDTest",true);EditorApplication.isPlaying=true;}
 static void Need(bool ok,string message){if(!ok)throw new Exception(scenes[index]+": "+message);}
 static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
 static void Tick(){if(!SessionState.GetBool("NavigationHUDTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 if(stage==0){EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/"+scenes[index]+".unity",new LoadSceneParameters(LoadSceneMode.Single));after=EditorApplication.timeSinceStartup+3;stage=1;return;}if(EditorApplication.timeSinceStartup<after)return;
 var course=All<ModuleCourse>().FirstOrDefault();if(!course||typeof(ModuleCourse).GetField("routes",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(course)==null)return;
 foreach(var l in All<UrbanLesson>())l.gameObject.SetActive(false);foreach(var l in All<DrivingLesson>())l.gameObject.SetActive(false);foreach(var l in All<TutorialTrigger>())l.gameObject.SetActive(false);for(int i=0;TutorialManager.Instance&&TutorialManager.Instance.IsOpen&&i<100;i++)TutorialManager.Instance.CloseTutorial();Time.timeScale=1;
 var hud=All<DriveNavigationHUD>().Single();Need(hud.mapTexture&&hud.MapImage.texture,"Map texture not assigned");Need(hud.MapPanel.anchorMin==Vector2.zero,"Map is not bottom left");Need(hud.SpeedPanel.anchorMin==new Vector2(.5f,1),"Speed is not top centre");
 var player=hud.player;player.enabled=false;player.GetComponent<Rigidbody>().isKinematic=true;foreach(var c in player.GetComponentsInChildren<Collider>())c.enabled=false;
 var manager=RouteManager.Instance;manager.SelectRoute(0);player.transform.position=new Vector3(manager.routeMarkers[0].transform.position.x,1,manager.routeMarkers[0].transform.position.z);player.transform.rotation=Quaternion.Euler(0,45,0);player.carSpeed=36;for(int i=0;i<100;i++)hud.Refresh();Canvas.ForceUpdateCanvases();Need(hud.VisibleRouteArrows>0,"No upcoming route arrows");Need(Vector2.Distance(hud.PlayerMarker.anchoredPosition,hud.WorldToMap(player.transform.position))<.01f,"Player marker lost position");Need(Mathf.Abs(Mathf.DeltaAngle(hud.PlayerMarker.localEulerAngles.z,-45))<.01f,"Player heading incorrect");Need(hud.SpeedText.text=="36","Speed display not reading player km/h: "+hud.SpeedText.text);
 var before=hud.MapImage.uvRect;player.transform.position+=Vector3.right*15;hud.Refresh();Need(hud.MapImage.uvRect!=before,"Map does not track movement");
 manager.SelectRoute(1);player.transform.position=new Vector3(manager.routeMarkers[0].transform.position.x,1,manager.routeMarkers[0].transform.position.z);hud.Refresh();Canvas.ForceUpdateCanvases();Need(hud.VisibleRouteArrows>0,"Route B arrows missing");
 var pause=All<PauseManager>().First();pause.PauseGame();hud.Refresh();Need(!hud.HudCanvas.enabled,"Map obscures pause menu");pause.ResumeGame();hud.Refresh();Need(hud.HudCanvas.enabled&&Time.timeScale==1,"Map did not return after Resume");
 Need(All<MockDataInjector>().All(i=>!i.injectFakeData),"Fake adaptive scores remain enabled");
 File.AppendAllText("Docs/MapExpansion/hud-font-check.txt",scenes[index]+": speed characters="+hud.SpeedText.textInfo.characterCount+", vertices="+hud.SpeedText.mesh.vertexCount+", font="+hud.SpeedText.font.name+", shader="+hud.SpeedText.fontSharedMaterial.shader.name+", atlas="+hud.SpeedText.fontSharedMaterial.mainTexture+"\n");
 if(index==0||index==3){Capture("Docs/MapExpansion/Previews/navigation-"+scenes[index]+".png",1280,720);}
 log.AppendLine("PASS "+scenes[index]+": map bottom left; speed top centre reads 36 km/h; player position/heading and map follow movement; Route A/B arrows visible; pause/resume hides/restores HUD; fake score injection disabled.");
 index++;stage=0;if(index>=scenes.Length)Finish(true);
 }catch(Exception e){log.AppendLine(e.ToString());Finish(false);}}
 static void Capture(string path,int width,int height){var camera=Camera.main;var target=RenderTexture.GetTemporary(width,height,24);camera.targetTexture=target;camera.nearClipPlane=.1f;camera.cullingMask=1<<5;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.1f,.13f,.17f);foreach(var c in All<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay)){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1f;}foreach(var text in All<TMP_Text>().Where(t=>t.gameObject.activeInHierarchy))text.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();for(int i=0;i<2;i++)RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(texture);}
 static void Finish(bool pass){File.WriteAllText("Docs/MapExpansion/navigation-test.txt",(pass?"PASS\n":"FAIL\n")+log);SessionState.SetBool("NavigationHUDTest",false);Time.timeScale=1;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(pass?0:1);}
}
