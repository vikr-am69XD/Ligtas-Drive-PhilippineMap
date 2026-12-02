using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class UrbanMapGeometry
{
    public const float RoadY=.126f,HalfWidth=4.2f;
    public static Transform root;
    public static List<Vector3[]> roadPaths=new List<Vector3[]>();
    public static readonly string Folder="Assets/Urban Expansion";
    static Dictionary<string,Material> materials=new Dictionary<string,Material>();
    public static Vector3 P(float x,float z,float y=RoadY)=>new Vector3(x,y,z);
    public static Material Mat(string name,Color color,bool unlit=false)
    {
        if(materials.TryGetValue(name,out var m)&&m)return m;
        string path=Folder+"/"+name+".mat";m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.12f);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,path);}
        materials[name]=m;return m;
    }
    public static Material Asphalt=>Mat("Urban asphalt",new Color(.16f,.17f,.18f));
    public static Material Concrete=>Mat("Warm concrete",new Color(.55f,.54f,.49f));
    public static Material White=>Mat("Road white",new Color(.94f,.92f,.8f),true);
    public static Material Yellow=>Mat("Road yellow",new Color(1,.68f,.04f),true);
    public static GameObject Box(string name,Vector3 p,Vector3 size,Material material,bool collision=true,Transform parent=null)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent?parent:root,false);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;
        if(!collision)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    public static Mesh SaveMesh(string name,Mesh mesh)
    {
        mesh.name=name;mesh.RecalculateBounds();var path=Folder+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    public static List<Vector3> Rounded(IEnumerable<Vector3> original,float radius=12)
    {
        var pts=original.ToList();var result=new List<Vector3>{pts[0]};
        for(int i=1;i<pts.Count-1;i++)
        {
            var incoming=(pts[i]-pts[i-1]).normalized;var outgoing=(pts[i+1]-pts[i]).normalized;
            float trim=Mathf.Min(radius,Vector3.Distance(pts[i-1],pts[i])*.4f,Vector3.Distance(pts[i+1],pts[i])*.4f);
            if(Vector3.Dot(incoming,outgoing)>.995f){result.Add(pts[i]);continue;}
            var a=pts[i]-incoming*trim;var b=pts[i]+outgoing*trim;result.Add(a);
            for(int j=1;j<=16;j++){float t=j/16f;result.Add((1-t)*(1-t)*a+2*(1-t)*t*pts[i]+t*t*b);}
        }
        result.Add(pts.Last());return result;
    }
    public static Vector3[] Offset(IList<Vector3> path,float offset)
    {
        return path.Select((p,i)=>p+Vector3.Cross(Vector3.up,(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(i-1,0)]).normalized)*offset).ToArray();
    }
    public static GameObject Strip(string name,IList<Vector3> path,float left,float right,float height,Material mat,bool collision,bool sidewalk=false)
    {
        path=UrbanMapExpansion.Resample(path,.75f);
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();float distance=0;
        for(int i=0;i<path.Count;i++)
        {
            if(i>0)distance+=Vector3.Distance(path[i],path[i-1]);var n=Vector3.Cross(Vector3.up,(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(i-1,0)]).normalized);
            var a=path[i]+n*left;var b=path[i]+n*right;a.y=b.y=height;vertices.Add(a);vertices.Add(b);uv.Add(new Vector2(left*.3f,distance*.3f));uv.Add(new Vector2(right*.3f,distance*.3f));
            if(i>0)
            {
                bool pavement=sidewalk||name.Contains("curb");var middle=(vertices[i*2-2]+vertices[i*2-1]+a+b)*.25f;
                bool bay=pavement&&middle.x>27&&middle.x<49.5f&&middle.z>-84&&middle.z<-79.6f;
                bool junction=pavement&&roadPaths.Any(points=>Enumerable.Range(1,points.Length-1).Any(j=>{var delta=points[j]-points[j-1];float t=Mathf.Clamp01(Vector3.Dot(middle-points[j-1],delta)/delta.sqrMagnitude);var near=points[j-1]+delta*t;near.y=middle.y;return Vector3.Distance(middle,near)<HalfWidth+.04f;}));
                if(!junction&&!bay){int k=i*2;triangles.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});}
            }
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh=SaveMesh(name,mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if(collision){go.AddComponent<MeshCollider>().sharedMesh=mesh;go.AddComponent<UrbanRoadSurface>().sidewalk=sidewalk;}return go;
    }
    public static void Road(string name,IList<Vector3> path)
    {
        Strip(name+" asphalt",path,-HalfWidth,HalfWidth,RoadY,Asphalt,true);
        foreach(int side in new[]{-1,1})
        {
            float l=side<0?-6.7f:4.45f,r=side<0?-4.45f:6.7f;
            Strip(name+" sidewalk "+side,path,l,r,RoadY+.16f,Concrete,true,true);
            Strip(name+" curb "+side,path,side<0?-4.45f:4.2f,side<0?-4.2f:4.45f,RoadY+.11f,Concrete,false);
            Strip(name+" white edge "+side,path,side*3.9f-.05f,side*3.9f+.05f,RoadY+.012f,White,false);
        }
        Strip(name+" yellow centre",path,-.06f,.06f,RoadY+.012f,Yellow,false);
    }
    public static void Label(string name,string text,Vector3 position,Vector3 facing,float size,Color color,Transform parent=null)
    {
        var g=new GameObject(name,typeof(TextMeshPro));g.transform.SetParent(parent?parent:root,false);g.transform.position=position;g.transform.rotation=Quaternion.LookRotation(-facing.normalized,Vector3.up);
        var tmp=g.GetComponent<TextMeshPro>();tmp.font=TMP_Settings.defaultFontAsset;tmp.text=text;tmp.fontSize=size;tmp.color=color;tmp.alignment=TextAlignmentOptions.Center;tmp.enableWordWrapping=false;tmp.rectTransform.sizeDelta=new Vector2(12,4);
    }
    static GameObject Polygon(string name,int sides,float radius,float start,Material mat,Transform parent,float z)
    {
        var vertices=new List<Vector3>{new Vector3(0,0,z)};var triangles=new List<int>();for(int i=0;i<sides;i++){float a=(start+i*360f/sides)*Mathf.Deg2Rad;vertices.Add(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,z));}for(int i=0;i<sides;i++)triangles.AddRange(new[]{0,i+1,(i+1)%sides+1});
        var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh=SaveMesh(name,mesh);
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;return g;
    }
    public static GameObject Sign(string name,string text,Vector3 position,Vector3 approach,string kind="info")
    {
        var sign=new GameObject(name);sign.transform.SetParent(root,false);sign.transform.position=position;sign.transform.rotation=Quaternion.LookRotation(approach);
        Box("Galvanised post",position+Vector3.up*1.2f,new Vector3(.07f,2.4f,.07f),Mat("Sign steel",new Color(.45f,.48f,.5f)),true,sign.transform);
        var board=new GameObject("Reflective sign face");board.transform.SetParent(sign.transform,false);board.transform.localPosition=Vector3.up*2.5f;
        var red=Mat("Sign red",new Color(.75f,.025f,.02f),true);var ink=Mat("Sign black",new Color(.025f,.03f,.03f),true);
        Color letters=Color.black;float font=4;
        if(kind=="stop"){Polygon("Stop octagon",8,.8f,22.5f,White,board.transform,0);Polygon("Stop face",8,.74f,22.5f,red,board.transform,-.012f);letters=Color.white;}
        else if(kind=="yield"||kind=="warning"){Polygon("Triangle red "+kind,3,.95f,kind=="yield"?-90:90,red,board.transform,0);Polygon("Triangle white "+kind,3,.72f,kind=="yield"?-90:90,White,board.transform,-.012f);font=2.1f;}
        else if(kind=="speed"){Polygon("Speed circle red",40,.7f,0,red,board.transform,0);Polygon("Speed circle white",40,.57f,0,White,board.transform,-.012f);font=6;}
        else
        {
            var panel=Box("Sign board",board.transform.position,new Vector3(kind=="work"?2.4f:3,.85f,.05f),kind=="work"?Mat("Roadwork orange",new Color(1,.43f,.025f),true):Mat("Street green",new Color(.04f,.28f,.17f),true),false,board.transform);panel.transform.rotation=sign.transform.rotation;letters=kind=="work"?Color.black:Color.white;font=2.7f;
        }
        Label("Sign message",text,board.transform.position-sign.transform.forward*.06f,-approach,font,letters,board.transform);return sign;
    }
    public static void Crossing(string name,Vector3 centre,Vector3 travel)
    {
        var right=Vector3.Cross(Vector3.up,travel);for(int i=-4;i<=4;i++)
        {
            var g=Box(name+" zebra stripe",centre+right*(i*.82f)+Vector3.up*.014f,new Vector3(.42f,.012f,3.5f),White,false);g.transform.rotation=Quaternion.LookRotation(travel);
        }
        var line=Box(name+" stop line",centre-travel*5+Vector3.up*.016f,new Vector3(3.5f,.016f,.3f),White,false);line.transform.rotation=Quaternion.LookRotation(travel);
    }
    public static void Shop(string name,Vector3 position,Vector3 facing,int style)
    {
        var colours=new[]{new Color(.73f,.68f,.55f),new Color(.56f,.67f,.65f),new Color(.72f,.55f,.42f),new Color(.78f,.75f,.65f)};
        var shop=new GameObject(name);shop.transform.SetParent(root,false);shop.transform.position=position;shop.transform.rotation=Quaternion.LookRotation(facing);
        var wall=Box("Plastered shop",position+Vector3.up*3,new Vector3(10,6,8),Mat("Plaster "+style,colours[style%4]),true,shop.transform);wall.transform.rotation=shop.transform.rotation;
        var roof=Box("Corrugated roof",position+Vector3.up*6.15f,new Vector3(10.8f,.24f,9),Mat("Weathered roof",new Color(.28f,.31f,.32f)),true,shop.transform);roof.transform.rotation=shop.transform.rotation;
        var front=position+facing*4.1f;
        var shutter=Box("Roll-up storefront",front+Vector3.up*1.55f,new Vector3(7,2.8f,.12f),Mat("Shop shutter",new Color(.31f,.38f,.38f)),true,shop.transform);shutter.transform.rotation=shop.transform.rotation;
        for(int i=0;i<12;i++){var slat=Box("Shutter seam",front+facing*.08f+Vector3.up*(.28f+i*.22f),new Vector3(7,.025f,.035f),Mat("Dark metal",new Color(.17f,.23f,.23f)),false,shop.transform);slat.transform.rotation=shop.transform.rotation;}
        var board=Box("Store sign",front+Vector3.up*4.1f,new Vector3(9,1.1f,.1f),Mat("Local sign blue",new Color(.06f,.23f,.36f)),false,shop.transform);board.transform.rotation=shop.transform.rotation;
        Label("Store name",name,front+facing*.12f+Vector3.up*4.1f,facing,5,Color.white,shop.transform);
        var awning=Box("Shade awning",front+facing*.85f+Vector3.up*3.15f,new Vector3(10,.12f,1.8f),Mat("Awning cream",new Color(.75f,.67f,.46f)),false,shop.transform);awning.transform.rotation=shop.transform.rotation;
        for(int i=-4;i<=4;i++){var ridge=Box("Roof rib",position+shop.transform.right*i*1.15f+Vector3.up*6.3f,new Vector3(.035f,.08f,9),Mat("Roof ribs",new Color(.42f,.45f,.45f)),false,shop.transform);ridge.transform.rotation=shop.transform.rotation;}
    }
    // Clip the unused outer road/sidewalk tails while preserving all current
    // scenario streets. Meshes are copied to new assets; original meshes remain.
    struct Vertex {public Vector3 local,world,normal;public Vector2 uv,uv2;public Vector4 tangent;public Color color;public static Vertex Lerp(Vertex a,Vertex b,float t)=>new Vertex{local=Vector3.Lerp(a.local,b.local,t),world=Vector3.Lerp(a.world,b.world,t),normal=Vector3.Lerp(a.normal,b.normal,t),uv=Vector2.Lerp(a.uv,b.uv,t),uv2=Vector2.Lerp(a.uv2,b.uv2,t),tangent=Vector4.Lerp(a.tangent,b.tangent,t),color=Color.Lerp(a.color,b.color,t)};}
    public static void TrimOriginal(MeshFilter filter)
    {
        var source=filter.sharedMesh;if(!source)return;
        if(source.name.StartsWith("Retained city mesh")){var match=System.Text.RegularExpressions.Regex.Match(source.name,"[0-9a-f]{32}");if(match.Success){var original=AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(match.Value));if(original)source=original;}}
        var verts=source.vertices;var normals=source.normals;var uv=source.uv;var uv2=source.uv2;var tangents=source.tangents;var colors=source.colors;var outUV2=new List<Vector2>();var outTangents=new List<Vector4>();var outColors=new List<Color>();var outV=new List<Vector3>();var outN=new List<Vector3>();var outUV=new List<Vector2>();var submeshes=new List<int[]>();
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            var triangles=source.GetTriangles(sub);var output=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                var polygon=new List<Vertex>();for(int j=0;j<3;j++){int k=triangles[i+j];polygon.Add(new Vertex{local=verts[k],world=filter.transform.TransformPoint(verts[k]),normal=normals.Length>k?normals[k]:Vector3.up,uv=uv.Length>k?uv[k]:Vector2.zero,uv2=uv2.Length>k?uv2[k]:Vector2.zero,tangent=tangents.Length>k?tangents[k]:new Vector4(1,0,0,1),color=colors.Length>k?colors[k]:Color.white});}
                foreach(var plane in new[]{new Vector3(1,0,330),new Vector3(-1,0,-15),new Vector3(0,1,300),new Vector3(0,-1,-15)})
                {
                    var clipped=new List<Vertex>();if(polygon.Count==0)break;
                    for(int j=0;j<polygon.Count;j++){var a=polygon[j];var b=polygon[(j+1)%polygon.Count];float da=plane.x*a.world.x+plane.y*a.world.z+plane.z,db=plane.x*b.world.x+plane.y*b.world.z+plane.z;if(da>=0)clipped.Add(a);if((da>=0)!=(db>=0))clipped.Add(Vertex.Lerp(a,b,da/(da-db)));}polygon=clipped;
                }
                if(polygon.Count<3)continue;int first=outV.Count;foreach(var v in polygon){outV.Add(v.local);outN.Add(v.normal);outUV.Add(v.uv);outUV2.Add(v.uv2);outTangents.Add(v.tangent);outColors.Add(v.color);}for(int j=1;j<polygon.Count-1;j++)output.AddRange(new[]{first,first+j,first+j+1});
            }
            submeshes.Add(output.ToArray());
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(outV);mesh.SetNormals(outN);mesh.SetUVs(0,outUV);if(uv2.Length>0)mesh.SetUVs(1,outUV2);if(tangents.Length>0)mesh.SetTangents(outTangents);if(colors.Length>0)mesh.SetColors(outColors);mesh.subMeshCount=submeshes.Count;for(int i=0;i<submeshes.Count;i++)mesh.SetTriangles(submeshes[i],i);
        var guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));mesh=SaveMesh("Retained city mesh "+guid+" "+Mathf.RoundToInt(filter.transform.position.x*100)+"_"+Mathf.RoundToInt(filter.transform.position.z*100)+"_"+filter.name.Replace("/","_"),mesh);filter.sharedMesh=mesh;var collider=filter.GetComponent<MeshCollider>();if(collider)collider.sharedMesh=mesh;
    }
}
