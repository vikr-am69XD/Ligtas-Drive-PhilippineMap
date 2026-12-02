using UnityEngine;
[RequireComponent(typeof(BoxCollider))]public class TrafficLightViolationTrigger:MonoBehaviour{
public IntersectionStopPoint linkedStopPoint;public ViolationUI feedback;
void OnTriggerEnter(Collider other){Check(other);}void OnTriggerStay(Collider other){Check(other);}void Check(Collider other){if(other.isTrigger||!linkedStopPoint)return;var car=other.GetComponentInParent<PrometeoCarController>();if(!car||car.isNPC)return;var assessment=linkedStopPoint.GetComponent<TrafficLightAssessment>();if(assessment)assessment.AssessCrossing(car);}
}