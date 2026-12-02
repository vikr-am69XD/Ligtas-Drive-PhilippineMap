using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RecoveryPolishSetup
{
    [Serializable] class ShaderEntry { public string path,shader; }
    [Serializable] class ShaderEntries { public ShaderEntry[] entries; }
    static StringBuilder report=new StringBuilder();static Collider[] roads;
    static bool Ground(Vector3 p,out Vector3 road)
    {
        road=default;bool found=false;float highest=-100;
        foreach(var collider in roads)if(collider.Raycast(new Ray(new Vector3(p.x,80,p.z),Vector3.down),out var hit,180)&&hit.normal.y>.8f&&hit.point.y>highest){road=hit.point;highest=road.y;found=true;}
        return found;
    }
    static bool NearestRoad(Vector3 p,out Vector3 road)
    {
        if(Ground(p,out road))return true;
        for(float r=.5f;r<=45;r+=.5f)for(int i=0;i<64;i++)if(Ground(p+new Vector3(Mathf.Cos(i*Mathf.PI/32),0,Mathf.Sin(i*Mathf.PI/32))*r,out road))return true;
        return false;
    }
    public static void Run()=>Polish(false);
    public static void RunAndTest()=>Polish(true);
    static void Polish(bool runTests)
    {
        try
        {
            Directory.CreateDirectory("Assets/RecoveryAssets");AssetDatabase.Refresh();
            var entries=JsonUtility.FromJson<ShaderEntries>("{\"entries\":"+File.ReadAllText("Assets/RecoveryAssets/shader-recovery.json")+"}");
            foreach(var entry in entries.entries)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(entry.path);var shader=Shader.Find(entry.shader);
                if(material&&shader){material.shader=shader;EditorUtility.SetDirty(material);}
                else report.AppendLine("Shader recovery notice: "+entry.path+" -> "+entry.shader+" found="+(shader!=null));
            }
            const string meshPath="Assets/RecoveryAssets/Ground Arrow.asset",matPath="Assets/RecoveryAssets/Ground Arrow.mat";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(!mesh){mesh=UnityEngine.Object.Instantiate(GroundRouteArrow.Shape);AssetDatabase.CreateAsset(mesh,meshPath);}
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",new Color(.1f,.9f,1));mat.SetFloat("_Cull",0);AssetDatabase.CreateAsset(mat,matPath);}
            foreach(var path in Directory.GetFiles("Assets/Scenes","*.unity"))
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();var transforms=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                int missing=transforms.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));if(missing>0)throw new Exception(scene.name+": "+missing+" missing scripts");
                if(scene.name!="mainMenu"&&!roots.Any(r=>r.GetComponent<ViolationFeedback>()))new GameObject("Violation Feedback").AddComponent<ViolationFeedback>();
                int arrows=0,moved=0,wheels=0;roads=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).Where(c=>{string n=c.name.Replace(' ','_').ToLowerInvariant();return !c.isTrigger&&(n=="aa_-_preset_001_-_curve.080"||n.StartsWith("aa_-_preset_001_-_crossing."));}).ToArray();
                Physics.SyncTransforms();
                foreach(var route in roots.SelectMany(r=>r.GetComponentsInChildren<UniformRoutePath>(true)))
                {
                    var points=route.GetComponentsInChildren<CheckpointTrigger>(true);
                    for(int i=0;i<points.Length;i++)
                    {
                        var marker=points[i];var original=marker.transform.position;
                        if(!NearestRoad(original,out var road))throw new Exception(scene.name+" no asphalt near "+marker.name+" "+original);
                        var flat=new Vector3(road.x,original.y,road.z);
                        if(Vector3.Distance(flat,original)>.3f){report.AppendLine(scene.name+" moved "+route.name+"/"+marker.name+" from "+original+" to "+flat);marker.transform.position=flat;moved++;}
                        var arrow=marker.GetComponent<GroundRouteArrow>();if(!arrow)arrow=marker.gameObject.AddComponent<GroundRouteArrow>();
                        var next=i+1<points.Length?points[i+1].transform.position:i>0?marker.transform.position+(marker.transform.position-points[i-1].transform.position):marker.transform.position+Vector3.forward;
                        arrow.forward=next-marker.transform.position;arrow.surfaceHeight=road.y+.045f;arrow.arrowMesh=mesh;arrow.arrowMaterial=mat;arrow.Refresh();arrows++;
                        // Preserve checkpoint objects, trigger geometry, and ordering.
                        if(!marker.GetComponent<Collider>()||!marker.GetComponent<Collider>().isTrigger)throw new Exception("Checkpoint trigger lost: "+marker.name);
                    }
                }
                foreach(var npc in roots.SelectMany(r=>r.GetComponentsInChildren<RoadTrafficDriver>(true)))
                {
                    npc.InitializeWheelVisuals();
                    foreach(var renderer in npc.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.ToLowerInvariant().StartsWith("wheel")||r.name.ToLowerInvariant().Contains("_wheel_")))
                    {
                        var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                        float offset=Vector3.Distance(renderer.transform.TransformPoint(filter.sharedMesh.bounds.center),renderer.transform.parent.position);
                        if(offset>.005f)throw new Exception("Off-centre wheel pivot: "+renderer.name+" "+offset);wheels++;
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save "+path);
                report.AppendLine("PASS "+scene.name+": "+arrows+" ground arrows, "+moved+" misplaced checkpoints repaired, "+wheels+" centred NPC wheel pivots; no missing scripts.");
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/mainMenu.unity");File.WriteAllText("../polish-validation.txt","PASS\n"+report);
            if(runTests)RecoveryPlaytest.Run();else EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText("../polish-validation.txt","FAIL\n"+report+e);Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
