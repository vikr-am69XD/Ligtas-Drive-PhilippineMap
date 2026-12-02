using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One feedback event per failed assessment or collision. Scene reload starts a
// fresh attempt; completed assessment history remains owned by RuleBasedAI.
public class ViolationFeedback : MonoBehaviour
{
    public enum Severity { Minor, Moderate, Serious }
    public static ViolationFeedback Instance { get; private set; }
    public int violationLimit=5;
    public int Count { get; private set; }
    public int RiskPoints { get; private set; }
    public bool LevelFailed { get; private set; }
    public bool BlocksGameplay=>holding||LevelFailed;
    public int CompletedBlinks { get; private set; }
    Canvas canvas;RectTransform card;TextMeshProUGUI title,detail,counter;
    GameObject continueButton,restartButton,menuButton;
    ViolationBorder border;ViolationSymbol symbol;Coroutine pulse,hide;
    bool holding;float previousTimeScale;CursorLockMode previousCursor;bool previousVisible;
    bool Practice=>RuleBasedAI.Instance&&RuleBasedAI.Instance.module==DrivingModule.Tutorial;

    static ViolationFeedback Get()
    {
        if(!Instance)Instance=new GameObject("Violation feedback").AddComponent<ViolationFeedback>();
        return Instance;
    }
    public static void Report(DrivingSkill skill)
    {
        var severity=UrbanViolationPolicy.Classify(skill);
        string message=skill==DrivingSkill.StopSign?"Stop fully. Look both ways.":skill==DrivingSkill.TrafficLight?"Stop at the red light.":skill==DrivingSkill.Crosswalk?"Let people cross first.":skill==DrivingSkill.TrafficYield?"Let the other car pass.":skill==DrivingSkill.SchoolZone?"Slow down. Follow the posted limit.":"Use Q / E before turning.";
        Get().Present((int)skill,message,severity,false);
    }
    public static void ReportLane(bool wrongWay)=>Get().Present(7,wrongWay?"Wrong way. Return to the right lane safely.":"Keep to the right side of the road.",wrongWay?Severity.Serious:Severity.Moderate,false);
    public static void ReportCollision(int kind)=>Get().Present(kind==0?3:6,kind==0?"Person hit. Stop for people.":kind==1?"Car hit. Leave more space.":"Crash. Keep clear of obstacles.",Severity.Serious,true);
    void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;Build();}
    void OnDestroy(){if(Instance==this)Instance=null;}
    void Update(){if(holding&&!LevelFailed&&Input.GetKeyDown(KeyCode.Return))Continue();}
    void LateUpdate(){if(holding){Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}}
    RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 at)=>DriveUITheme.Rect(name,parent,size,at);
    GameObject Button(string name,Vector2 at,UnityEngine.Events.UnityAction action)
    {
        var rect=Rect(name,card,new Vector2(190,46),at);DriveUITheme.Surface(rect,DriveUITheme.Accent,true);var button=rect.gameObject.AddComponent<Button>();button.onClick.AddListener(action);
        var label=DriveUITheme.Label("Label",rect,name,20,new Vector2(180,40),Vector2.zero,true);label.alignment=TextAlignmentOptions.Center;label.color=DriveUITheme.Ink;return rect.gameObject;
    }
    void Build()
    {
        canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=9000;
        var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;gameObject.AddComponent<GraphicRaycaster>();
        var edge=Rect("Severity border",transform,Vector2.zero,Vector2.zero);edge.anchorMin=Vector2.zero;edge.anchorMax=Vector2.one;edge.offsetMin=edge.offsetMax=Vector2.zero;border=edge.gameObject.AddComponent<ViolationBorder>();border.raycastTarget=false;border.color=Color.clear;
        counter=DriveUITheme.Label("Mistake count",transform,"",22,new Vector2(480,40),Vector2.zero,true);counter.rectTransform.anchorMin=counter.rectTransform.anchorMax=new Vector2(.5f,1);counter.rectTransform.anchoredPosition=new Vector2(0,-150);counter.alignment=TextAlignmentOptions.Center;
        card=Rect("Violation card",transform,new Vector2(600,210),new Vector2(0,240));DriveUITheme.Surface(card,DriveUITheme.Panel);
        var icon=Rect("Road rule symbol",card,new Vector2(82,82),new Vector2(-230,20));symbol=icon.gameObject.AddComponent<ViolationSymbol>();symbol.raycastTarget=false;
        title=DriveUITheme.Label("Title",card,"",30,new Vector2(420,55),new Vector2(45,48),true);
        detail=DriveUITheme.Label("Instruction",card,"",23,new Vector2(420,70),new Vector2(45,-5));detail.enableWordWrapping=true;
        continueButton=Button("Continue",new Vector2(180,-70),Continue);
        restartButton=Button("Restart level",new Vector2(-105,-70),Restart);
        menuButton=Button("Main menu",new Vector2(105,-70),()=>SceneTransition.Go("mainMenu"));
        card.gameObject.SetActive(false);
    }
    public void Present(int rule,string message,Severity severity,bool pause)
    {
        if(LevelFailed||SceneTransition.IsLoading)return;
        Count++;RiskPoints+=UrbanViolationPolicy.Weight(severity);LevelFailed=!Practice&&Count>=Mathf.Max(1,violationLimit);
        counter.text=(Practice?"Practice mistakes: "+Count:"Violations: "+Count+" / "+violationLimit)+"  |  Risk points: "+RiskPoints;
        Color color=severity==Severity.Minor?new Color(1,.85f,.12f):severity==Severity.Moderate?new Color(1,.45f,.05f):new Color(1,.12f,.1f);
        symbol.kind=rule;symbol.color=color;symbol.SetVerticesDirty();title.color=color;title.text=LevelFailed?"RESTART REQUIRED":rule==7?"KEEP RIGHT":severity==Severity.Minor?"CAUTION":severity==Severity.Moderate?"ROAD RULE MISSED":"DANGER";
        detail.text=LevelFailed?"Violation limit reached. Try the level again.":message;card.gameObject.SetActive(true);
        continueButton.SetActive(pause&&!LevelFailed);restartButton.SetActive(LevelFailed);menuButton.SetActive(LevelFailed);
        if(hide!=null)StopCoroutine(hide);
        if(pulse!=null)StopCoroutine(pulse);pulse=StartCoroutine(Blink(color));
        if(pause||LevelFailed)
        {
            if(!holding){previousTimeScale=Time.timeScale;previousCursor=Cursor.lockState;previousVisible=Cursor.visible;holding=true;}
            Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        else hide=StartCoroutine(HideLater());
    }
    IEnumerator Blink(Color color)
    {
        CompletedBlinks=0;
        for(int i=0;i<3;i++)
        {
            for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){var c=color;c.a=Mathf.Sin(Mathf.PI*t/.5f)*.7f;border.color=c;yield return null;}
            border.color=Color.clear;CompletedBlinks++;yield return new WaitForSecondsRealtime(.12f);
        }
        pulse=null;
    }
    IEnumerator HideLater(){yield return new WaitForSecondsRealtime(2.8f);card.gameObject.SetActive(false);hide=null;}
    public void Continue()
    {
        if(LevelFailed)return;card.gameObject.SetActive(false);
        if(holding){Time.timeScale=previousTimeScale>0?previousTimeScale:1;Cursor.lockState=previousCursor;Cursor.visible=previousVisible;holding=false;}
    }
    public void Restart(){Time.timeScale=1;SceneTransition.Go(SceneManager.GetActiveScene().name);}
}

