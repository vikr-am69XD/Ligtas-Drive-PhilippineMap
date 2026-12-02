using System.Collections.Generic;
using UnityEngine;
public class FlatRouteRibbon : MonoBehaviour {
 public Vector3[] points;public Mesh fullRoute;public float width=.18f;Mesh runtime;int checkpoint=-999;
 void OnEnable(){GetComponent<MeshFilter>().sharedMesh=fullRoute;checkpoint=-999;}
 void LateUpdate(){if(!Application.isPlaying||!RouteManager.Instance)return;int next=RouteManager.Instance.CurrentCheckpoint;if(next==checkpoint)return;checkpoint=next;float start=Mathf.Max(0,(next-1)*20-6);if(runtime)Destroy(runtime);runtime=Build(points,width,start,start+140);GetComponent<MeshFilter>().sharedMesh=runtime;}
 void OnDestroy(){if(runtime)Destroy(runtime);}
 public static Vector3 At(Vector3[] points,float arc){for(int i=1;i<points.Length;i++){float length=Vector3.Distance(points[i-1],points[i]);if(arc<=length)return Vector3.Lerp(points[i-1],points[i],length>.0001f?arc/length:0);arc-=length;}return points[points.Length-1];}
 public static Mesh Build(Vector3[] points,float width,float start=0,float end=float.MaxValue){
  var vertices=new List<Vector3>();var triangles=new List<int>();float arc=0,next=Mathf.Ceil(start/4f)*4f;int segment=1;
  while(segment<points.Length&&next<=end){float len=Vector3.Distance(points[segment-1],points[segment]);if(len<.0001f){segment++;continue;}if(next>arc+len){arc+=len;segment++;continue;}
   var center=Vector3.Lerp(points[segment-1],points[segment],Mathf.Clamp01((next-arc)/len));var direction=points[segment]-points[segment-1];direction.y=0;direction.Normalize();var side=Vector3.Cross(Vector3.up,direction);float scale=Mathf.Max(.95f,width);int k=vertices.Count;
   foreach(var v in new[]{new Vector2(-.6f,-.5f),new Vector2(0,.15f),new Vector2(.6f,-.5f),new Vector2(.6f,0),new Vector2(0,.65f),new Vector2(-.6f,0)})vertices.Add(center+(side*v.x+direction*v.y)*scale);
   triangles.AddRange(new[]{k,k+4,k+1,k,k+5,k+4,k+1,k+3,k+2,k+1,k+4,k+3});next+=4f;
  }
  var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,name="Flat directional route chevrons"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
}
