using System.Linq;
using UnityEngine;
public class RightLaneGuard : MonoBehaviour {
 public float correctionSeconds=3;
 // Retained for serialized compatibility; the route guide is no longer a lane boundary.
 [HideInInspector] public float laneTolerance=1.25f;
 public float centreLineTolerance=.35f;
 public int Penalties{get;private set;}
 public float LateralError{get;private set;}
 public float SignedRoadOffset{get;private set;}
 public float RoadWidth{get;private set;}
 public bool Turning{get;private set;}
 PrometeoCarController player;RouteManager manager;UniformRoutePath path;Collider[] roads;
 int route=-1;float grace=8,bad,good;bool warned,latched;Vector3 previousPosition;
 Vector3 probeNear,probeTangent,probeCentre;float probeWidth;bool hasProbe,probeValid;
 void Start(){player=FindObjectsByType<PrometeoCarController>().FirstOrDefault(c=>!c.isNPC&&c.GetComponent<PedestrianCollisionSafety>());manager=RouteManager.Instance;roads=FindObjectsByType<Collider>().Where(c=>RoadSurfaceRegistry.IsRoad(c)&&!c.name.ToLowerInvariant().Contains("bay")).ToArray();if(player)previousPosition=player.transform.position;}
 void Update(){Tick(Time.deltaTime);}
 bool OnRoad(Vector3 p){if(roads==null)return false;var ray=new Ray(new Vector3(p.x,4,p.z),Vector3.down);foreach(var c in roads){if(!c||!c.enabled||!c.gameObject.activeInHierarchy)continue;var b=c.bounds;if(p.x<b.min.x||p.x>b.max.x||p.z<b.min.z||p.z>b.max.z)continue;if(c.Raycast(ray,out var hit,8)&&hit.normal.y>.8f&&hit.point.y<.19f)return true;}return false;}
 float Edge(Vector3 p,Vector3 side){float last=0;for(float d=.5f;d<=19;d+=.5f){if(OnRoad(p+side*d)){last=d;continue;}float low=last,high=d;for(int i=0;i<5;i++){float mid=(low+high)*.5f;if(OnRoad(p+side*mid))low=mid;else high=mid;}return low;}return float.NaN;}
 public bool TryRoadSection(Vector3 p,Vector3 forward,out Vector3 centre,out float width){centre=p;width=0;forward.y=0;if(forward.sqrMagnitude<.1f||!OnRoad(p))return false;var side=Vector3.Cross(Vector3.up,forward.normalized);float left=Edge(p,-side),right=Edge(p,side);width=left+right;if(float.IsNaN(width)||width<5||width>18)return false;centre=p+side*(right-left)*.5f;return true;}
 public void Tick(float dt){if(!player||!manager||dt<=0||Time.timeScale<=0||SceneTransition.IsLoading||TutorialManager.Instance&&TutorialManager.Instance.IsOpen||RuleBasedAI.Instance&&RuleBasedAI.Instance.ResultsShown||ViolationFeedback.Instance&&ViolationFeedback.Instance.BlocksGameplay)return;if(TutorialRouteFlow.Instance&&!TutorialRouteFlow.Instance.LaneIntroRead)return;
 int selected=(int)manager.selectedRoute;if(selected<0||selected>=manager.availableRoutes.Count)return;if(selected!=route){route=selected;path=manager.availableRoutes[selected].GetComponent<UniformRoutePath>();ResetEpisode();grace=5;}if(!path||path.roadControlPoints==null||path.roadControlPoints.Length<2)return;
 if(Vector3.Distance(previousPosition,player.transform.position)>12){ResetEpisode();grace=3;}previousPosition=player.transform.position;if(grace>0){grace-=dt;return;}
 float progress=Mathf.Max(0,manager.CurrentCheckpoint-1)*path.intervalMetres;float best=float.MaxValue,arc=0,nearestArc=0;Vector3 near=Vector3.zero,tangent=Vector3.forward;
 for(int i=1;i<path.roadControlPoints.Length;i++){var a=path.roadControlPoints[i-1];var d=path.roadControlPoints[i]-a;d.y=0;float length=d.magnitude;if(length<.001f)continue;if(arc+length>=progress-35&&arc<=progress+70){float t=Mathf.Clamp01(Vector3.Dot(player.transform.position-a,d)/d.sqrMagnitude);var q=a+d*t;float distance=new Vector2(player.transform.position.x-q.x,player.transform.position.z-q.z).sqrMagnitude;float score=distance+Mathf.Pow(Mathf.Max(0,Mathf.Abs(arc+t*length-progress)-20)*.08f,2);if(score<best){best=score;near=q;tangent=d.normalized;nearestArc=arc+t*length;}}arc+=length;}
 if(best==float.MaxValue){bad=0;return;}var before=FlatRouteRibbon.At(path.roadControlPoints,Mathf.Max(0,nearestArc-9));var after=FlatRouteRibbon.At(path.roadControlPoints,nearestArc+9);var back=near-before;var ahead=after-near;back.y=ahead.y=0;Turning=back.sqrMagnitude>.1f&&ahead.sqrMagnitude>.1f&&Vector3.Angle(back,ahead)>18;
 if(Turning){bad=good=0;return;}LateralError=Mathf.Abs(Vector3.Dot(player.transform.position-near,Vector3.Cross(Vector3.up,tangent)));
 // Cross-sections come from asphalt, not the navigation line. Junctions and uncertain geometry are exempt.
 var roadPoint=new Vector3(player.transform.position.x,near.y,player.transform.position.z);
 if(!hasProbe||new Vector2(roadPoint.x-probeNear.x,roadPoint.z-probeNear.z).sqrMagnitude>1||Vector3.Dot(tangent,probeTangent)<.998f){
  hasProbe=true;probeNear=roadPoint;probeTangent=tangent;
  probeValid=TryRoadSection(roadPoint,tangent,out probeCentre,out probeWidth)&&TryRoadSection(roadPoint-tangent*4,tangent,out var previousCentre,out var previousWidth)&&TryRoadSection(roadPoint+tangent*4,tangent,out var nextCentre,out var nextWidth)&&Mathf.Abs(probeWidth-previousWidth)<=2.5f&&Mathf.Abs(probeWidth-nextWidth)<=2.5f;
 }
 if(!probeValid){bad=good=0;return;}
 RoadWidth=probeWidth;SignedRoadOffset=Vector3.Dot(player.transform.position-probeCentre,Vector3.Cross(Vector3.up,tangent));var body=player.GetComponent<Rigidbody>();float speed=body?body.linearVelocity.magnitude*3.6f:Mathf.Abs(player.carSpeed);float travel=body&&speed>=8?Vector3.Dot(body.linearVelocity.normalized,tangent):Vector3.Dot(player.transform.forward,tangent);
 if(speed>=8&&Mathf.Abs(travel)<.55f){bad=0;return;}
 // A two-way road permits legal travel in both directions. Use the actual travel direction,
 // so missed route markers never turn lawful driving into a lane violation.
 float laneOffset=SignedRoadOffset*(travel<0?-1:1);
 bool outside=laneOffset < -centreLineTolerance||Mathf.Abs(SignedRoadOffset)>probeWidth*.5f+.4f;
 bool wrongWay=travel<-.6f&&laneOffset < -centreLineTolerance;
 if(!outside){bad=0;good+=dt;if(good>=1.5f){latched=false;warned=false;}return;}if(speed<8){bad=0;return;}good=0;bad+=dt;if(!warned&&bad>=.8f){warned=true;var feedback=FindAnyObjectByType<ViolationUI>();if(feedback)feedback.ShowMessage(wrongWay?"Wrong way. Turn around safely.":"Keep to the right side of the road.",Color.yellow);}if(!latched&&bad>=correctionSeconds){latched=true;Penalties++;if(RuleBasedAI.Instance)RuleBasedAI.Instance.RecordLaneViolation(wrongWay);}
 }
 void ResetEpisode(){hasProbe=false;bad=good=0;warned=latched=false;}
}
