using System.Collections.Generic;
using UnityEngine;

public class NPCActivationTrigger : MonoBehaviour
{
	[Header("Parked NPCs")]
	[Tooltip("Drag the NPC GameObjects you want to start moving here.")]
	public List<GameObject> npcsToActivate = new List<GameObject>();

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!(componentInParent != null) || componentInParent.isNPC)
		{
			return;
		}
		foreach (GameObject item in npcsToActivate)
		{
			if (item != null)
			{
				MonoBehaviour monoBehaviour = item.GetComponent("NPCCarController") as MonoBehaviour;
				if (monoBehaviour != null)
				{
					monoBehaviour.enabled = true;
				}
				else
				{
					Debug.LogWarning("[NPC Trigger] NPCCarController not found on " + item.name);
				}
			}
		}
		Debug.Log("[NPC Trigger] Player passed! NPCs are now driving.");
		GetComponent<Collider>().enabled = false;
	}
}
