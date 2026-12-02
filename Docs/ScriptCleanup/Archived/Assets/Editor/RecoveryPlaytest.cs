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

[InitializeOnLoad] public static class RecoveryPlaytest
{
    static readonly string[] paths={"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"};
    static int index,stage,round;static double after;static StringBuilder report=new StringBuilder();
    static RecoveryPlaytest(){EditorApplication.update+=Tick;}
    static void Require(bool pass,string message){if(!pass)throw new Exception(paths[index]+": "+message);}
    public static void Run(){SessionState.SetBool("RecoveryTest",true);EditorApplication.isPlaying=true;}
    static void CloseLessons()
    {
        foreach(var lesson in UnityEngine.Object.FindObjectsByType<UrbanLesson>(FindObjectsSortMode.None))lesson.gameObject.SetActive(false);
        foreach(var lesson in UnityEngine.Object.FindObjectsByType<DrivingLesson>(FindObjectsSortMode.None))lesson.gameObject.SetActive(false);
        foreach(var trigger in UnityEngine.Object.FindObjectsByType<TutorialTrigger>(FindObjectsSortMode.None))trigger.gameObject.SetActive(false);
        var manager=TutorialManager.Instance;for(int i=0;manager&&manager.IsOpen&&i<100;i++)manager.CloseTutorial();Time.timeScale=1;
    }
    static void Tick()
    {
        if(!SessionState.GetBool("RecoveryTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(stage==0){Application.runInBackground=true;EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/"+paths[index]+".unity",new LoadSceneParameters(LoadSceneMode.Single));after=EditorApplication.timeSinceStartup+3;stage=1;return;}
            if(EditorApplication.timeSinceStartup<after)return;
            if(stage==1)
            {
                var course=UnityEngine.Object.FindFirstObjectByType<ModuleCourse>();
                if(!course||typeof(ModuleCourse).GetField("routes",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(course)==null)return;
                CloseLessons();var roots=SceneManager.GetActiveScene().GetRootGameObjects();var transforms=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Require(transforms.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,"Missing component");
                var player=UnityEngine.Object.FindObjectsByType<PrometeoCarController>(FindObjectsSortMode.None).First(c=>!c.isNPC);
                Require(player.enabled&&player.GetComponent<Rigidbody>()&&!player.GetComponent<Rigidbody>().isKinematic,"Player driving not restored");
                // Hold world motion while deliberately injecting UI/assessment
                // events; these checks are independent of road impact physics.
                player.enabled=false;player.GetComponent<Rigidbody>().isKinematic=true;
                foreach(var collider in player.GetComponentsInChildren<Collider>())collider.enabled=false;
                foreach(var actor in UnityEngine.Object.FindObjectsByType<RoadTrafficDriver>(FindObjectsSortMode.None))actor.enabled=false;
                var arrows=transforms.Select(t=>t.GetComponent<GroundRouteArrow>()).Where(a=>a).ToArray();Require(arrows.Length>=90,"Route/checkpoint recovery incomplete");
                foreach(var arrow in arrows){var mesh=arrow.transform.Find("Ground direction arrow").GetComponent<MeshFilter>();Require(mesh&&mesh.sharedMesh,"Arrow mesh missing");Require(Mathf.Abs(mesh.transform.position.y-arrow.surfaceHeight)<.001f,"Floating arrow");}
                int wheels=0;
                foreach(var npc in UnityEngine.Object.FindObjectsByType<RoadTrafficDriver>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {
                    npc.InitializeWheelVisuals();var renderers=npc.GetComponentsInChildren<MeshFilter>(true).Where(r=>r.name.ToLowerInvariant().StartsWith("wheel")||r.name.ToLowerInvariant().Contains("_wheel_")).ToArray();
                    var centres=renderers.Select(r=>r.transform.TransformPoint(r.sharedMesh.bounds.center)).ToArray();npc.SpinWheelVisuals(3);
                    for(int i=0;i<renderers.Length;i++){Require(Vector3.Distance(centres[i],renderers[i].transform.TransformPoint(renderers[i].sharedMesh.bounds.center))<.005f,"Wheel orbits its car");wheels++;}
                }
                Require(UnityEngine.Object.FindObjectsByType<TrafficLightVisuals>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==6,"Signal recovery incomplete");
                Require(UnityEngine.Object.FindObjectsByType<DriverMirror>(FindObjectsSortMode.None).Length==3,"Three player mirrors missing");
                report.AppendLine("PASS "+paths[index]+": player controls enabled; "+arrows.Length+" flat checkpoint arrows; "+wheels+" wheel centres unchanged by rotation; signals and 3 mirrors recovered; no missing components.");
                RuleBasedAI.Instance.ReportVehicleCollision(25);Require(ViolationFeedback.Instance.Count==1,"Collision counted more than once");Require(Time.timeScale==0,"Crash feedback did not pause recovery");ViolationFeedback.Instance.Continue();Require(Time.timeScale==1,"Continue did not resume");round=0;stage=2;
            }
            if(stage==2)
            {
                CloseLessons();
                ViolationFeedback.Instance.Present(round,"Test warning",(ViolationFeedback.Severity)round,false);after=EditorApplication.timeSinceStartup+2.3;stage=3;return;
            }
            if(stage==3)
            {
                if(ViolationFeedback.Instance.CompletedBlinks<3&&EditorApplication.timeSinceStartup<after+4)return;
                Require(ViolationFeedback.Instance.CompletedBlinks==3,"Warning did not blink exactly three times");round++;
                if(round<3){stage=2;return;}
                var feedback=ViolationFeedback.Instance;
                feedback.Present(0,"Test final violation",ViolationFeedback.Severity.Moderate,false);
                if(RuleBasedAI.Instance.module==DrivingModule.Tutorial){Require(!feedback.LevelFailed&&Time.timeScale==1,"Tutorial should remain guided practice; failed="+feedback.LevelFailed+", time="+Time.timeScale+", holding="+feedback.BlocksGameplay+", count="+feedback.Count+", lesson="+(TutorialManager.Instance&&TutorialManager.Instance.IsOpen));}
                else
                {
                    Require(feedback.Count==5&&feedback.LevelFailed&&Time.timeScale==0,"Five violations did not end attempt");feedback.Continue();Require(Time.timeScale==0,"Continue bypassed violation limit");int count=feedback.Count;feedback.Present(0,"Duplicate",ViolationFeedback.Severity.Minor,false);Require(feedback.Count==count,"Failed attempt accepted more penalties");RuleBasedAI.Instance.ShowResults();Require(!RuleBasedAI.Instance.ResultsShown,"Failed attempt was saved as a completed level");
                }
                report.AppendLine("PASS "+paths[index]+": collision counted once; Continue resumes; yellow/orange/red each blink exactly 3 times; "+(feedback.LevelFailed?"5-violation restart lock enforced":"tutorial guided practice retained")+".");
                File.WriteAllText("../recovery-playtest.txt","Working\n"+report);
                if(index==1){after=EditorApplication.timeSinceStartup+.2;stage=4;return;}
                index++;stage=0;if(index==paths.Length){Finish("PASS\n"+report);return;}
            }
            if(stage==4)
            {
                Canvas.ForceUpdateCanvases();var symbol=ViolationFeedback.Instance.GetComponentInChildren<ViolationSymbol>();Require(symbol&&symbol.GetComponent<CanvasRenderer>(),"Warning icon renderer missing");var mesh=symbol.canvasRenderer.GetMesh();Require(mesh&&mesh.vertexCount>0,"Warning symbol has no visible geometry");
                Capture("../Previews/violation-warning.png");
                foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
                var arrow=UnityEngine.Object.FindObjectsByType<GroundRouteArrow>(FindObjectsSortMode.None).First();var camera=Camera.main;var position=arrow.transform.Find("Ground direction arrow").position;camera.transform.position=position+new Vector3(0,12,-8);camera.transform.LookAt(position);camera.useOcclusionCulling=false;
                Capture("../Previews/ground-arrow.png");index++;stage=0;
            }
        }
        catch(Exception e){Finish("FAIL\n"+report+e);}
    }
    static void Capture(string path)
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var camera=Camera.main;if(!camera)return;var target=RenderTexture.GetTemporary(1280,720,24);var oldTarget=camera.targetTexture;camera.targetTexture=target;var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);foreach(var c in canvases)if(c.renderMode==RenderMode.ScreenSpaceOverlay){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}
        Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);RenderTexture.active=previous;camera.targetTexture=oldTarget;RenderTexture.ReleaseTemporary(target);
    }
    static void Finish(string result){File.WriteAllText("../recovery-playtest.txt",result);SessionState.SetBool("RecoveryTest",false);Time.timeScale=1;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(result.StartsWith("PASS")?0:1);}
}

