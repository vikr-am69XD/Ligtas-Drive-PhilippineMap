using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class CarAIController : MonoBehaviour
{
	[Header("Wheels")]
	public Transform frontRight;

	public Transform frontLeft;

	public Transform rearRight;

	public Transform rearLeft;

	public WheelCollider frontRightCollider;

	public WheelCollider frontLeftCollider;

	public WheelCollider rearRightCollider;

	public WheelCollider rearLeftCollider;

	[Header("Checkpoints And Detections")]
	[Tooltip("The checkpoint transform that the ai checks for. Every time the car enters a checkpoint, this variable changes to the next connected checkpoint to it, or will choose one randomly if it haves multiple checkpoints connected.")]
	public Transform nextCheckpoint;

	[Tooltip("A list of the positions where the ai will shoot rays that will detect objects. Placing them inside of the car's collider is ideal.")]
	public List<Transform> checks = new List<Transform> { null };

	[Tooltip("If its true, the AI will check for checkpoints.")]
	public bool CheckPointSearch = true;

	[Tooltip("If its true, it means an object is in front of the car.")]
	public bool objectDetected;

	[Tooltip("If its true, the vehicle will be controlled by the ai.")]
	public bool isCarControlledByAI = true;

	[Tooltip("Layers seen by the car. If you uncheck a layer the car won't react to objects from that layer.")]
	public LayerMask seenLayers = -1;

	[Header("Car Settings")]
	[Tooltip("The speed of the vehicle measured in km/h. This is only for reading, changing it won't affect the speed of the car.")]
	public int kmh;

	[Tooltip("The speed limit applied to the ai to drive the car in km/h.")]
	public int speedLimit;

	[Tooltip("Distance to keep away from other objects.")]
	public float distanceFromObjects = 2f;

	[Tooltip("The number of km/h that the car will go above/under the speed limit. For example 0=it will respect the speed limit, 10=it will go with 10 km/h above the speed limit, -10=it will go with 10 km/h below the speed limit.")]
	public int recklessnessThreshold;

	[Tooltip("If true the car will despawn if it flips over on the Z axis.")]
	public bool despawnForFlippingOver = true;

	[Tooltip("If true the car will switch to taxi mode, meaning that using the TaxiScript, it will go from a start checkpoint to an end checkpoint. These checkpoints need to be connected in a checkpoint network.")]
	public bool taxiMode;

	[Tooltip("Acceleration threshold.")]
	public float acceleration = 100f;

	[Tooltip("Breaking threshold. Tip: make it bigger than the acceleration threshold so that the car can break faster.")]
	public float breaking = 1000f;

	private Stopwatch stopwatch = new Stopwatch();

	private Vector3 lastPos;

	private float steerAngle;

	private bool flipOverCheck;

	private readonly HashSet<IntersectionStopPoint> signalStops = new HashSet<IntersectionStopPoint>();

	private void FixedUpdate()
	{
		WheelUpdate(frontRight, frontRightCollider);
		WheelUpdate(frontLeft, frontLeftCollider);
		WheelUpdate(rearRight, rearRightCollider);
		WheelUpdate(rearLeft, rearLeftCollider);
		CalculateKMH();
		SearchForCheckpoints();
		Rigidbody component = GetComponent<Rigidbody>();
		signalStops.RemoveWhere((IntersectionStopPoint point) => point == null || !point.OverlapsVehicle(base.transform));
		if (component != null && isCarControlledByAI)
		{
			foreach (IntersectionStopPoint signalStop in signalStops)
			{
				if (signalStop != null && signalStop.ShouldStop(base.transform.position, component.linearVelocity) && signalStop.DistanceToStopLine(base.transform.position) <= component.linearVelocity.sqrMagnitude / 5f + 4f)
				{
					Accelerate(0f);
					Break(breaking);
					break;
				}
			}
		}
		if (despawnForFlippingOver && !flipOverCheck)
		{
			flipOverCheck = true;
			StartCoroutine(CheckForFlippingOver());
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		IntersectionStopPoint component = other.GetComponent<IntersectionStopPoint>();
		if (component != null)
		{
			signalStops.Add(component);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		IntersectionStopPoint component = other.GetComponent<IntersectionStopPoint>();
		if (component != null && !component.OverlapsVehicle(base.transform))
		{
			signalStops.Remove(component);
		}
	}

	private IEnumerator CheckForFlippingOver()
	{
		bool deleteCar = isCarFlipedOver();
		if (deleteCar)
		{
			for (int i = 0; i < 10; i++)
			{
				if (!isCarFlipedOver())
				{
					deleteCar = false;
				}
				yield return new WaitForSeconds(1f);
			}
			if (deleteCar)
			{
				UnityEngine.Debug.Log("Car " + base.gameObject.name + " destroyed for flipping over.");
				Object.Destroy(base.gameObject);
			}
		}
		yield return new WaitForSeconds(10f);
		flipOverCheck = false;
		yield return null;
	}

	private bool isCarFlipedOver()
	{
		if (base.transform.rotation.eulerAngles.z > 30f || base.transform.rotation.eulerAngles.z < -30f)
		{
			return true;
		}
		return false;
	}

	private void WheelUpdate(Transform transform, WheelCollider collider)
	{
		collider.GetWorldPose(out var pos, out var quat);
		transform.position = pos;
		transform.rotation = quat;
	}

	public void Accelerate(float value)
	{
		frontRightCollider.motorTorque = value;
		frontLeftCollider.motorTorque = value;
	}

	public void Break(float value)
	{
		frontRightCollider.brakeTorque = value;
		frontLeftCollider.brakeTorque = value;
		rearRightCollider.brakeTorque = value;
		rearLeftCollider.brakeTorque = value;
	}

	public void Turn(float angle)
	{
		frontRightCollider.steerAngle = angle;
		frontLeftCollider.steerAngle = angle;
	}

	private void CalculateKMH()
	{
		if (stopwatch.IsRunning)
		{
			stopwatch.Stop();
			float magnitude = (base.transform.position - lastPos).magnitude;
			float num = (float)stopwatch.Elapsed.Milliseconds / 1000f;
			kmh = (int)(3600f * magnitude / num / 1000f);
			lastPos = base.transform.position;
			stopwatch.Reset();
			stopwatch.Start();
		}
		else
		{
			lastPos = base.transform.position;
			stopwatch.Reset();
			stopwatch.Start();
		}
	}

	public void SetSpeed(int speedLimit)
	{
		if (kmh > speedLimit)
		{
			Break(breaking);
			Accelerate(0f);
		}
		else if (kmh < speedLimit)
		{
			Accelerate(acceleration);
			Break(0f);
		}
	}

	private void SearchForCheckpoints()
	{
		if (!CheckPointSearch || !isCarControlledByAI)
		{
			return;
		}
		Vector3 vector = base.transform.InverseTransformPoint(nextCheckpoint.position);
		steerAngle = vector.x / vector.magnitude;
		float f = vector.y / vector.magnitude;
		steerAngle = Mathf.Asin(steerAngle) * 180f / 3.14f;
		f = Mathf.Asin(f) * 180f / 3.14f;
		Turn(steerAngle);
		float maxDistance = (float)(kmh * kmh) / 100f + distanceFromObjects;
		RaycastHit hitInfo = default;
		int num = 0;
		for (int i = 0; i < checks.Count; i++)
		{
			checks[i].localRotation = Quaternion.Euler(0f - f, steerAngle, 0f);
			if (Physics.Raycast(checks[i].position, checks[i].forward, out hitInfo, maxDistance, seenLayers, QueryTriggerInteraction.Ignore))
			{
				num++;
			}
		}
		if (num > 0)
		{
			SetSpeed(0);
			objectDetected = true;
			return;
		}
		objectDetected = false;
		int num2 = speedLimit + recklessnessThreshold;
		if (speedLimit == 0)
		{
			num2 = 0;
		}
		if (num2 == 0)
		{
			num2 = speedLimit;
		}
		SetSpeed(num2);
	}
}
