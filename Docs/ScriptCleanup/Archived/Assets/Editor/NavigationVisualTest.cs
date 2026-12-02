using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad] public static class NavigationVisualTest {
 static int stage;static double after;static NavigationVisualTest(){EditorApplication.update+=Tick;}
 public static void Run(){SessionState.SetBool("NavigationVisual",true);EditorApplication.isPlaying=true;}
 static void Tick(){if(!SessionState.GetBool("NavigationVisual",false)||!EditorApplication.isPlaying)return;try{
 if(stage==0){EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TutorialModule.unity",new LoadSceneParameters(LoadSceneMode.Single));after=EditorApplication.timeSinceStartup+4;stage=1;return;}if(EditorApplication.timeSinceStartup<after)return;
 if(stage==1){foreach(var l in UnityEngine.Object.FindObjectsByType<DrivingLesson>(FindObjectsInactive.Include))l.gameObject.SetActive(false);foreach(var l in UnityEngine.Object.FindObjectsByType<UrbanLesson>(FindObjectsInactive.Include))l.gameObject.SetActive(false);for(int i=0;TutorialManager.Instance&&TutorialManager.Instance.IsOpen&&i<100;i++)TutorialManager.Instance.CloseTutorial();Time.timeScale=1;var hud=UnityEngine.Object.FindAnyObjectByType<DriveNavigationHUD>();hud.player.enabled=false;hud.player.GetComponent<Rigidbody>().isKinematic=true;hud.player.carSpeed=25;hud.Refresh();after=EditorApplication.timeSinceStartup+1;stage=2;return;}
 if(stage==2){ScreenCapture.CaptureScreenshot("Docs/MapExpansion/Previews/live-navigation.png");after=EditorApplication.timeSinceStartup+3;stage=3;return;}
 if(stage==3){File.WriteAllText("Docs/MapExpansion/live-capture.txt","Screen capture exists="+File.Exists("Docs/MapExpansion/Previews/live-navigation.png"));SessionState.SetBool("NavigationVisual",false);EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(0);}
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool("NavigationVisual",false);EditorApplication.Exit(1);}}
}
