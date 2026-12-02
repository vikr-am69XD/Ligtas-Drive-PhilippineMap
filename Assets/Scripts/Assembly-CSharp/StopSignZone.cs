using System.Collections.Generic;using UnityEngine;
[RequireComponent(typeof(BoxCollider))]public class StopSignZone:MonoBehaviour{
public float requiredStopTime=2f;public float stoppedSpeedThreshold=.5f;public bool isLastZone;public Vector3 approachDirection=Vector3.forward;public Vector3 stopLine;public bool explicitStopLine;
PrometeoCarController currentCar;float stopTimer;bool carInside,hasScored,stoppedCorrectly;readonly HashSet<Collider> contacts=new HashSet<Collider>();
public Vector3 LinePosition=>explicitStopLine?stopLine:transform.TransformPoint(GetComponent<BoxCollider>().center+Vector3.forward*GetComponent<BoxCollider>().size.z*.5f);
void OnTriggerEnter(Collider other){Track(other);}void OnTriggerStay(Collider other){Track(other);}
void Track(Collider other){if(other.isTrigger)return;var car=other.GetComponentInParent<PrometeoCarController>();if(!car||car.isNPC||Vector3.Dot(car.transform.forward,approachDirection)<.5f)return;if(currentCar&&currentCar!=car)return;contacts.Add(other);if(!carInside){currentCar=car;carInside=true;stopTimer=0;hasScored=stoppedCorrectly=false;}}
void OnTriggerExit(Collider other){contacts.Remove(other);if(contacts.Count==0){currentCar=null;carInside=false;}}
void Update(){Evaluate(Time.deltaTime);}
public void Evaluate(float delta){if(!carInside||!currentCar||hasScored||Time.timeScale<=0||SceneTransition.IsLoading)return;float front=DrivingAssessmentGeometry.FrontDistance(currentCar,LinePosition,approachDirection);if(front<=.15f&&front>=-12){if(DrivingAssessmentGeometry.SpeedKph(currentCar)<=stoppedSpeedThreshold)stopTimer+=delta;else stopTimer=0;if(stopTimer>=requiredStopTime)stoppedCorrectly=true;}if(front>.15f&&Vector3.Dot(currentCar.transform.forward,approachDirection)>.5f){hasScored=true;if(RuleBasedAI.Instance){RuleBasedAI.Instance.ReportStopSign(stoppedCorrectly);if(isLastZone)RuleBasedAI.Instance.ShowResults();}}}
void OnDisable(){contacts.Clear();currentCar=null;carInside=hasScored=stoppedCorrectly=false;stopTimer=0;}
}