using System.Collections.Generic;
using UnityEngine;

public class NPCCarController : MonoBehaviour
{
	public enum DrivingProfile
	{
		Cautious = 0,
		Normal = 1,
		Aggressive = 2
	}

	[Header("Profile")]
	public DrivingProfile profile = DrivingProfile.Normal;

	[Tooltip("Lane-constrained ambient traffic uses RoadTrafficDriver with this controller's driving profile.")]
	public bool roadTrafficMode;

	[Header("Waypoints")]
	public List<Transform> waypoints = new List<Transform>();

	public bool loopWaypoints = true;

	public float waypointReachRadius = 4f;

	[Header("Detection")]
	public float detectionRange = 20f;

	public float emergencyBrakeDistance = 10f;

	public float sideDetectionRange = 8f;

	public float sphereRadius = 1.5f;

	public LayerMask obstacleLayers;

	[Header("Speed")]
	public float targetSpeedKph = 30f;

	private PrometeoCarController car;

	private Rigidbody rb;

	private int currentWaypointIndex;

	private float obstacleDistance = 999f;

	private float leftObstacleDistance = 999f;

	private float rightObstacleDistance = 999f;

	private IntersectionStopPoint currentStopPoint;

	private readonly HashSet<Collider> stopColliders = new HashSet<Collider>();

	private void Start()
	{
		car = GetComponent<PrometeoCarController>();
		rb = GetComponent<Rigidbody>();
		if (car == null)
		{
			Debug.LogError("No PrometeoCarController found.");
			base.enabled = false;
		}
		else
		{
			ApplyProfile();
		}
	}

	private void Update()
	{
		if (!roadTrafficMode)
		{
			if (currentStopPoint != null && !currentStopPoint.OverlapsVehicle(base.transform))
			{
				currentStopPoint = null;
				stopColliders.Clear();
				car.ReleaseBrakes();
			}
			if (waypoints != null && waypoints.Count != 0)
			{
				DetectObstaclesAhead();
				Navigate();
			}
		}
	}

	private void ApplyProfile()
	{
		switch (profile)
		{
		case DrivingProfile.Cautious:
			targetSpeedKph = Mathf.Min(targetSpeedKph, 25f);
			car.accelerationMultiplier = 1;
			car.brakeForce = 500;
			car.steeringSpeed = 0.3f;
			break;
		case DrivingProfile.Normal:
			car.accelerationMultiplier = 2;
			car.brakeForce = 350;
			car.steeringSpeed = 0.5f;
			break;
		case DrivingProfile.Aggressive:
			targetSpeedKph = Mathf.Min(targetSpeedKph * 1.3f, 80f);
			car.accelerationMultiplier = 4;
			car.brakeForce = 250;
			car.steeringSpeed = 0.7f;
			break;
		}
	}

	private void DetectObstaclesAhead()
	{
		Vector3 vector = base.transform.forward;
		if (waypoints != null && waypoints.Count > 0 && waypoints[currentWaypointIndex] != null)
		{
			Vector3 vector2 = waypoints[currentWaypointIndex].position - base.transform.position;
			vector2.y = 0f;
			if (vector2.magnitude > 0.1f)
			{
				vector = vector2.normalized;
			}
		}
		Vector3 vector3 = base.transform.position + vector * 2.5f + Vector3.up * 0.5f;
		obstacleDistance = (Physics.SphereCast(vector3, sphereRadius, vector, out var hitInfo, detectionRange, obstacleLayers) ? hitInfo.distance : detectionRange);
		obstacleDistance = Mathf.Min(obstacleDistance, NpcVehicleSafety.Clearance(base.transform, rb.position, rb.rotation, Mathf.Max(detectionRange, rb.linearVelocity.sqrMagnitude / 6f + 5f)));
		Vector3 vector4 = Quaternion.Euler(0f, -20f, 0f) * vector;
		leftObstacleDistance = (Physics.Raycast(vector3, vector4, out hitInfo, sideDetectionRange, obstacleLayers) ? hitInfo.distance : sideDetectionRange);
		Vector3 vector5 = Quaternion.Euler(0f, 20f, 0f) * vector;
		rightObstacleDistance = (Physics.Raycast(vector3, vector5, out hitInfo, sideDetectionRange, obstacleLayers) ? hitInfo.distance : sideDetectionRange);
		Debug.DrawRay(vector3, vector * detectionRange, (obstacleDistance < emergencyBrakeDistance) ? Color.red : Color.green);
		Debug.DrawRay(vector3, vector4 * sideDetectionRange, (leftObstacleDistance < 6f) ? Color.red : Color.yellow);
		Debug.DrawRay(vector3, vector5 * sideDetectionRange, (rightObstacleDistance < 6f) ? Color.red : Color.yellow);
	}

