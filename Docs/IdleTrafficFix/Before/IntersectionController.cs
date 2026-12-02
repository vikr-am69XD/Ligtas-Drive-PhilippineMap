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

private IEnumerator Cycle(){
yield return new WaitForSeconds(Mathf.Max(0,gap));
// Opposing approaches share a phase; perpendicular approaches remain red.
var phases=new List<List<IntersectionStopPoint>>();foreach(var point in stopScripts){var phase=phases.Find(g=>Mathf.Abs(Vector3.Dot(g[0].transform.forward,point.transform.forward))>.95f);if(phase==null){phase=new List<IntersectionStopPoint>();phases.Add(phase);}phase.Add(point);}
while(true){foreach(var phase in phases){foreach(var p in phase)if(p&&p.isActiveAndEnabled)p.SetSignal(IntersectionStopPoint.SignalState.Green);yield return new WaitForSeconds(Mathf.Max(.1f,wait));foreach(var p in phase)if(p&&p.isActiveAndEnabled)p.SetSignal(IntersectionStopPoint.SignalState.Yellow);yield return new WaitForSeconds(Mathf.Max(0,yellowDuration));foreach(var p in phase)if(p)p.SetSignal(IntersectionStopPoint.SignalState.Red);yield return new WaitForSeconds(Mathf.Max(0,gap));while(crossing&&crossing.Occupied)yield return null;}
if(pedestrianDuration>0){PedestriansMayCross=true;yield return new WaitForSeconds(pedestrianDuration);PedestriansMayCross=false;yield return new WaitForSeconds(Mathf.Max(0,gap));while(crossing&&crossing.Occupied)yield return null;}yield return null;}
}
}
