using UnityEngine;

public class RoadTrafficPopulation : MonoBehaviour
{
	private void Awake()
	{
		NPCCarController[] componentsInChildren = GetComponentsInChildren<NPCCarController>();
		int num = Random.Range(0, 3);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].profile = (NPCCarController.DrivingProfile)((i + num) % 3);
		}
	}
}
