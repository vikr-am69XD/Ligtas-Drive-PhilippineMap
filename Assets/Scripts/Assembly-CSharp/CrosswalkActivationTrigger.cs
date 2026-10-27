using UnityEngine;

public class CrosswalkActivationTrigger : MonoBehaviour
{
	[Header("References")]
	public PedestrianWalker pedestrian;

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent != null && !componentInParent.isNPC)
		{
			if (pedestrian != null)
			{
				pedestrian.StartWalking();
				Debug.Log("[Crosswalk] Player triggered activation — pedestrian is crossing.");
			}
			GetComponent<Collider>().enabled = false;
		}
	}
}
