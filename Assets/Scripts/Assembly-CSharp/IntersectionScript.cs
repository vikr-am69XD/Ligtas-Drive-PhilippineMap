using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntersectionScript : MonoBehaviour
{
	public List<GameObject> stops = new List<GameObject>();

	[Tooltip("The time a stop is green in seconds.")]
	public float wait = 5f;

	private int index;

	private bool next = true;

	private List<StopScript> scripts = new List<StopScript>();

	private void Awake()
	{
		for (int i = 0; i < stops.Count; i++)
		{
			StopScript component = stops[i].GetComponent<StopScript>();
			component.stop = true;
			scripts.Add(component);
			stops[i].GetComponent<MeshRenderer>().material.color = Color.red;
		}
	}

	private void Update()
	{
		if (next)
		{
			index++;
			if (index >= stops.Count)
			{
				index = 0;
			}
			StartCoroutine(Cycle());
		}
	}

	private IEnumerator Cycle()
	{
		next = false;
		stops[index].GetComponent<MeshRenderer>().material.color = Color.green;
		scripts[index].stop = false;
		yield return new WaitForSeconds(wait);
		while (scripts[index].priority > 0)
		{
			yield return new WaitForSeconds(0.1f);
		}
		stops[index].GetComponent<MeshRenderer>().material.color = Color.red;
		scripts[index].stop = true;
		next = true;
	}
}
