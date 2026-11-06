using System.Linq;
using UnityEngine;
[DefaultExecutionOrder(500)]
[RequireComponent(typeof(PlayerOnlyBoundary),typeof(BoxCollider))]
public class ServiceAccessGate : MonoBehaviour {
 public Transform leftArm,rightArm;public float openingDistance=20;public float halfRoadWidth=8;public float blockingWidth=40;
 float nextScan,lastHint=-100;bool open;PrometeoCarController player;
 void Awake(){gameObject.layer=PlayerOnlyBoundary.BoundaryLayer;PlayerOnlyBoundary.ConfigureLayers();}
 void Update(){if(Time.time>=nextScan){nextScan=Time.time+.2f;var cars=FindObjectsByType<PrometeoCarController>(FindObjectsSortMode.None);player=cars.FirstOrDefault(c=>!c.isNPC);var npcs=cars.Where(c=>c.isNPC).Select(c=>c.transform).Concat(FindObjectsByType<NPCCarController>(FindObjectsSortMode.None).Where(n=>!n.GetComponentInParent<PrometeoCarController>()||n.GetComponentInParent<PrometeoCarController>().isNPC).Select(n=>n.transform)).Distinct();open=npcs.Any(c=>{var p=transform.InverseTransformPoint(c.position);return Mathf.Abs(p.z)<openingDistance&&Mathf.Abs(p.x)<halfRoadWidth+3;});}Animate(leftArm,1);Animate(rightArm,-1);}
 void Animate(Transform arm,int sign){if(arm)arm.localRotation=Quaternion.RotateTowards(arm.localRotation,Quaternion.Euler(0,0,open?sign*82:0),110*Time.deltaTime);}
 void FixedUpdate(){if(!player)return;var local=transform.InverseTransformPoint(player.transform.position);if(local.z < -3||local.z>2||Mathf.Abs(local.x)>blockingWidth*.5f||local.y>5)return;var body=player.GetComponent<Rigidbody>();if(!body)return;float outward=Vector3.Dot(body.linearVelocity,transform.forward);if(outward>0){body.linearVelocity-=transform.forward*outward;local.z=-3;body.position=transform.TransformPoint(local);Hint();}}
 void OnCollisionEnter(Collision contact){var car=contact.collider.GetComponentInParent<PrometeoCarController>();if(car&&!car.isNPC)Hint();}
 void Hint(){if(Time.unscaledTime-lastHint<8)return;lastHint=Time.unscaledTime;var feedback=FindFirstObjectByType<ViolationUI>();if(feedback)feedback.ShowMessage("Service road closed. Follow the flat cyan chevrons.",new Color(1,.85f,.35f));}
 public bool IsOpen=>open;
}


