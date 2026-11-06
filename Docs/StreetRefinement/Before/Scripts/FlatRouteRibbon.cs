using System.Collections.Generic;
using UnityEngine;
public class FlatRouteRibbon : MonoBehaviour {
 public Vector3[] points;public Mesh fullRoute;public float width=.18f;Mesh runtime;int checkpoint=-999;
 void OnEnable(){GetComponent<MeshFilter>().sharedMesh=fullRoute;checkpoint=-999;}
 void LateUpdate(){if(!Application.isPlaying||!RouteManager.Instance)return;int next=RouteManager.Instance.CurrentCheckpoint;if(next==checkpoint)return;checkpoint=next;float start=Mathf.Max(0,(next-1)*20-6);if(runtime)Destroy(runtime);runtime=Build(points,width,start,start+140);GetComponent<MeshFilter>().sharedMesh=runtime;}
 void OnDestroy(){if(runtime)Destroy(runtime);}
 public static Vector3 At(Vector3[] points,float arc){for(int i=1;i<points.Length;i++){float length=Vector3.Distance(points[i-1],points[i]);if(arc<=length)return Vector3.Lerp(points[i-1],points[i],length>.0001f?arc/length:0);arc-=length;}return points[points.Length-1];}
 public static Mesh Build(Vector3[] points,float width,float start=0,float end=float.MaxValue){var samples=new List<Vector3>();float travelled=0;for(int i=1;i<points.Length;i++){float length=Vector3.Distance(points[i-1],points[i]);if(length<.0001f)continue;if(travelled+length>=start&&travelled<=end){if(samples.Count==0)samples.Add(Vector3.Lerp(points[i-1],points[i],Mathf.Clamp01((start-travelled)/length)));var endpoint=Vector3.Lerp(points[i-1],points[i],Mathf.Clamp01((end-travelled)/length));if((endpoint-samples[samples.Count-1]).sqrMagnitude>.000001f)samples.Add(endpoint);}travelled+=length;if(travelled>=end)break;}if(samples.Count==0)samples.Add(points[points.Length-1]);var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();for(int i=0;i<samples.Count;i++){var dir=samples[Mathf.Min(i+1,samples.Count-1)]-samples[Mathf.Max(0,i-1)];dir.y=0;var n=Vector3.Cross(Vector3.up,dir.normalized)*width*.5f;vertices.Add(samples[i]-n);vertices.Add(samples[i]+n);uv.Add(new Vector2(0,i));uv.Add(new Vector2(1,i));if(i>0){int k=i*2;triangles.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});}}var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,name="Flat continuous route strip"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
}


