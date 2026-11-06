using UnityEngine;
public class SteeringWheel : MonoBehaviour {
 public WheelCollider frontLeftWheel;
 public float maxSteeringWheelRotation=450f;
 public bool invertRotation;
 public float smoothSpeed=10f;
 Quaternion startRotation; float currentRotationZ, velocity;
 void Start(){startRotation=transform.localRotation;}
 void LateUpdate(){if(!frontLeftWheel||Time.deltaTime<=0)return;Step(frontLeftWheel.steerAngle,Time.deltaTime);}
 public void Step(float roadWheelAngle,float delta){
  float target=Mathf.Clamp(roadWheelAngle/30f,-1f,1f)*maxSteeringWheelRotation*(invertRotation?-1:1);
  if(Mathf.Abs(target)<.1f)target=0;
  currentRotationZ=Mathf.SmoothDamp(currentRotationZ,target,ref velocity,1f/Mathf.Max(1,smoothSpeed),Mathf.Infinity,delta);
  if(Mathf.Abs(currentRotationZ)<.02f&&target==0){currentRotationZ=0;velocity=0;}
  transform.localRotation=startRotation*Quaternion.AngleAxis(currentRotationZ,Vector3.forward);
 }
}
