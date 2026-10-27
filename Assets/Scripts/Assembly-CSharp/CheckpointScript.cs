using System.Collections.Generic;
using UnityEngine;

public class CheckpointScript : MonoBehaviour
{
	[Tooltip("The speed limit applied to the ai when the car touches the checkpoint. If this value is -1 the script won't modify the speed limit of the car.")]
	public int speedLimit;

	[Tooltip("List of the next checkpoints. If you add more that one checkpoint, the ai will choose one randomly.")]
	public List<Transform> nextCheckpoints = new List<Transform>();

	private void Awake()
	{
		for (int i = 0; i < nextCheckpoints.Count; i++)
		{
			if (nextCheckpoints[i] == null)
			{
				nextCheckpoints.RemoveAt(i);
			}
		}
	}

	private void Update()
	{
	}

	private void OnTriggerEnter(Collider other)
	{
		CarAIController component = other.GetComponent<CarAIController>();
		if (!component || !(component.nextCheckpoint.gameObject == base.transform.gameObject))
		{
			return;
		}
		if (speedLimit != -1)
		{
			component.speedLimit = speedLimit;
		}
		if (component.taxiMode)
		{
			TaxiScript component2 = other.GetComponent<TaxiScript>();
			if ((bool)component2)
			{
				if (component2.bestRoute[component2.bestRoute.Count - 1] == base.transform)
				{
					component.speedLimit = 0;
					return;
				}
				int num = component2.bestRoute.IndexOf(base.transform);
				component.nextCheckpoint = component2.bestRoute[num + 1];
			}
		}
		else
		{
			int index = Random.Range(0, nextCheckpoints.Count);
			if (nextCheckpoints.Count > 0)
			{
				component.nextCheckpoint = nextCheckpoints[index];
			}
		}
	}
}
