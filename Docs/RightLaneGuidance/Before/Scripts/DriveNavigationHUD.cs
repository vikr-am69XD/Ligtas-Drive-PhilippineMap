using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Uses one baked street texture. No additional runtime camera or render pass.
public class DriveNavigationHUD : MonoBehaviour {
 public Texture2D mapTexture;
 public Vector2 mapMinimum=new Vector2(-350,-357),mapMaximum=new Vector2(160,153);
 public float visibleMetres=145;
 public PrometeoCarController player;
 public Canvas HudCanvas {get;private set;}
 public RectTransform MapPanel {get;private set;}
 public RectTransform SpeedPanel {get;private set;}
 public RawImage MapImage {get;private set;}
 public Vector2 MapCentre {get;private set;}
 public RectTransform PlayerMarker {get;private set;}
 public TextMeshProUGUI SpeedText {get;private set;}
 public int VisibleRouteArrows {get;internal set;}
 TextMeshProUGUI routeLabel;NavigationRouteGraphic route;PauseManager pause;float speed;
 public Vector2 WorldToMap(Vector3 position)=>new Vector2((position.x-MapCentre.x)/visibleMetres*232,(position.z-MapCentre.y)/visibleMetres*232);
 void Awake(){
 gameObject.layer=5;
 if(!player)player=FindObjectsByType<PrometeoCarController>().FirstOrDefault(c=>!c.isNPC);
 pause=FindFirstObjectByType<PauseManager>();
 var course=FindAnyObjectByType<ModuleCourse>();
 if(course&&course.objectiveText){var panel=course.objectiveText.rectTransform.parent as RectTransform;if(panel){panel.anchorMin=panel.anchorMax=Vector2.one;panel.pivot=Vector2.one;panel.anchoredPosition=new Vector2(-24,-24);panel.sizeDelta=new Vector2(600,114);var label=course.objectiveText;label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(18,12);label.rectTransform.offsetMax=new Vector2(-18,-12);label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=22;label.textWrappingMode=TextWrappingModes.Normal;}}

 HudCanvas=gameObject.AddComponent<Canvas>();HudCanvas.renderMode=RenderMode.ScreenSpaceOverlay;HudCanvas.sortingOrder=500;
 var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
 MapPanel=DriveUITheme.Rect("Minimap - bottom left",transform,new Vector2(256,292),Vector2.zero);MapPanel.anchorMin=MapPanel.anchorMax=Vector2.zero;MapPanel.pivot=Vector2.zero;MapPanel.anchoredPosition=new Vector2(24,24);DriveUITheme.Surface(MapPanel,DriveUITheme.Panel);
 var title=DriveUITheme.Label("Map heading",MapPanel,"ROUTE",16,new Vector2(208,26),new Vector2(-4,125),true);title.color=DriveUITheme.Muted;
 var north=DriveUITheme.Label("North",MapPanel,"N",16,new Vector2(20,26),new Vector2(108,125),true);north.color=DriveUITheme.Accent;
 var image=DriveUITheme.Rect("Streets",MapPanel,new Vector2(232,232),new Vector2(0,-1));MapImage=image.gameObject.AddComponent<RawImage>();MapImage.texture=mapTexture;MapImage.raycastTarget=false;image.gameObject.AddComponent<RectMask2D>();
 var routeRect=DriveUITheme.Rect("Upcoming road arrows",image,new Vector2(232,232),Vector2.zero);route=routeRect.gameObject.AddComponent<NavigationRouteGraphic>();route.hud=this;route.raycastTarget=false;
 PlayerMarker=DriveUITheme.Rect("Player position and heading",image,new Vector2(24,28),Vector2.zero);var marker=PlayerMarker.gameObject.AddComponent<NavigationPlayerGraphic>();marker.raycastTarget=false;
 routeLabel=DriveUITheme.Label("Route progress",MapPanel,"Follow the arrows",15,new Vector2(232,24),new Vector2(0,-130));routeLabel.alignment=TextAlignmentOptions.Center;
 SpeedPanel=DriveUITheme.Rect("Speedometer - top centre",transform,new Vector2(158,82),Vector2.zero);SpeedPanel.anchorMin=SpeedPanel.anchorMax=new Vector2(.5f,1);SpeedPanel.pivot=new Vector2(.5f,1);SpeedPanel.anchoredPosition=new Vector2(0,-16);DriveUITheme.Surface(SpeedPanel,DriveUITheme.Panel);
 SpeedText=DriveUITheme.Label("Speed",SpeedPanel,"0",40,new Vector2(130,49),new Vector2(0,11),true);SpeedText.alignment=TextAlignmentOptions.Center;
 var unit=DriveUITheme.Label("Unit",SpeedPanel,"km/h",15,new Vector2(130,22),new Vector2(0,-23));unit.alignment=TextAlignmentOptions.Center;unit.color=DriveUITheme.Muted;
 }
 void LateUpdate(){Refresh();}
 public void Refresh(){
 if(!player)return;
 HudCanvas.enabled=!SceneTransition.IsLoading&&(!TutorialManager.Instance||!TutorialManager.Instance.IsOpen)&&(!pause||!pause.IsPaused)&&(!RuleBasedAI.Instance||!RuleBasedAI.Instance.ResultsShown);
 speed=Mathf.Lerp(speed,Mathf.Abs(player.carSpeed),1-Mathf.Exp(-12*Time.unscaledDeltaTime));SpeedText.text=Mathf.RoundToInt(speed).ToString();
 float half=visibleMetres*.5f;MapCentre=new Vector2(Mathf.Clamp(player.transform.position.x,mapMinimum.x+half,mapMaximum.x-half),Mathf.Clamp(player.transform.position.z,mapMinimum.y+half,mapMaximum.y-half));
 var range=mapMaximum-mapMinimum;MapImage.uvRect=new Rect((MapCentre.x-half-mapMinimum.x)/range.x,(MapCentre.y-half-mapMinimum.y)/range.y,visibleMetres/range.x,visibleMetres/range.y);
 PlayerMarker.anchoredPosition=WorldToMap(player.transform.position);PlayerMarker.localRotation=Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
 var manager=RouteManager.Instance;routeLabel.text=manager?"Route "+manager.selectedRoute+"  |  "+Mathf.Min(manager.CurrentCheckpoint+1,manager.routeMarkers.Count)+" / "+manager.routeMarkers.Count:"Follow the arrows";
 route.SetVerticesDirty();
 }
}

