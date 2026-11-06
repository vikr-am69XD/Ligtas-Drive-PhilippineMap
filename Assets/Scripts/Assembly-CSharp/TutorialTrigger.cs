using UnityEngine;

public class TutorialTrigger : MonoBehaviour
{
	[Header("Tutorial Content")]
	[TextArea(3, 10)]
	[Tooltip("Type the exact message you want the player to read.")]
	public string promptMessage = "Be mindful of pedestrians crossing the road...";

	private void OnTriggerEnter(Collider other)
	{
		if(!enabled || TutorialRouteFlow.Instance)return;
        PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent != null && !componentInParent.isNPC)
		{
			if (TutorialManager.Instance != null)
			{
				TutorialManager.Instance.ShowTutorial(promptMessage);
			}
			else
			{
				Debug.LogWarning("[Tutorial] TutorialManager Instance is missing!");
			}
			GetComponent<Collider>().enabled = false;
		}
	}
}

