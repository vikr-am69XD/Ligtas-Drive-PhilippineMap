using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
public static class ConnectedSidewalkPatrol {
 public static bool Valid(Vector3[] points){if(points==null||points.Length<2)return false;for(int i=1;i<points.Length;i++){if(!NavMesh.SamplePosition(points[i-1],out var a,.85f,1)||!NavMesh.SamplePosition(points[i],out var b,.85f,1))return false;var path=new NavMeshPath();if(!NavMesh.CalculatePath(a.position,b.position,1,path)||path.status!=NavMeshPathStatus.PathComplete)return false;}return true;}
 public static bool Repair(SidewalkPedestrian walker){if(!NavMesh.SamplePosition(walker.transform.position,out var origin,3,1)||!PedestrianSidewalkSurface.Contains(origin.position)||!PedestrianSidewalkSurface.Clearance(origin.position))return false;var candidates=new List<Vector3>();if(walker.sidewalkPoints!=null)candidates.AddRange(walker.sidewalkPoints);for(int radius=6;radius<=24;radius+=6)for(int angle=0;angle<16;angle++)candidates.Add(origin.position+new Vector3(Mathf.Cos(angle*Mathf.PI/8),0,Mathf.Sin(angle*Mathf.PI/8))*radius);Vector3[] best=null;float longest=1;
 foreach(var target in candidates){if(!NavMesh.SamplePosition(target,out var goal,2,1))continue;var path=new NavMeshPath();if(!NavMesh.CalculatePath(origin.position,goal.position,1,path)||path.corners.Length<2)continue;var endpoint=path.corners.Last();var complete=new NavMeshPath();if(!NavMesh.CalculatePath(origin.position,endpoint,1,complete)||complete.status!=NavMeshPathStatus.PathComplete)continue;var points=new List<Vector3>();bool safe=true;float length=0;for(int i=0;i<complete.corners.Length;i++){var p=complete.corners[i];if(!PedestrianGrounding.TryGround(p,out var ground)){safe=false;break;}p.y=ground.point.y+.012f;if(!PedestrianSidewalkSurface.Contains(p)||!PedestrianSidewalkSurface.Clearance(p)){safe=false;break;}if(i>0){if(!PedestrianSidewalkSurface.Segment(points.Last(),p)){safe=false;break;}length+=Vector3.Distance(points.Last(),p);}points.Add(p);}if(safe&&length>longest&&length<50){best=points.ToArray();longest=length;}}
 if(best==null)return false;walker.sidewalkPoints=best;walker.transform.position=best[0];return Valid(best);}
}
