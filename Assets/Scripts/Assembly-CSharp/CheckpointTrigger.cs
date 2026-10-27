using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent != null && !componentInParent.isNPC && RouteManager.Instance != null)
		{
			RouteManager.Instance.CheckpointReached(base.gameObject);
		}
	}
}
