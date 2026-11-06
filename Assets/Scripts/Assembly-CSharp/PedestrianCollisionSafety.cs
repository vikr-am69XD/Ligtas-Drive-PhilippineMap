using UnityEngine;

public class PedestrianCollisionSafety : MonoBehaviour
{
	public int hitPenalty = 25;

	private PrometeoCarController car;

	private Rigidbody body;

	private PlayerRoadRecovery recovery;

	private float nextImpactAt;

	private float resumeAt;

	private float nextCaptureAt;

	private bool ready;

	private bool recovering;

	private bool restoreEnabled;

	private bool restoreKinematic;

	private bool hasResetPose;

	private bool awaitingDrive;

	public int CollisionCount { get; private set; }

	public Vector3 LastResetPosition { get; private set; }

	public bool IsRecovering => recovering;

	public bool AwaitingDriveAfterReset => awaitingDrive;

	private bool CanHit
	{
		get
		{
			if (ready && !recovering && !awaitingDrive && Time.timeScale > 0f && Time.time >= nextImpactAt)
			{
				if ((bool)TutorialManager.Instance)
				{
					return !TutorialManager.Instance.IsOpen;
				}
				return true;
			}
			return false;
		}
	}

	public void NotifyDriveIntent()
	{
		if (!recovering && Time.timeScale > 0f)
		{
			awaitingDrive = false;
		}
	}

	private void Start()
	{
		car = GetComponent<PrometeoCarController>();
		body = GetComponent<Rigidbody>();
		recovery = new PlayerRoadRecovery(base.transform, body);
		recovery.Remember();
		ready = true;
	}

	public bool IsResetPositionSafe(Vector3 position, Quaternion rotation)
	{
		if (recovery != null)
		{
			return recovery.IsSafe(position, rotation);
		}
		return false;
	}

	private void OnCollisionEnter(Collision collision)
	{
		HandleCollision(collision);
	}

	private void OnCollisionStay(Collision collision)
	{
		if (collision.relativeVelocity.sqrMagnitude > 0.1225f)
		{
			HandleCollision(collision);
		}
	}

	private void HandleCollision(Collision collision)
	{
		if (!CanHit || collision.collider.isTrigger || collision.collider.transform.IsChildOf(base.transform))
		{
			return;
		}
		PedestrianImpact componentInParent = collision.collider.GetComponentInParent<PedestrianImpact>();
		if ((bool)componentInParent)
		{
			PedestrianHit(componentInParent);
			return;
		}
		if ((bool)collision.collider.GetComponentInParent<VehicleImpact>() || (bool)collision.collider.GetComponentInParent<NPCCarController>())
		{
			VehicleHit(collision.collider);
			return;
		}
		ContactPoint[] contacts = collision.contacts;
		for (int i = 0; i < contacts.Length; i++)
		{
			ContactPoint contactPoint = contacts[i];
			if (IsObstacleContact(collision.collider, contactPoint.normal, contactPoint.point))
			{
				ObstacleHit(collision.collider);
				break;
			}
		}
	}

	public bool IsObstacleContact(Collider other, Vector3 normal, Vector3 point)
	{
		if (!other || other.isTrigger || other.transform.IsChildOf(base.transform))
		{
			return false;
		}
		if ((bool)other.GetComponentInParent<PlayerOnlyBoundary>())
		{
			return other.GetComponentInParent<ServiceAccessGate>() == null;
		}
		if (Vector3.Dot(normal, Vector3.up) > 0.65f)
		{
			return !(point.y < base.transform.position.y - 0.25f);
		}
		return true;
	}

