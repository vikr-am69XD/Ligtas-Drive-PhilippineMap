using UnityEngine;

public static class RoadTrafficDetection
{
	private static bool Relevant(Collider c, Transform owner)
	{
		if (!c || !c.enabled || c.transform.IsChildOf(owner))
		{
			return false;
		}
		if ((bool)c.GetComponentInParent<PlayerOnlyBoundary>())
		{
			return false;
		}
		if (!c.GetComponentInParent<PedestrianImpact>())
		{
			if (!c.isTrigger)
			{
				if (!c.GetComponentInParent<PrometeoCarController>() && !c.GetComponentInParent<VehicleImpact>())
				{
					return !c.attachedRigidbody;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	public static float Clearance(Transform owner, Vector3 position, Quaternion rotation, Vector3[] path, int index, float length, float width, float horizon)
	{
		Vector3 halfExtents = new Vector3(width * 0.5f + 0.2f, 0.65f, length * 0.5f + 0.25f);
		Vector3 vector = position + Vector3.up * 0.9f;
		Collider[] array = Physics.OverlapSphere(vector, horizon + length + 12f, -1, QueryTriggerInteraction.Collide);
		Collider[] array2 = Physics.OverlapBox(vector, halfExtents, rotation, -1, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array2.Length; i++)
		{
			if (Relevant(array2[i], owner))
			{
				return 0f;
			}
		}
		float num = 0f;
		for (int j = index; j < path.Length; j++)
		{
			if (!(num < horizon))
			{
				break;
			}
			Vector3 forward = path[j] - position;
			forward.y = 0f;
			float num2 = Mathf.Min(forward.magnitude, horizon - num);
			if (num2 < 0.001f)
			{
				continue;
			}
			Quaternion quaternion = Quaternion.LookRotation(forward);
			float num3 = num2;
			RaycastHit[] array3 = Physics.BoxCastAll(vector, halfExtents, forward.normalized, quaternion, num2, -1, QueryTriggerInteraction.Collide);
			for (int i = 0; i < array3.Length; i++)
			{
				RaycastHit raycastHit = array3[i];
				if (Relevant(raycastHit.collider, owner) && raycastHit.normal.y < 0.65f)
				{
					num3 = Mathf.Min(num3, raycastHit.distance);
				}
			}
			Quaternion quaternion2 = Quaternion.Inverse(quaternion);
			array2 = array;
			foreach (Collider collider in array2)
			{
				if (!Relevant(collider, owner) || !collider.attachedRigidbody)
				{
					continue;
				}
				Vector3 linearVelocity = collider.attachedRigidbody.linearVelocity;
				linearVelocity.y = 0f;
				if (linearVelocity.sqrMagnitude < 0.25f)
				{
					continue;
				}
				Vector3 extents = collider.bounds.extents;
				Vector3 vector2 = quaternion * Vector3.right;
				Vector3 vector3 = quaternion * Vector3.forward;
				float num4 = Mathf.Abs(vector2.x) * extents.x + Mathf.Abs(vector2.z) * extents.z + halfExtents.x;
				float num5 = Mathf.Abs(vector3.x) * extents.x + Mathf.Abs(vector3.z) * extents.z + halfExtents.z;
				for (float num6 = 0.3f; num6 <= 1.21f; num6 += 0.3f)
				{
					Vector3 vector4 = quaternion2 * (collider.bounds.center + linearVelocity * num6 - vector);
					if (!(Mathf.Abs(vector4.y) > extents.y + halfExtents.y) && !(Mathf.Abs(vector4.x) > num4) && !(vector4.z < 0f - num5) && !(vector4.z > num2 + num5))
					{
						num3 = Mathf.Min(num3, Mathf.Max(0f, vector4.z - num5));
					}
				}
			}
			if (num3 < num2)
			{
				return num + num3;
			}
			position += forward.normalized * num2;
			vector = position + Vector3.up * 0.9f;
			num += num2;
			array2 = Physics.OverlapBox(vector, halfExtents, quaternion, -1, QueryTriggerInteraction.Collide);
			for (int i = 0; i < array2.Length; i++)
			{
				if (Relevant(array2[i], owner))
				{
					return Mathf.Max(0f, num - 0.4f);
				}
			}
		}
		return horizon;
	}

	public static bool CanMove(Transform owner, Vector3 position, Quaternion rotation, Vector3 next, Quaternion nextRotation, float length, float width)
	{
		Vector3 halfExtents = new Vector3(width * 0.5f + 0.08f, 0.65f, length * 0.5f + 0.1f);
		Vector3 center = position + Vector3.up * 0.9f;
		Vector3 vector = next - position;
		Collider[] array = Physics.OverlapBox(next + Vector3.up * 0.9f, halfExtents, nextRotation, -1, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			if (Relevant(array[i], owner))
			{
				return false;
			}
		}
		if (vector.magnitude > 0.0001f)
		{
			RaycastHit[] array2 = Physics.BoxCastAll(center, halfExtents, vector.normalized, rotation, vector.magnitude, -1, QueryTriggerInteraction.Collide);
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit raycastHit = array2[i];
				if (Relevant(raycastHit.collider, owner) && raycastHit.normal.y < 0.65f)
				{
					return false;
				}
			}
		}
		return true;
	}
}
