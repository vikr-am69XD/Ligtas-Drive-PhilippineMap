using UnityEngine;

public class VehicleImpact : MonoBehaviour
{
	private BoxCollider[] bodies;

	private void Awake()
	{
		bodies = GetComponentsInChildren<BoxCollider>(includeInactive: true);
	}

	private void LateUpdate()
	{
		Rigidbody component = GetComponent<Rigidbody>();
		if (!component || !component.isKinematic)
		{
			return;
		}
		BoxCollider[] array = bodies;
		foreach (BoxCollider boxCollider in array)
		{
			if (!boxCollider || !boxCollider.enabled || boxCollider.isTrigger || !boxCollider.gameObject.activeInHierarchy)
			{
				continue;
			}
			Collider[] array2 = Physics.OverlapBox(boxCollider.transform.TransformPoint(boxCollider.center), Vector3.Scale(boxCollider.size * 0.5f, boxCollider.transform.lossyScale), boxCollider.transform.rotation, -1, QueryTriggerInteraction.Collide);
			foreach (Collider collider in array2)
			{
				if (!collider.transform.IsChildOf(base.transform))
				{
					Hit(collider);
				}
			}
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		Hit(collision.collider);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!other.isTrigger)
		{
			Hit(other);
		}
	}

	private void Hit(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if ((bool)componentInParent && !componentInParent.isNPC)
		{
			PedestrianCollisionSafety component = componentInParent.GetComponent<PedestrianCollisionSafety>();
			if ((bool)component)
			{
				component.VehicleHit(GetComponentInChildren<Collider>(includeInactive: true));
			}
		}
	}
}
