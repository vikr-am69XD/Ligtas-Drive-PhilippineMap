using UnityEngine;

public static class NpcVehicleSafety
{
	private static Bounds Chassis(Transform owner)
	{
		Bounds result = new Bounds(Vector3.zero, Vector3.zero);
		bool flag = false;
		Rigidbody component = owner.GetComponent<Rigidbody>();
		BoxCollider[] componentsInChildren = owner.GetComponentsInChildren<BoxCollider>(includeInactive: true);
		foreach (BoxCollider boxCollider in componentsInChildren)
		{
			if (!boxCollider.enabled || boxCollider.isTrigger || boxCollider.GetComponentInParent<Rigidbody>(includeInactive: true) != component || (boxCollider.transform != owner && !boxCollider.gameObject.activeSelf))
			{
				continue;
			}
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					for (int l = -1; l <= 1; l += 2)
					{
						Vector3 vector = owner.InverseTransformPoint(boxCollider.transform.TransformPoint(boxCollider.center + Vector3.Scale(boxCollider.size * 0.5f, new Vector3(j, k, l))));
						if (!flag)
						{
							result = new Bounds(vector, Vector3.zero);
							flag = true;
						}
						else
						{
							result.Encapsulate(vector);
						}
					}
				}
			}
		}
		if (!flag)
		{
			result = new Bounds(new Vector3(0f, 0.7f, 0f), new Vector3(2f, 1.4f, 5.5f));
		}
		return result;
	}

	private static bool RoadUser(Collider other, Transform owner)
	{
		if (!other || other is WheelCollider || other.transform.IsChildOf(owner))
		{
			return false;
		}
		if ((bool)other.GetComponentInParent<PedestrianImpact>())
		{
			return true;
		}
		if (!other.isTrigger)
		{
			if (!other.GetComponentInParent<PrometeoCarController>() && !other.GetComponentInParent<VehicleImpact>())
			{
				return other.GetComponentInParent<NPCCarController>();
			}
			return true;
		}
		return false;
	}

	public static float Clearance(Transform owner, Vector3 position, Quaternion rotation, float horizon, float extraMargin = 0f)
	{
		Bounds bounds = Chassis(owner);
		Vector3 lossyScale = owner.lossyScale;
		Vector3 center = position + rotation * Vector3.Scale(bounds.center, lossyScale);
		Vector3 halfExtents = Vector3.Scale(bounds.extents, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z))) + new Vector3(0.2f, 0.05f, 0.25f) + Vector3.one * extraMargin;
		Collider[] array = Physics.OverlapBox(center, halfExtents, rotation, -1, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			if (RoadUser(array[i], owner))
			{
				return 0f;
			}
		}
		float num = horizon;
		RaycastHit[] array2 = Physics.BoxCastAll(center, halfExtents, rotation * Vector3.forward, rotation, horizon, -1, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (RoadUser(raycastHit.collider, owner))
			{
				num = Mathf.Min(num, raycastHit.distance);
			}
		}
		return num;
	}

	public static bool SpawnClear(Transform owner, Vector3 position, Quaternion rotation)
	{
		return Clearance(owner, position, rotation, 0.5f, 0.5f) > 0.4f;
	}
}
