using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(IntersectionStopPoint))]
public class TrafficLightAssessment : MonoBehaviour
{
	private IntersectionStopPoint stop;

	private readonly Dictionary<PrometeoCarController, bool> yellowStop = new Dictionary<PrometeoCarController, bool>();

	private void OnEnable()
	{
		stop = GetComponent<IntersectionStopPoint>();
		stop.SignalChanged += Changed;
	}

	private void OnDisable()
	{
		if ((bool)stop)
		{
			stop.SignalChanged -= Changed;
		}
		yellowStop.Clear();
	}

	private void OnTriggerEnter(Collider other)
	{
		Track(other);
	}

	private void OnTriggerStay(Collider other)
	{
		Track(other);
	}

	private void Track(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if ((bool)componentInParent && !componentInParent.isNPC && !yellowStop.ContainsKey(componentInParent))
		{
			Rigidbody component = componentInParent.GetComponent<Rigidbody>();
			yellowStop[componentInParent] = stop.signalState == IntersectionStopPoint.SignalState.Yellow && (bool)component && stop.ShouldStop(componentInParent.transform.position, component.linearVelocity);
		}
	}

	private void Changed()
	{
		if (stop.signalState != IntersectionStopPoint.SignalState.Yellow)
		{
			return;
		}
		foreach (PrometeoCarController item in new List<PrometeoCarController>(yellowStop.Keys))
		{
			if (!item)
			{
				yellowStop.Remove(item);
				continue;
			}
			Rigidbody component = item.GetComponent<Rigidbody>();
			yellowStop[item] = (bool)component && stop.ShouldStop(item.transform.position, component.linearVelocity);
		}
	}

	public bool MayCross(PrometeoCarController car)
	{
		if (stop.signalState == IntersectionStopPoint.SignalState.Red)
		{
			return false;
		}
		if (stop.signalState != IntersectionStopPoint.SignalState.Green && yellowStop.TryGetValue(car, out var value))
		{
			return !value;
		}
		return true;
	}

	public void Forget(PrometeoCarController car)
	{
		yellowStop.Remove(car);
	}
}
