using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TrafficLightViolationTrigger : MonoBehaviour
{
	public IntersectionStopPoint linkedStopPoint;

	public ViolationUI feedback;

	private readonly Dictionary<PrometeoCarController, HashSet<Collider>> contacts = new Dictionary<PrometeoCarController, HashSet<Collider>>();

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent == null || componentInParent.isNPC || linkedStopPoint == null)
		{
			return;
		}
		bool num = !contacts.TryGetValue(componentInParent, out var value);
		if (num)
		{
			value = new HashSet<Collider>();
			contacts.Add(componentInParent, value);
		}
		value.Add(other);
		Rigidbody component = componentInParent.GetComponent<Rigidbody>();
		if (num && component != null && Vector3.Dot(component.linearVelocity, linkedStopPoint.transform.forward) > 0.1f)
		{
			TrafficLightAssessment component2 = linkedStopPoint.GetComponent<TrafficLightAssessment>();
			bool flag = ((component2 != null) ? component2.MayCross(componentInParent) : (linkedStopPoint.signalState != IntersectionStopPoint.SignalState.Red));
			if (RuleBasedAI.Instance != null)
			{
				RuleBasedAI.Instance.ReportTrafficLight(flag);
			}
			else if (!flag && feedback != null)
			{
				feedback.ShowMessage("Red light! Stop before the line.", Color.red);
			}
			if ((bool)component2)
			{
				component2.Forget(componentInParent);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!(componentInParent == null) && contacts.TryGetValue(componentInParent, out var value))
		{
			value.Remove(other);
			if (value.Count == 0)
			{
				contacts.Remove(componentInParent);
			}
		}
	}

	private void OnDisable()
	{
		contacts.Clear();
	}
}
