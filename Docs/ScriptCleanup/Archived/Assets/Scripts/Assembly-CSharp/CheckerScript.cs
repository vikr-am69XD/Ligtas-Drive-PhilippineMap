using System.Collections.Generic;
using UnityEngine;

public class CheckerScript : MonoBehaviour
{
	public List<StopScript> stopScripts;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void OnTriggerEnter(Collider c)
	{
		if ((bool)c.GetComponent<CarAIController>())
		{
			for (int i = 0; i < stopScripts.Count; i++)
			{
				stopScripts[i].stop = true;
			}
		}
	}

	private void OnTriggerExit(Collider c)
	{
		if ((bool)c.GetComponent<CarAIController>())
		{
			for (int i = 0; i < stopScripts.Count; i++)
			{
				stopScripts[i].stop = false;
			}
		}
	}
}
