using UnityEngine;

public class SteeringWheel : MonoBehaviour
{
	public WheelCollider frontLeftWheel;

	public float maxSteeringWheelRotation = 450f;

	public bool invertRotation;

	public float smoothSpeed = 10f;

	private Quaternion startRotation;

	private float targetRotationZ;

	private float currentRotationZ;

	private void Start()
	{
		startRotation = base.transform.localRotation;
	}

	private void Update()
	{
		float num = frontLeftWheel.steerAngle / 30f;
		targetRotationZ = num * maxSteeringWheelRotation * (invertRotation ? (-1f) : 1f);
		currentRotationZ = Mathf.Lerp(currentRotationZ, targetRotationZ, Time.deltaTime * smoothSpeed);
		base.transform.localRotation = startRotation * Quaternion.Euler(0f, 0f, currentRotationZ);
	}
}
