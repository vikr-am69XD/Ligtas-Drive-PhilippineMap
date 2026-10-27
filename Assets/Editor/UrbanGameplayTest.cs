using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad] public static class UrbanGameplayTest {
 static int stage;static double after;static StringBuilder log=new StringBuilder();
 static UrbanGameplayTest(){EditorApplication.update+=Tick;}
 static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
 public static void Run(){SessionState.SetBool("UrbanGameplayTest",true);EditorApplication.isPlaying=true;}
 static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
 static void Send(Component c,string method,object arg=null){c.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,arg==null?null:new[]{arg});}
 static void Tick(){if(!SessionState.GetBool("UrbanGameplayTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 if(stage==0){EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TutorialModule.unity",new LoadSceneParameters(LoadSceneMode.Single));after=EditorApplication.timeSinceStartup+3;stage=1;return;}
 if(EditorApplication.timeSinceStartup<after)return;
 if(stage==1){var course=All<ModuleCourse>().FirstOrDefault();if(!course||typeof(ModuleCourse).GetField("routes",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(course)==null)return;
 foreach(var l in All<UrbanLesson>())l.gameObject.SetActive(false);foreach(var l in All<DrivingLesson>())l.gameObject.SetActive(false);foreach(var l in All<TutorialTrigger>())l.gameObject.SetActive(false);
 for(int i=0;TutorialManager.Instance&&TutorialManager.Instance.IsOpen&&i<100;i++)TutorialManager.Instance.CloseTutorial();Time.timeScale=1;
 var player=All<PrometeoCarController>().First(c=>!c.isNPC);player.enabled=false;var body=player.GetComponent<Rigidbody>();body.isKinematic=false;body.useGravity=false;body.constraints=RigidbodyConstraints.FreezeRotation;var contact=player.GetComponentsInChildren<Collider>().First(c=>!(c is WheelCollider));foreach(var c in player.GetComponentsInChildren<Collider>())c.enabled=false;
 foreach(var d in All<RoadTrafficDriver>())d.gameObject.SetActive(false);foreach(var w in All<SidewalkPedestrian>())w.gameObject.SetActive(false);
 var encounters=All<RouteBYieldEncounter>();foreach(var e in encounters)e.gameObject.SetActive(false);
 int events=0;bool result=false;RuleBasedAI.Instance.AttemptRecorded+=(s,p)=>{events++;result=p;};
 var stop=All<StopSignZone>().First(s=>s.name=="Barangay corner stop");stop.gameObject.SetActive(true);player.carSpeed=0;Send(stop,"OnTriggerEnter",contact);Set(stop,"stoppedCorrectly",true);Send(stop,"OnTriggerExit",contact);Need(events==1&&result,"New stop sign did not award compliance");Send(stop,"OnTriggerExit",contact);Need(events==1,"Stop sign duplicated an award");stop.gameObject.SetActive(false);
 var turn=All<UrbanTurnAssessment>().First(t=>t.left);turn.gameObject.SetActive(true);body.linearVelocity=turn.approach;var signal=UnityEngine.Object.FindFirstObjectByType<TurnSignalController>();Need(signal,"Player indicator missing");signal.leftOn=true;signal.rightOn=false;Send(turn,"OnTriggerEnter",contact);Need(events==2&&result,"Correct left indicator not recognised; events="+events+", result="+result+", velocity="+body.linearVelocity+", approach="+turn.approach);Send(turn,"OnTriggerEnter",contact);Need(events==2,"Indicator award duplicated");turn.gameObject.SetActive(false);
 var limit=All<SchoolZone>().First(s=>s.name=="Barangay residential 30");limit.gameObject.SetActive(true);Need(limit.speedLimit==30,"Residential limit lost");Send(limit,"OnTriggerEnter",contact);Set(limit,"totalTimeInZone",10f);Set(limit,"timeUnderLimit",10f);Send(limit,"OnTriggerExit",contact);Need(events==3&&result,"Residential speed compliance not recorded");limit.gameObject.SetActive(false);
 log.AppendLine("PASS: new stop, 30 km/h residential speed and left-indicator assessment award one correct attempt each.");
 var oldMode=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
 foreach(var e in encounters.Where(e=>e.transform.parent&&e.transform.parent.name=="Urban Assessments")){
 e.gameObject.SetActive(true);body.position=e.transform.position+Vector3.up;body.transform.position=body.position;body.linearVelocity=e.activationDirection;Physics.SyncTransforms();
 var dummy=new GameObject("NPC activation test",typeof(PrometeoCarController),typeof(BoxCollider));var npc=dummy.GetComponent<PrometeoCarController>();npc.isNPC=true;npc.enabled=false;Send(e,"OnTriggerEnter",dummy.GetComponent<Collider>());Need(!e.Triggered,"NPC activated "+e.name);UnityEngine.Object.Destroy(dummy);
 Send(e,"OnTriggerEnter",contact);Need(e.Triggered,"Player could not activate "+e.name);body.linearVelocity=Vector3.zero;player.carSpeed=0;
 int steps=0;while(!e.TrafficCleared&&steps++<3000){Send(e,"FixedUpdate");Physics.Simulate(Time.fixedDeltaTime);}
 Need(e.TrafficCleared,e.name+" traffic failed to clear after 60 simulated seconds");Need(!e.priorityCars.Any(c=>c.gameObject.activeSelf),e.name+" cleared before last actor exited");
 int before=events;body.position=e.decisionLine+e.activationDirection+Vector3.up;body.transform.position=body.position;Send(e,"FixedUpdate");Need(e.HasScored&&e.Passed&&events==before+1,e.name+" did not pass after waiting");Send(e,"FixedUpdate");Need(events==before+1,e.name+" duplicated score");log.AppendLine("PASS: "+e.name+" rejects NPC triggers, clears all actors and awards one compliant yield.");e.gameObject.SetActive(false);
 }
 Physics.simulationMode=oldMode;
 var director=All<DynamicDirector>().FirstOrDefault();if(!director){EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/AdaptiveModule.unity",new LoadSceneParameters(LoadSceneMode.Single));stage=2;after=EditorApplication.timeSinceStartup+3;return;}
 }
 if(stage==2){var d=All<DynamicDirector>().FirstOrDefault();if(!d||!d.IsReady)return;d.FocusSkills.Clear();d.FocusSkills.Add(DrivingSkill.StopSign);d.ApplyScenarioFilter();Need(All<UrbanTurnAssessment>().All(t=>!t.gameObject.activeInHierarchy),"Adaptive stop focus includes turn checks");Need(All<RouteBYieldEncounter>().All(t=>!t.gameObject.activeInHierarchy),"Adaptive stop focus includes actor scenarios");Need(All<SchoolZone>().All(t=>!t.gameObject.activeInHierarchy),"Adaptive stop focus includes speed checks");Need(All<StopSignZone>().Any(t=>t.gameObject.activeInHierarchy),"Adaptive stop focus has no stop scenarios");log.AppendLine("PASS: adaptive stop-only focus hides speed, turn, pedestrian and vehicle-yield assessment objects.");Finish(true);}
 }catch(Exception e){log.AppendLine(e.ToString());Finish(false);}}
 static void Finish(bool pass){Directory.CreateDirectory("Docs/MapExpansion");File.WriteAllText("Docs/MapExpansion/gameplay-test.txt",(pass?"PASS\n":"FAIL\n")+log);SessionState.SetBool("UrbanGameplayTest",false);Time.timeScale=1;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(pass?0:1);}
}
