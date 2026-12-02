using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UrbanMapGeometry;

public static class UrbanMapExpansion
{
    static readonly string[] scenes={"TutorialModule","TrafficSignModule","PedestrianAndYieldingModule","AdaptiveModule"};
    static readonly StringBuilder report=new StringBuilder();
    static List<Vector3> market,north,access;static RouteBYieldEncounter carTemplate,pedTemplate;static Transform scenarios;
    static DrivingModule module;static Collider[] roads;static ViolationUI feedback;
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static bool Allowed(DrivingSkill s)=>module==DrivingModule.Tutorial||module==DrivingModule.Adaptive||(module==DrivingModule.PedestrianYielding?(s==DrivingSkill.Crosswalk||s==DrivingSkill.TrafficYield):(s!=DrivingSkill.Crosswalk&&s!=DrivingSkill.TrafficYield));
    static Vector3 Flat(Vector3 p)=>new Vector3(p.x,5.5f,p.z);
    static void Require(bool pass,string message){if(!pass)throw new Exception(SceneManager.GetActiveScene().name+": "+message);}
    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Folder);Directory.CreateDirectory("Docs/MapExpansion");AssetDatabase.Refresh();
            market=Rounded(new[]{P(-15,-75.5f),P(110,-75.5f),P(110,-155),P(20,-155),P(20,-75.5f),P(-5,-75.5f)},14);
            north=Rounded(new[]{P(-52.24f,-15),P(-52.24f,62),P(74,62),P(74,-75.5f),P(58,-75.5f)},14);
            access=new List<Vector3>{P(70,-126),P(70,-180)};
            roadPaths=new List<Vector3[]>{market.ToArray(),north.ToArray(),access.ToArray()};
            foreach(var name in scenes)
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);module=All<RuleBasedAI>().Single().module;feedback=All<ViolationUI>().FirstOrDefault();
                carTemplate=All<RouteBYieldEncounter>().First(e=>e.skill==DrivingSkill.TrafficYield&&e.priorityCars.Any(c=>c));pedTemplate=All<RouteBYieldEncounter>().First(e=>e.skill==DrivingSkill.Crosswalk&&e.priorityCars.Any(c=>c));
                var existing=GameObject.Find("Philippine Urban Districts");if(existing)UnityEngine.Object.DestroyImmediate(existing);
                existing=GameObject.Find("Urban Assessments");if(existing)UnityEngine.Object.DestroyImmediate(existing);
                root=new GameObject("Philippine Urban Districts").transform;scenarios=new GameObject("Urban Assessments").transform;
                int ramps=0;
                foreach(var transform in All<Transform>().Where(t=>t.name=="nearHospital"||t.name=="farrHospital"))
                    foreach(var renderer in transform.GetComponentsInChildren<MeshRenderer>(true))if(renderer.name.StartsWith("AA - ")||renderer.name.Contains("Lines maker")||renderer.bounds.center.y>8){renderer.gameObject.SetActive(false);ramps++;}
                foreach(var filter in All<MeshFilter>().Where(f=>f.sharedMesh&&f.transform.root.name=="last_road"))
                {
                    var r=filter.GetComponent<Renderer>();if(r&&(filter.name.Contains("Curve")||filter.name.Contains("Lines maker")))TrimOriginal(filter);
                }
                foreach(var boundary in All<PlayerOnlyBoundary>())if(boundary.name=="Main Road - East Exit")boundary.gameObject.SetActive(false);
                foreach(var renderer in All<MeshRenderer>().Where(r=>r.transform.parent&&r.transform.parent.name=="bottomright_final"&&r.bounds.center.x<-322))renderer.gameObject.SetActive(false);
                foreach(var tree in All<MeshRenderer>().Where(r=>r.transform.parent&&(r.transform.parent.name=="nearHospital"||r.transform.parent.name=="farrHospital")&&r.name.StartsWith("tree")))
                {var b=tree.bounds;tree.gameObject.SetActive(false);Tree(P(b.center.x,b.center.z));}
                BuildTown();
                roads=All<MeshCollider>().Where(RoadSurfaceRegistry.IsRoad).Cast<Collider>().ToArray();Physics.SyncTransforms();
                BuildScenarios();BuildRoutes();Populate();
                foreach(var injector in All<MockDataInjector>()){injector.injectFakeData=false;injector.enabled=false;}
                foreach(var driver in All<RoadTrafficDriver>())driver.roadSurfaces=roads;
                // Remove stale baked occluders for the removed flyovers. Frustum
                // and distance culling remain; the expanded map can be rebaked.
                StaticOcclusionCulling.Clear();
                int missing=All<Transform>().Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));Require(missing==0,"Missing scripts after map installation");
                EditorSceneManager.MarkSceneDirty(scene);Require(EditorSceneManager.SaveScene(scene),"Could not save map");AssetDatabase.SaveAssets();
                report.AppendLine("PASS "+name+": two ramp groups retired ("+ramps+" parts), city scenario buildings retained; 3 connected urban road corridors; 2 extended routes; scenario pools and road safety surfaces updated.");File.WriteAllText("Docs/MapExpansion/map-expansion-report.txt","Working\n"+report);
            }
            EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");File.WriteAllText("Docs/MapExpansion/map-expansion-report.txt","PASS\n"+report);EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText("Docs/MapExpansion/map-expansion-report.txt","FAIL\n"+report+e);Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static void BuildTown()
    {
        Box("Town ground",P(-90,-105,-.28f),new Vector3(560,.5f,440),Mat("Town ground",new Color(.25f,.3f,.21f)));
        Road("Rizal market street",market);Road("Sampaguita barangay loop",north);Road("Market service access",access);
        // A proper loading bay, outside the moving traffic lane.
        Box("Jeepney loading bay asphalt",P(38,-82.1f,RoadY-.05f),new Vector3(21,.1f,5.2f),Asphalt).AddComponent<UrbanRoadSurface>();
        Box("Bay outer footpath",P(38,-85.3f,RoadY+.08f),new Vector3(21,.16f,2),Concrete).AddComponent<UrbanRoadSurface>().sidewalk=true;
        for(int i=0;i<6;i++)Box("Loading bay dashed edge",P(24+i*4.4f,-80.1f,RoadY+.015f),new Vector3(2,.015f,.12f),White,false);
        Sign("Loading bay sign","SAKAYAN / BABAAN",P(28,-86.4f),Vector3.right);
        Crossing("Jeepney stop crossing",P(50,-75.5f),Vector3.right);
        Crossing("School gate crossing",P(110,-112),Vector3.back);
        Crossing("Market entrance crossing",P(20,-118),Vector3.forward);
        Crossing("Barangay crossing",P(-52.24f,12),Vector3.forward);
        Sign("Rizal Street","RIZAL ST. / PALENGKE",P(-3,-81.9f),Vector3.right);
        Sign("Barangay name","BARANGAY MALIGAYA",P(-59.3f,-9),Vector3.forward);
        Sign("Sampaguita Street","SAMPAGUITA ST.",P(-40,69.2f),Vector3.right);
        Sign("Market street","PALENGKE / TALYER",P(14,-137),Vector3.forward);
        Shop("SARI-SARI STORE",P(41,-138,0),Vector3.back,0);Shop("PALENGKE",P(92,-137,0),Vector3.back,1);
        Shop("BOTIKA",P(5,-110,0),Vector3.right,2);Shop("TALYER",P(43,-178,0),Vector3.forward,3);
        Shop("BAKERY",P(-30,80,0),Vector3.back,0);Shop("BARANGAY HALL",P(14,80,0),Vector3.back,1);Shop("KARINDERYA",P(47,80,0),Vector3.back,2);
        Shop("ELEMENTARY SCHOOL",P(132,-112,0),Vector3.left,3);
        for(int i=0;i<5;i++)Shop("RESIDENCE "+(i+1),P(-29+i*16,29,0),Vector3.forward,i%4);
        for(int i=0;i<4;i++)
        {
            var pos=P(85,7+i*12,0);Box("Low residential wall",pos+Vector3.up*.8f,new Vector3(.2f,1.6f,10),Concrete);
        }
        // Worksite stays outside the usable lane. A signed priority crossing
        // provides the right-of-way exercise without forcing wrong-way travel.
        Box("Roadwork trench",P(80,-151.3f,RoadY+.015f),new Vector3(14,.02f,1),Mat("Worksite soil",new Color(.26f,.16f,.09f)),false);
        for(int i=0;i<7;i++)
        {
            var cone=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cone.name="Roadwork delineator";cone.transform.SetParent(root,false);cone.transform.position=P(74+i*2,-151.5f,RoadY+.35f);cone.transform.localScale=new Vector3(.26f,.35f,.26f);cone.GetComponent<Renderer>().sharedMaterial=Mat("Cone orange",new Color(1,.32f,.02f));
            Box("Delineator reflective band",cone.transform.position+Vector3.up*.12f,new Vector3(.28f,.09f,.28f),White,false);
        }
        Sign("Road works advance","ROAD WORK\nAHEAD",P(94,-148.5f),Vector3.left,"work");
        Sign("School approach warning","SCHOOL",P(115.7f,-94),Vector3.back,"warning");
        Sign("Market crossing warning","PED\nXING",P(14.2f,-130),Vector3.forward,"warning");
        foreach(var position in new[]{P(-64,22),P(-30,71),P(12,71),P(62,71),P(84,36),P(121,-95),P(121,-130),P(10,-105),P(10,-139),P(42,-165)})Tree(position);
        Utilities(north);Utilities(market);
        // Visually close the unused service branch ends, not the course roads.
        Box("Depot boundary wall",P(70,-183,1.2f),new Vector3(18,2.4f,.2f),Concrete);
        Sign("Depot access","DEPOT / SERVICE ACCESS",P(76,-174),Vector3.back);
    }
    static void Tree(Vector3 p)
    {
        var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);trunk.name="Street tree trunk";trunk.transform.SetParent(root,false);trunk.transform.position=p+Vector3.up*1.6f;trunk.transform.localScale=new Vector3(.26f,1.6f,.26f);trunk.GetComponent<Renderer>().sharedMaterial=Mat("Tree bark",new Color(.23f,.16f,.1f));
        var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);crown.name="Street tree canopy";crown.transform.SetParent(root,false);crown.transform.position=p+Vector3.up*4; crown.transform.localScale=new Vector3(3,3.5f,3);crown.GetComponent<Renderer>().sharedMaterial=Mat("Street foliage",new Color(.16f,.3f,.16f));UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());
    }
    static void Utilities(IList<Vector3> path)
    {
        var previous=Vector3.zero;float distance=0;int index=0;
        for(int i=1;i<path.Count;i++)
        {
            distance+=Vector3.Distance(path[i-1],path[i]);if(distance<32)continue;distance=0;var dir=(path[i]-path[i-1]).normalized;var p=path[i]+Vector3.Cross(Vector3.up,dir)*7.8f;
            Box("Concrete utility pole",p+Vector3.up*3.5f,new Vector3(.18f,7,.18f),Concrete);
            if(index++>0){var g=new GameObject("Overhead service cable",typeof(LineRenderer));g.transform.SetParent(root,false);var line=g.GetComponent<LineRenderer>();line.sharedMaterial=Mat("Utility wire",new Color(.065f,.07f,.07f),true);line.startWidth=line.endWidth=.025f;line.positionCount=9;for(int j=0;j<9;j++){float t=j/8f;line.SetPosition(j,Vector3.Lerp(previous,p,t)+Vector3.up*(6.8f-Mathf.Sin(t*Mathf.PI)*.5f));}}previous=p;
        }
    }
    static GameObject Zone(string name,Vector3 position,Vector3 forward,Vector3 size)
    {
        var g=new GameObject(name,typeof(BoxCollider));g.transform.SetParent(scenarios,false);g.transform.SetPositionAndRotation(position,Quaternion.LookRotation(forward));var box=g.GetComponent<BoxCollider>();box.isTrigger=true;box.center=Vector3.up*1.5f;box.size=size;return g;
    }
    static void Lesson(GameObject assessment,Vector3 position,Vector3 direction,string message)
    {
        var g=Zone("Learn - "+assessment.name,position,direction,new Vector3(4,3,5));g.transform.SetParent(assessment.transform,true);var lesson=g.AddComponent<UrbanLesson>();lesson.direction=direction;lesson.instruction=message;
    }
    static void Speed(string name,Vector3 position,Vector3 dir,float length,float limit)
    {
        var g=Zone(name,position,dir,new Vector3(3.8f,3,length));g.AddComponent<SchoolZone>().speedLimit=limit;
        var sign=Sign(name+" sign",limit.ToString("F0"),position-dir*(length*.5f-2)+Vector3.Cross(Vector3.up,dir)*3.6f,dir,"speed");sign.transform.SetParent(g.transform,true);
        Lesson(g,position-dir*(length*.5f+12),dir,"Speed limit: "+limit+" km/h.\nS: slow down. Use W gently.");
    }
    static void Stop(string name,Vector3 p,Vector3 dir)
    {
        var g=Zone(name,p,dir,new Vector3(3.8f,3,8));g.AddComponent<StopSignZone>().requiredStopTime=2;
        Sign(name+" stop sign","STOP",p+dir*2+Vector3.Cross(Vector3.up,dir)*3.5f,dir,"stop").transform.SetParent(g.transform,true);
        var bar=Box(name+" stop bar",p+dir*3+Vector3.up*.016f,new Vector3(3.5f,.016f,.3f),White,false);bar.transform.rotation=Quaternion.LookRotation(dir);bar.transform.SetParent(g.transform,true);
        Lesson(g,p-dir*18,dir,"Stop sign ahead.\nS: stop fully. Hold Space for 2 seconds.\nLook both ways. W: go when clear.");
    }
    static void Turn(string name,Vector3 p,Vector3 dir,bool left)
    {
        var g=Zone(name,p,dir,new Vector3(3.8f,3,4));var check=g.AddComponent<UrbanTurnAssessment>();check.approach=dir;check.left=left;Lesson(g,p-dir*12,dir,(left?"Left":"Right")+" turn ahead.\n"+(left?"Q":"E")+": signal before turning.\nA / D: steer. Check the road first.");
    }
    static void Encounter(string name,DrivingSkill skill,Vector3 trigger,Vector3 dir,Vector3 decision,Vector3 conflict,Vector3 start,Vector3 end,int actors,string instruction)
    {
        var template=skill==DrivingSkill.Crosswalk?pedTemplate:carTemplate;var g=Zone(name,trigger,dir,new Vector3(4,3,9));var encounter=g.AddComponent<RouteBYieldEncounter>();encounter.skill=skill;encounter.activationDirection=dir;encounter.feedback=feedback;encounter.decisionLine=decision;encounter.conflictPoint=conflict;encounter.trafficStart=new Vector3(start.x,template.trafficStart.y,start.z);encounter.trafficEnd=new Vector3(end.x,template.trafficEnd.y,end.z);encounter.headway=skill==DrivingSkill.Crosswalk?1.7f:2.2f;encounter.trafficSpeed=skill==DrivingSkill.Crosswalk?1.15f:5;encounter.waitUntilAllActorsExit=true;
        for(int i=0;i<actors;i++)
        {
            var source=template.priorityCars.Where(c=>c).ToArray()[i%template.priorityCars.Count(c=>c)];var actor=UnityEngine.Object.Instantiate(source.gameObject,g.transform);actor.name=name+" priority "+(i+1);actor.SetActive(false);var body=actor.GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            foreach(var car in actor.GetComponentsInChildren<PrometeoCarController>(true)){car.isNPC=true;car.enabled=false;car.useUI=false;}
            foreach(var driver in actor.GetComponentsInChildren<RoadTrafficDriver>(true))driver.enabled=false;
            foreach(var walker in actor.GetComponentsInChildren<PedestrianWalker>(true))walker.enabled=false;
            foreach(var walker in actor.GetComponentsInChildren<SidewalkPedestrian>(true))walker.enabled=false;
            encounter.priorityCars.Add(body);
        }
        Lesson(g,trigger-dir*17,dir,instruction);
    }
    static void BuildScenarios()
    {
        Speed("School gate 20",P(108.2f,-115),Vector3.back,48,20);
        Speed("Market roadwork 20",P(78,-153.2f),Vector3.left,34,20);
        Speed("Barangay residential 30",P(-50.44f,28),Vector3.forward,40,30);
        Stop("Barangay corner stop",P(-50.44f,43),Vector3.forward);
        Stop("Minor road main-street stop",P(72.2f,-50),Vector3.back);
        Turn("School street right turn",P(88,-77.3f),Vector3.right,false);
        Turn("Barangay right turn",P(-50.44f,47),Vector3.forward,false);
        Turn("Hospital junction left turn",P(-75,-79.2f),Vector3.right,true);
        Turn("Market exit left turn",P(21.8f,-98),Vector3.forward,true);
        Turn("Minor road right signal",P(72.2f,-55),Vector3.back,false);
        Encounter("School children crossing",DrivingSkill.Crosswalk,P(108.2f,-91),Vector3.back,P(108.2f,-104),P(108.2f,-112),P(103,-112),P(117,-112),2,"School crossing ahead.\nS: stop before the stripes.\nWait for everyone. W: go when clear.");
        Encounter("Jeepney stop pedestrians east",DrivingSkill.Crosswalk,P(31,-77.3f),Vector3.right,P(43,-77.3f),P(50,-77.3f),P(50,-82),P(50,-69),2,"Jeepney stop crossing ahead.\nS: brake. Let people cross.\nW: go when the crossing is clear.");
        Encounter("Jeepney stop pedestrians west",DrivingSkill.Crosswalk,P(67,-73.7f),Vector3.left,P(56,-73.7f),P(50,-73.7f),P(50,-69),P(50,-82),1,"People may cross near the jeepney stop.\nS: stop before the stripes.\nW: go after everyone crosses.");
        Encounter("Market shoppers crossing",DrivingSkill.Crosswalk,P(21.8f,-137),Vector3.forward,P(21.8f,-125),P(21.8f,-118),P(14,-118),P(27,-118),2,"Market crossing ahead.\nS: brake. Hold Space to wait.\nLet every person cross first.");
        Encounter("Barangay pedestrian crossing",DrivingSkill.Crosswalk,P(-50.44f,-8),Vector3.forward,P(-50.44f,5),P(-50.44f,12),P(-59,12),P(-45,12),1,"Crossing ahead.\nS: stop for people.\nW: go when the crossing is empty.");
        Encounter("Roadwork junction give way",DrivingSkill.TrafficYield,P(91,-153.2f),Vector3.left,P(80,-153.2f),P(70,-153.2f),P(68.2f,-133),P(68.2f,-174),2,"Roadwork junction ahead.\nS: stop at GIVE WAY.\nLet the car from your right pass first.");
        Sign("Work junction GIVE WAY","GIVE\nWAY",P(81,-149.5f),Vector3.left,"yield").transform.SetParent(scenarios.Find("Roadwork junction give way"),true);
        Encounter("Barangay main-road merge",DrivingSkill.TrafficYield,P(72.2f,-39),Vector3.back,P(72.2f,-58),P(72.2f,-73.7f),P(94,-73.7f),P(25,-73.7f),2,"Main road ahead.\nS: stop for 2 seconds.\nWait for main-road cars. E: signal right.");
        Encounter("Market left-turn priority",DrivingSkill.TrafficYield,P(21.8f,-108),Vector3.forward,P(21.8f,-90),P(21.8f,-77.3f),P(-2,-77.3f),P(56,-77.3f),1,"Left turn onto the main road.\nQ: signal left. S: stop before entering.\nLet main-road cars pass first.");
    }
    // Move only unsafe corner samples within the existing asphalt corridor.
    // The candidate set is constrained to 4m from the authored road route.
    static List<Vector3> FitRoad(List<Vector3> authored)
    {
        var path=Resample(authored,1);
        for(int iteration=0;iteration<3;iteration++)for(int i=1;i<path.Count-1;i++)
        {
            var direction=(path[i+1]-path[i-1]).normalized;var rotation=Quaternion.LookRotation(direction);var position=path[i];position.y=1.15f;
            if(RoadTrafficSurface.Contains(position,rotation,4.5f,1.85f,roads))continue;
            bool found=false;for(float radius=.25f;radius<=4&&!found;radius+=.25f)for(int k=0;k<32;k++)
            {
                float a=k*Mathf.PI/16;var candidate=position+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
                if(!RoadTrafficSurface.Contains(candidate,rotation,4.5f,1.85f,roads))continue;
                candidate.y=RoadY;path[i]=candidate;found=true;break;
            }
        }
        return path;
    }
    static List<Vector3> PathA()
    {
        var list=new List<Vector3>{P(-56.1f,-153),P(-56.1f,-248),P(-56.1f,-256),P(-58,-264),P(-64,-269.6f),P(-288,-269.6f),P(-295,-264),P(-299,-256),P(-299,-92)};
        list.AddRange(Rounded(new[]{P(-299,-92),P(-299,-79.2f),P(-35,-79.2f),P(-22,-77.3f),P(-15,-77.3f)},10).Skip(1));list.AddRange(Offset(market,1.8f).Skip(1));list.AddRange(new[]{P(-15,-73.7f),P(-35,-71.8f),P(-82,-71.8f)});return list;
    }
    static List<Vector3> PathB()
    {
        var list=Rounded(new[]{P(-56.1f,-38),P(-56.1f,-71.8f),P(-68,-71.8f),P(-236,-71.8f),P(-261.35f,-91),P(-261.35f,-269.6f),P(-288,-269.6f),P(-295,-264),P(-299,-256),P(-299,-92),P(-288,-79.2f),P(-67,-79.2f),P(-48,-62),P(-48,-36),P(-50.44f,-15)},7);
        list.AddRange(Offset(north,1.8f).Skip(1));list.AddRange(new[]{P(-15,-73.7f),P(-35,-71.8f),P(-82,-71.8f)});return list;
    }
    public static List<Vector3> Resample(IList<Vector3> path,float interval)
    {
        var result=new List<Vector3>{path[0]};float next=interval,travelled=0;
        for(int i=1;i<path.Count;i++){float length=Vector3.Distance(path[i-1],path[i]);if(length<.001f)continue;while(next<=travelled+length){result.Add(Vector3.Lerp(path[i-1],path[i],(next-travelled)/length));next+=interval;}travelled+=length;}
        if(Vector3.Distance(result.Last(),path.Last())>2)result.Add(path.Last());return result;
    }
    static float Nearest(IList<Vector3> path,Vector3 p,out Vector3 direction)
    {
        p.y=RoadY;float min=float.MaxValue;direction=Vector3.forward;for(int i=1;i<path.Count;i++){var v=path[i]-path[i-1];v.y=0;float t=Mathf.Clamp01(Vector3.Dot(p-path[i-1],v)/v.sqrMagnitude);float d=Vector3.Distance(p,path[i-1]+v*t);if(d<min){min=d;direction=v.normalized;}}return min;
    }
    static void BuildRoutes()
    {
        var manager=All<RouteManager>().Single();var pathA=FitRoad(PathA());var pathB=FitRoad(PathB());var paths=new[]{pathA,pathB};var template=UnityEngine.Object.Instantiate(All<CheckpointTrigger>().First().gameObject);template.SetActive(false);
        var assessment=All<MonoBehaviour>().Where(c=>c is StopSignZone||c is SchoolZone||c is TrafficLightViolationTrigger||c is RouteBYieldEncounter||c is UrbanTurnAssessment).ToArray();
        foreach(var a in assessment)a.gameObject.SetActive(false);
        for(int ri=0;ri<2;ri++)
        {
            var route=manager.availableRoutes[ri];var path=paths[ri];
            foreach(var marker in route.GetComponentsInChildren<CheckpointTrigger>(true).ToArray())UnityEngine.Object.DestroyImmediate(marker.gameObject);
            var uniform=route.GetComponent<UniformRoutePath>();uniform.roadControlPoints=path.Select(Flat).ToArray();uniform.intervalMetres=20;uniform.lengthMetres=Enumerable.Range(1,path.Count-1).Sum(i=>Vector3.Distance(path[i-1],path[i]));
            var samples=Resample(path,20);var markers=new List<GameObject>();
            for(int i=0;i<samples.Count;i++)
            {
                var marker=UnityEngine.Object.Instantiate(template,route.transform);marker.name="Checkpoint "+i.ToString("000");marker.transform.position=Flat(samples[i]);var arrow=marker.GetComponent<GroundRouteArrow>();arrow.forward=(i+1<samples.Count?samples[i+1]:samples[i])-(i>0?samples[i-1]:samples[i]-Vector3.forward);arrow.surfaceHeight=RoadY+.045f;arrow.Refresh();marker.SetActive(false);markers.Add(marker);
            }
            var coverage=route.GetComponent<RouteChallengeCoverage>();if(!coverage)coverage=route.AddComponent<RouteChallengeCoverage>();coverage.challenges.Clear();
            var profile=new RouteProfile{profileName=route.name+" urban course",waypointFolder=route};
            foreach(var c in assessment)
            {
                DrivingSkill skill=c is StopSignZone?DrivingSkill.StopSign:c is SchoolZone?DrivingSkill.SchoolZone:c is TrafficLightViolationTrigger?DrivingSkill.TrafficLight:c is UrbanTurnAssessment?DrivingSkill.TurnSignal:((RouteBYieldEncounter)c).skill;
                if(!Allowed(skill))continue;
                var box=c.GetComponent<Collider>();Vector3 position=box?box.transform.TransformPoint(box is BoxCollider bc?bc.center:Vector3.zero):c.transform.position;
                if(Nearest(path,position,out var direction)>(c is SchoolZone?7:9))continue;
                Vector3 approach=c is RouteBYieldEncounter encounter?encounter.activationDirection:c is TrafficLightViolationTrigger light&&light.linkedStopPoint?light.linkedStopPoint.transform.forward:c is UrbanTurnAssessment turn?turn.approach:direction;
                if(Vector3.Dot(approach.normalized,direction)<.35f)continue;
                if(c is UrbanTurnAssessment expected&&!UpcomingTurn(path,position,approach,expected.left))continue;
                coverage.challenges.Add(c.gameObject);profile.For(skill).Add(c.gameObject);
                if(c is RouteBYieldEncounter signalEncounter&&signalEncounter.requiredSignal!=VehicleYieldZone.RequiredSignal.None)profile.turnSignalChallenges.Add(c.gameObject);
            }
            var director=All<DynamicDirector>().FirstOrDefault();if(director){if(ri==0)director.possibleRoutes.Clear();director.possibleRoutes.Add(profile);}
            report.AppendLine("Skill coverage "+route.name+": "+string.Join(", ",Enum.GetValues(typeof(DrivingSkill)).Cast<DrivingSkill>().Select(s=>s+"="+profile.For(s).Count)));
            if(ri==0)manager.routeMarkers=markers;
            // Check every metre of the route, not only the visible checkpoints.
            int invalid=0;foreach(var p in Resample(path,1))if(!roads.Any(c=>c.Raycast(new Ray(p+Vector3.up*3,Vector3.down),out var hit,6))){invalid++;report.AppendLine("Unsupported "+route.name+" "+p.ToString("F2"));}
            report.AppendLine(SceneManager.GetActiveScene().name+" "+route.name+": "+uniform.lengthMetres.ToString("F0")+"m, "+markers.Count+" checkpoints at 20m arc-length intervals, "+coverage.challenges.Count+" routed scenarios; unsupported samples="+invalid);
            Require(invalid==0,"Route "+route.name+" leaves asphalt at "+invalid+" samples");
        }
        UnityEngine.Object.DestroyImmediate(template);
    }
    static bool UpcomingTurn(IList<Vector3> path,Vector3 position,Vector3 approach,bool left)
    {
        int nearest=1;float best=float.MaxValue;for(int i=1;i<path.Count;i++){var d=path[i]-path[i-1];float t=Mathf.Clamp01(Vector3.Dot(new Vector3(position.x,RoadY,position.z)-path[i-1],d)/d.sqrMagnitude);float distance=Vector3.Distance(new Vector3(position.x,RoadY,position.z),path[i-1]+d*t);if(distance<best){best=distance;nearest=i;}}
        float travelled=0;for(int i=nearest;i<path.Count;i++){if(i>nearest)travelled+=Vector3.Distance(path[i-1],path[i]);if(travelled<25&&i<path.Count-1)continue;var heading=(path[i]-path[i-1]).normalized;float angle=Vector3.SignedAngle(approach,heading,Vector3.up);return left?angle<-25:angle>25;}return false;
    }
    static void Populate()
    {
        var source=All<SidewalkPedestrian>().Where(p=>!p.transform.IsChildOf(root)).ToArray();
        var walks=new[]{new[]{P(7,-69.9f,.4f),P(24,-69.9f,.4f)},new[]{P(84,-81.1f,.4f),P(92,-81.1f,.4f)},new[]{P(115.6f,-98,.4f),P(115.6f,-124,.4f)},new[]{P(39,-160.6f,.4f),P(55,-160.6f,.4f)},new[]{P(14.4f,-103,.4f),P(14.4f,-129,.4f)},new[]{P(-57.84f,-1,.4f),P(-57.84f,32,.4f)},new[]{P(-12,67.6f,.4f),P(16,67.6f,.4f)},new[]{P(79.6f,8,.4f),P(79.6f,34,.4f)}};
        for(int i=0;i<walks.Length&&source.Length>0;i++)
        {
            var actor=UnityEngine.Object.Instantiate(source[i%source.Length].gameObject,root);actor.name="Urban wandering pedestrian "+(i+1);actor.transform.position=walks[i][0];var walker=actor.GetComponent<SidewalkPedestrian>();walker.sidewalkPoints=walks[i];walker.walkSpeed=1+.1f*(i%3);actor.SetActive(true);
        }
        var jeep=All<PriorityJeepVariant>().FirstOrDefault(v=>v.jeepVisual);if(jeep)
        {
            var parked=new GameObject("Parked jeepney in loading bay");parked.transform.SetParent(root,false);parked.transform.SetPositionAndRotation(P(36,-82.5f,.15f),Quaternion.Euler(0,90,0));var visual=UnityEngine.Object.Instantiate(jeep.jeepVisual,parked.transform);visual.SetActive(true);visual.transform.localPosition=Vector3.zero;
            var box=parked.AddComponent<BoxCollider>();box.center=new Vector3(0,1.4f,0);box.size=new Vector3(2.5f,2.8f,7);parked.AddComponent<Rigidbody>().isKinematic=true;parked.AddComponent<VehicleImpact>();
        }
    }
}


