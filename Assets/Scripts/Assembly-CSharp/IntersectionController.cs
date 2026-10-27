using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntersectionController : MonoBehaviour
{
	public List<GameObject> stops = new List<GameObject>();

	[Min(0.1f)]
	public float wait = 5f;

	[Min(0f)]
	public float yellowDuration = 2f;

	[Min(0f)]
	public float gap = 0.5f;

	[Min(0f)]
	public float pedestrianDuration = 20f;

	public IntersectionOccupancy crossing;

	private readonly List<IntersectionStopPoint> stopScripts = new List<IntersectionStopPoint>();

	public bool PedestriansMayCross { get; private set; }

	private void OnEnable()
	{
		stopScripts.Clear();
		foreach (GameObject stop in stops)
		{
			if (!(stop == null))
			{
				IntersectionStopPoint component = stop.GetComponent<IntersectionStopPoint>();
				if (!(component == null) && !stopScripts.Contains(component))
				{
					component.SetSignal(IntersectionStopPoint.SignalState.Red);
					stopScripts.Add(component);
				}
			}
		}
		if (stopScripts.Count > 0)
		{
			StartCoroutine(Cycle());
		}
	}

	private void OnDisable()
	{
		StopAllCoroutines();
		PedestriansMayCross = false;
		foreach (IntersectionStopPoint stopScript in stopScripts)
		{
			if (stopScript != null)
			{
				stopScript.SetSignal(IntersectionStopPoint.SignalState.Red);
			}
		}
	}

	private IEnumerator Cycle()
	{
		yield return new WaitForSeconds(Mathf.Max(0f, gap));
		while (true)
		{
			foreach (IntersectionStopPoint point in stopScripts)
			{
				if (!(point == null) && point.isActiveAndEnabled)
				{
					point.SetSignal(IntersectionStopPoint.SignalState.Green);
					yield return new WaitForSeconds(Mathf.Max(0.1f, wait));
					point.SetSignal(IntersectionStopPoint.SignalState.Yellow);
					yield return new WaitForSeconds(Mathf.Max(0f, yellowDuration));
					point.SetSignal(IntersectionStopPoint.SignalState.Red);
					yield return new WaitForSeconds(Mathf.Max(0f, gap));
					while (crossing != null && crossing.Occupied)
					{
						yield return null;
					}
				}
			}
			if (pedestrianDuration > 0f)
			{
				PedestriansMayCross = true;
				yield return new WaitForSeconds(pedestrianDuration);
				PedestriansMayCross = false;
				yield return new WaitForSeconds(Mathf.Max(0f, gap));
				while (crossing != null && crossing.Occupied)
				{
					yield return null;
				}
			}
			yield return null;
		}
	}
}
