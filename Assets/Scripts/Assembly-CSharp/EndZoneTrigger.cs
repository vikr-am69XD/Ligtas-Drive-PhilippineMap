using UnityEngine;

public class EndZoneTrigger : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent != null && !componentInParent.isNPC && (!(RouteManager.Instance != null) || RouteManager.Instance.RouteCompleted))
		{
			Debug.Log("[End Zone] Course Complete!");
			if (RuleBasedAI.Instance != null)
			{
				RuleBasedAI.Instance.ShowResults();
			}
			else
			{
				Debug.LogError("[End Zone] RuleBasedAI.Instance is missing!");
			}
			GetComponent<Collider>().enabled = false;
		}
	}
}
