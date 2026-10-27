using UnityEngine;

// A flat, steady marker retains the existing checkpoint trigger and progression.
[ExecuteAlways] public class GroundRouteArrow : MonoBehaviour
{
    public Vector3 forward=Vector3.forward;
    public float surfaceHeight=.04f;
    public Mesh arrowMesh;
    public Material arrowMaterial;
    GameObject visual;static Mesh shape;static Material material;
    public static Mesh Shape
    {
        get
        {
            if(shape)return shape;
            shape=new Mesh{name="Flat road direction arrow"};
            shape.vertices=new[]{new Vector3(-.3f,0,-1.2f),new Vector3(.3f,0,-1.2f),new Vector3(.3f,0,.15f),new Vector3(.8f,0,.15f),new Vector3(0,0,1.25f),new Vector3(-.8f,0,.15f),new Vector3(-.3f,0,.15f)};
            shape.triangles=new[]{0,2,1,0,6,2,5,4,3};shape.RecalculateNormals();shape.RecalculateBounds();return shape;
        }
    }
    void OnEnable(){Refresh();}
    public void Refresh()
    {
        foreach(var renderer in GetComponentsInChildren<Renderer>(true))if(renderer.name!="Ground direction arrow")renderer.enabled=false;
        foreach(var animation in GetComponentsInChildren<MarkerAnimation>(true))animation.enabled=false;
        if(!visual){var existing=transform.Find("Ground direction arrow");visual=existing?existing.gameObject:new GameObject("Ground direction arrow");visual.transform.SetParent(transform,false);}
        var filter=visual.GetComponent<MeshFilter>();if(!filter)filter=visual.AddComponent<MeshFilter>();filter.sharedMesh=arrowMesh?arrowMesh:Shape;
        var face=visual.GetComponent<MeshRenderer>();if(!face)face=visual.AddComponent<MeshRenderer>();
        if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.name="Ground route cyan";material.SetColor("_BaseColor",new Color(.1f,.9f,1));material.SetFloat("_Cull",0);}
        face.sharedMaterial=arrowMaterial?arrowMaterial:material;face.enabled=true;face.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;face.receiveShadows=false;
        var direction=Vector3.ProjectOnPlane(forward,Vector3.up);if(direction.sqrMagnitude<.001f)direction=Vector3.forward;
        visual.transform.SetPositionAndRotation(new Vector3(transform.position.x,surfaceHeight,transform.position.z),Quaternion.LookRotation(direction));
        var s=transform.lossyScale;visual.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(s.x)),1/Mathf.Max(.001f,Mathf.Abs(s.y)),1/Mathf.Max(.001f,Mathf.Abs(s.z)));
    }
    void OnDisable(){if(visual)visual.SetActive(false);}
    void Update(){if(visual&&!visual.activeSelf)visual.SetActive(true);}
}