	private void Navigate()
	{
		Transform transform = waypoints[currentWaypointIndex];
		float num = Vector3.Distance(base.transform.position, transform.position);
		if (num < waypointReachRadius)
		{
			AdvanceWaypoint();
			return;
		}
		Vector3 normalized = (transform.position - base.transform.position).normalized;
		float num2 = Vector3.Angle(base.transform.forward, normalized);
		bool isLeft = Vector3.Cross(base.transform.forward, normalized).y < 0f;
		if (currentStopPoint != null && currentStopPoint.ShouldStop(base.transform.position, rb.linearVelocity) && currentStopPoint.DistanceToStopLine(base.transform.position) <= rb.linearVelocity.sqrMagnitude / 5f + 4f)
		{
			car.ThrottleOff();
			car.Brakes();
			ApplySteering(FuzzyLogic.GetSteer(num2, isLeft));
			return;
		}
		if (obstacleDistance < Mathf.Max(emergencyBrakeDistance, rb.linearVelocity.sqrMagnitude / 6f + 2f))
		{
			car.ThrottleOff();
			car.Brakes();
			ApplySteering(FuzzyLogic.GetSteer(num2, isLeft));
			return;
		}
		float num3 = ((num2 > 60f) ? 8f : ((num2 > 40f) ? 15f : ((!(num2 > 25f)) ? targetSpeedKph : 22f)));
		if (currentWaypointIndex + 1 < waypoints.Count)
		{
			Vector3 normalized2 = (waypoints[currentWaypointIndex + 1].position - transform.position).normalized;
			float num4 = Vector3.Angle(normalized, normalized2);
			if (num4 > 20f && num < 18f)
			{
				float b = ((num4 > 60f) ? 8f : ((!(num4 > 40f)) ? 22f : 15f));
				num3 = Mathf.Min(num3, b);
			}
		}
		if (Mathf.Abs(car.carSpeed) > num3)
		{
			car.ThrottleOff();
			car.Brakes();
			ApplySteering(FuzzyLogic.GetSteer(num2, isLeft));
		}
		else
		{
			float speedRatio = Mathf.Abs(car.carSpeed) / Mathf.Max(num3, 1f);
			float throttle = FuzzyLogic.GetThrottle(obstacleDistance, speedRatio, num2);
			float steer = FuzzyLogic.GetSteer(num2, isLeft);
			ApplyThrottle(throttle);
			ApplySteering(steer);
		}
	}

	private void ApplyThrottle(float throttleOutput)
	{
		if (throttleOutput < -0.3f)
		{
			car.ThrottleOff();
			car.Brakes();
			return;
		}
		if (throttleOutput < 0.1f)
		{
			car.ThrottleOff();
			car.ReleaseBrakes();
			return;
		}
		car.frontLeftCollider.brakeTorque = 0f;
		car.frontRightCollider.brakeTorque = 0f;
		car.rearLeftCollider.brakeTorque = 0f;
		car.rearRightCollider.brakeTorque = 0f;
		car.GoForward();
	}

	private void ApplySteering(float steerOutput)
	{
		bool flag = leftObstacleDistance < 6f;
		bool flag2 = rightObstacleDistance < 6f;
		if (flag && !flag2)
		{
			car.TurnRight();
			return;
		}
		if (flag2 && !flag)
		{
			car.TurnLeft();
			return;
		}
		if (steerOutput < -0.25f)
		{
			car.TurnLeft();
			return;
		}
		if (steerOutput > 0.25f)
		{
			car.TurnRight();
			return;
		}
		car.ResetSteeringAngle();
		car.frontLeftCollider.steerAngle = Mathf.Lerp(car.frontLeftCollider.steerAngle, 0f, Time.deltaTime * 8f);
		car.frontRightCollider.steerAngle = Mathf.Lerp(car.frontRightCollider.steerAngle, 0f, Time.deltaTime * 8f);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!roadTrafficMode)
		{
			IntersectionStopPoint componentInParent = other.GetComponentInParent<IntersectionStopPoint>();
			if (componentInParent != null)
			{
				stopColliders.Add(other);
				currentStopPoint = componentInParent;
				Debug.Log("NPC reached stop point");
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (!roadTrafficMode)
		{
			IntersectionStopPoint componentInParent = other.GetComponentInParent<IntersectionStopPoint>();
			stopColliders.Remove(other);
			if (componentInParent != null && currentStopPoint == componentInParent && stopColliders.Count == 0 && !componentInParent.OverlapsVehicle(base.transform))
			{
				currentStopPoint = null;
				car.ReleaseBrakes();
				car.CancelInvoke("DecelerateCar");
				Debug.Log("NPC cleared stop point");
			}
		}
	}

	private void AdvanceWaypoint()
	{
		currentWaypointIndex++;
		if (currentWaypointIndex >= waypoints.Count)
		{
			if (loopWaypoints)
			{
				currentWaypointIndex = 0;
			}
			else
			{
				base.enabled = false;
			}
		}
	}

	private void OnDrawGizmos()
	{
		if (waypoints == null || waypoints.Count < 2)
		{
			return;
		}
		Gizmos.color = Color.cyan;
		for (int i = 0; i < waypoints.Count - 1; i++)
		{
			if (waypoints[i] != null && waypoints[i + 1] != null)
			{
				Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
			}
		}
		if (loopWaypoints && waypoints[0] != null && waypoints[waypoints.Count - 1] != null)
		{
			Gizmos.DrawLine(waypoints[waypoints.Count - 1].position, waypoints[0].position);
		}
		Gizmos.color = Color.yellow;
		foreach (Transform waypoint in waypoints)
		{
			if (waypoint != null)
			{
				Gizmos.DrawSphere(waypoint.position, 0.4f);
			}
		}
	}
}
