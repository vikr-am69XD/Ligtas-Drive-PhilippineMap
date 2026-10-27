using UnityEngine;

public class PedestrianImpact : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		Hit(other);
	}

	private void OnCollisionEnter(Collision collision)
	{
		Hit(collision.collider);
	}

	private void Hit(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if ((bool)componentInParent && !componentInParent.isNPC)
		{
			PedestrianCollisionSafety component = componentInParent.GetComponent<PedestrianCollisionSafety>();
			if ((bool)component)
			{
				component.PedestrianHit(this);
			}
		}
	}
}