	private void LateUpdate()
	{
		if (!ready)
		{
			return;
		}
		if (recovering)
		{
			if (Time.timeScale <= 0f || ((bool)TutorialManager.Instance && TutorialManager.Instance.IsOpen) || Time.time < resumeAt)
			{
				return;
			}
			if (!hasResetPose || !recovery.IsSafe(base.transform.position, base.transform.rotation))
			{
				if (TryPlaceOnRoad())
				{
					resumeAt = Time.time + 0.25f;
				}
				return;
			}
			body.isKinematic = restoreKinematic;
			if (!body.isKinematic)
			{
				body.linearVelocity = Vector3.zero;
				body.angularVelocity = Vector3.zero;
				body.WakeUp();
			}
			WheelCollider[] componentsInChildren = car.GetComponentsInChildren<WheelCollider>();
			foreach (WheelCollider obj in componentsInChildren)
			{
				obj.motorTorque = 0f;
				obj.brakeTorque = 0f;
				obj.steerAngle = 0f;
			}
			if (restoreEnabled)
			{
				car.enabled = true;
			}
			recovering = false;
			nextImpactAt = Time.time + 0.75f;
		}
		else if (Time.timeScale > 0f && Time.time >= nextCaptureAt && Time.time >= nextImpactAt)
		{
			nextCaptureAt = Time.time + 0.25f;
			if (body.isKinematic || Mathf.Abs(body.linearVelocity.y) < 0.5f)
			{
				recovery.Remember();
			}
		}
	}

	public bool PedestrianHit(PedestrianImpact pedestrian)
	{
		if (CanHit && (bool)pedestrian)
		{
			return ResetAfterHit(0);
		}
		return false;
	}

	public bool VehicleHit(Collider vehicle)
	{
		if (CanHit && (bool)vehicle)
		{
			return ResetAfterHit(1);
		}
		return false;
	}

	public bool ObstacleHit(Collider obstacle)
	{
		if (CanHit && (bool)obstacle && !obstacle.isTrigger)
		{
			return ResetAfterHit(2);
		}
		return false;
	}

	private bool TryPlaceOnRoad()
	{
		if (!recovery.TryFind(out var result))
		{
			hasResetPose = false;
			return false;
		}
		base.transform.SetPositionAndRotation(result.position, result.rotation);
		body.position = result.position;
		body.rotation = result.rotation;
		LastResetPosition = result.position;
		hasResetPose = true;
		Physics.SyncTransforms();
		return true;
	}

	private bool ResetAfterHit(int kind)
	{
		CollisionCount++;
		awaitingDrive = true;
		recovering = true;
		restoreEnabled = car.enabled;
		restoreKinematic = body.isKinematic;
		car.enabled = false;
		car.CancelInvoke("DecelerateCar");
		car.ThrottleOff();
		car.carSpeed = 0f;
		WheelCollider[] componentsInChildren = car.GetComponentsInChildren<WheelCollider>();
		foreach (WheelCollider obj in componentsInChildren)
		{
			obj.motorTorque = 0f;
			obj.brakeTorque = car.brakeForce;
			obj.steerAngle = 0f;
		}
		if (!body.isKinematic)
		{
			body.linearVelocity = Vector3.zero;
			body.angularVelocity = Vector3.zero;
		}
		body.isKinematic = true;
		RouteBYieldEncounter[] array = Object.FindObjectsByType<RouteBYieldEncounter>(FindObjectsSortMode.None);
		foreach (RouteBYieldEncounter routeBYieldEncounter in array)
		{
			if (routeBYieldEncounter.Triggered)
			{
				if (routeBYieldEncounter.HasScored)
				{
					routeBYieldEncounter.ClearTrafficForRecovery();
				}
				else
				{
					routeBYieldEncounter.RestartForRetry();
				}
			}
		}
		TryPlaceOnRoad();
		resumeAt = Time.time + 0.5f;
		if ((bool)RuleBasedAI.Instance)
		{
			switch (kind)
			{
			case 0:
				RuleBasedAI.Instance.ReportPedestrianCollision(hitPenalty);
				break;
			case 1:
				RuleBasedAI.Instance.ReportVehicleCollision(hitPenalty);
				break;
			default:
				RuleBasedAI.Instance.ReportObstacleCollision(hitPenalty);
				break;
			}
		}
		PlayerCarAudio component = GetComponent<PlayerCarAudio>();
		if ((bool)component)
		{
			component.PlayCrash();
		}
		if (!RuleBasedAI.Instance) ViolationFeedback.ReportCollision(kind);
		return true;
	}
}


