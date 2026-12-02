using UnityEngine;

public class InteractableTask : MonoBehaviour
{
	public enum TaskType
	{
		LeftMirror = 0,
		RightMirror = 1,
		Seatbelt = 2,
		Handbrake = 3
	}

	public TaskType taskType;

	[HideInInspector]
	public bool completed;
}