[RequireComponent(typeof(CanvasRenderer))]
public class NavigationPlayerGraphic : MaskableGraphic {
 protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var p=new[]{new Vector2(0,14),new Vector2(-11,-11),new Vector2(0,-6),new Vector2(11,-11)};foreach(var v in p)vh.AddVert(v,new Color(.01f,.025f,.04f),Vector2.zero);vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);foreach(var v in p)vh.AddVert(v*.73f,Color.white,Vector2.zero);vh.AddTriangle(4,5,6);vh.AddTriangle(4,6,7);}
}

[RequireComponent(typeof(CanvasRenderer))]
public class NavigationRouteGraphic : MaskableGraphic {
 public DriveNavigationHUD hud;
 void Line(VertexHelper vh,Vector2 a,Vector2 b,Color c,float width){if((b-a).sqrMagnitude<.001f)return;var n=new Vector2(-(b-a).y,(b-a).x).normalized*width;int k=vh.currentVertCount;vh.AddVert(a+n,c,Vector2.zero);vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k+2,k+1,k+3);}
 bool Clip(ref Vector2 a,ref Vector2 b){var d=b-a;float lo=0,hi=1;for(int i=0;i<4;i++){float p=i==0?-d.x:i==1?d.x:i==2?-d.y:d.y;float q=i==0?a.x+116:i==1?116-a.x:i==2?a.y+116:116-a.y;if(Mathf.Abs(p)<.0001f){if(q<0)return false;}else{float t=q/p;if(p<0)lo=Mathf.Max(lo,t);else hi=Mathf.Min(hi,t);if(lo>hi)return false;}}b=a+d*hi;a+=d*lo;return true;}
 protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(!hud)return;hud.VisibleRouteArrows=0;var manager=RouteManager.Instance;if(!manager||manager.routeMarkers.Count==0)return;
 var folder=manager.availableRoutes.FirstOrDefault(r=>r&&r.activeSelf);var path=folder?folder.GetComponent<UniformRoutePath>():null;
 if(path&&path.roadControlPoints!=null){float distance=0;float start=Mathf.Max(0,manager.CurrentCheckpoint*20-20),end=start+230;for(int i=1;i<path.roadControlPoints.Length;i++){var previous=path.roadControlPoints[i-1];var next=path.roadControlPoints[i];float length=Vector3.Distance(previous,next);if(distance+length>=start&&distance<=end){var a=hud.WorldToMap(previous);var b=hud.WorldToMap(next);if(Clip(ref a,ref b))Line(vh,a,b,new Color(.2f,.9f,.84f,.4f),1.5f);}distance+=length;}}
 for(int i=manager.CurrentCheckpoint;i<Mathf.Min(manager.routeMarkers.Count,manager.CurrentCheckpoint+16);i++){
 var marker=manager.routeMarkers[i];if(!marker)continue;var p=hud.WorldToMap(marker.transform.position);if(Mathf.Abs(p.x)>107||Mathf.Abs(p.y)>107)continue;var arrow=marker.GetComponent<GroundRouteArrow>();var heading=arrow?arrow.forward:Vector3.forward;var forward=new Vector2(heading.x,heading.z).normalized;if(forward.sqrMagnitude<.1f)forward=Vector2.up;var side=new Vector2(forward.y,-forward.x);var colour=i==manager.CurrentCheckpoint?new Color(1,.8f,.2f):new Color(.22f,.96f,.87f);
 Line(vh,p-forward*3-side*4,p+forward*3,colour,1.5f);Line(vh,p+forward*3,p-forward*3+side*4,colour,1.5f);hud.VisibleRouteArrows++;
 }
 }
}