[RequireComponent(typeof(CanvasRenderer))]
public class ViolationBorder : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;float w=Mathf.Min(r.width,r.height)*.08f;
        Strip(vh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMin+w,r.yMin+w),new Vector2(r.xMin+w,r.yMax-w));
        Strip(vh,new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax-w,r.yMax-w),new Vector2(r.xMax-w,r.yMin+w));
        Strip(vh,new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin+w,r.yMax-w),new Vector2(r.xMax-w,r.yMax-w));
        Strip(vh,new Vector2(r.xMax,r.yMin),new Vector2(r.xMin,r.yMin),new Vector2(r.xMax-w,r.yMin+w),new Vector2(r.xMin+w,r.yMin+w));
    }
    void Strip(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d){int i=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);var clear=color;clear.a=0;vh.AddVert(c,clear,Vector2.zero);vh.AddVert(d,clear,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i+2,i+1,i+3);}
}

// Drawn geometry avoids missing Unicode/emoji glyphs on another PC.
[RequireComponent(typeof(CanvasRenderer))]
public class ViolationSymbol : MaskableGraphic
{
    public int kind;
    void Box(VertexHelper v,float x,float y,float w,float h){int i=v.currentVertCount;foreach(var p in new[]{new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h)})v.AddVert(p*rectTransform.rect.width,color,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
    void Line(VertexHelper v,Vector2 a,Vector2 b,float width=.055f){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int i=v.currentVertCount;foreach(var p in new[]{a+n,b+n,b-n,a-n})v.AddVert(p*rectTransform.rect.width,color,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
    void Circle(VertexHelper v,Vector2 centre,float radius,Color? tint=null){int start=v.currentVertCount;var ink=tint??color;v.AddVert(centre*rectTransform.rect.width,ink,Vector2.zero);for(int i=0;i<=24;i++){float a=i*Mathf.PI/12;v.AddVert((centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius)*rectTransform.rect.width,ink,Vector2.zero);if(i>0)v.AddTriangle(start,start+i,start+i+1);}}
    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        if(kind==7){Line(v,new Vector2(-.38f,-.42f),new Vector2(-.38f,.42f));Line(v,new Vector2(.38f,-.42f),new Vector2(.38f,.42f));for(int i=-2;i<=2;i++)Line(v,new Vector2(0,i*.17f-.045f),new Vector2(0,i*.17f+.045f),.04f);Box(v,.12f,-.18f,.15f,.36f);}else if(kind==3){Circle(v,new Vector2(0,.28f),.1f);Line(v,new Vector2(0,.14f),new Vector2(0,-.12f));Line(v,new Vector2(-.24f,0),new Vector2(.24f,.08f));Line(v,new Vector2(0,-.1f),new Vector2(-.22f,-.37f));Line(v,new Vector2(0,-.1f),new Vector2(.22f,-.37f));}
        else if(kind==4||kind==6){Box(v,-.38f,-.2f,.76f,.32f);Box(v,-.24f,.12f,.48f,.22f);Circle(v,new Vector2(-.23f,-.24f),.1f);Circle(v,new Vector2(.23f,-.24f),.1f);}
        else if(kind==2){Box(v,-.2f,-.42f,.4f,.84f);for(int i=-1;i<=1;i++)Circle(v,new Vector2(0,i*.24f),.09f,DriveUITheme.Panel);}
        else if(kind==5){Line(v,new Vector2(-.4f,0),new Vector2(.34f,0),.12f);Line(v,new Vector2(.12f,.25f),new Vector2(.37f,0),.12f);Line(v,new Vector2(.12f,-.25f),new Vector2(.37f,0),.12f);}
        else if(kind==1){for(int i=0;i<20;i++){float a=Mathf.PI*i/20,b=Mathf.PI*(i+1)/20;Line(v,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.38f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*.38f);}Line(v,Vector2.zero,new Vector2(.2f,.28f));Circle(v,Vector2.zero,.06f);}
        else {for(int i=0;i<8;i++){float a=(i+.5f)*Mathf.PI/4,b=(i+1.5f)*Mathf.PI/4;Line(v,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.42f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*.42f,.07f);}Box(v,-.04f,-.08f,.08f,.35f);Circle(v,new Vector2(0,-.23f),.05f);}
    }
}


