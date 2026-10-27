using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class IntersectionStopPoint : MonoBehaviour
{
	public enum SignalState
	{
		Red = 0,
		Yellow = 1,
		Green = 2
	}

	[HideInInspector]
	public bool isStopped = true;

	[HideInInspector]
	public int priority;

	[HideInInspector]
	public SignalState signalState;

	private readonly HashSet<Collider> occupants = new HashSet<Collider>();

	public Vector3 StopLinePosition => base.transform.TransformPoint(GetComponent<BoxCollider>().center + Vector3.forward * GetComponent<BoxCollider>().size.z * 0.5f);

	public event Action SignalChanged;

	public float DistanceToStopLine(Vector3 position)
	{
		return Vector3.Dot(StopLinePosition - position, base.transform.forward);
	}

	public bool OverlapsVehicle(Transform vehicle)
	{
		Bounds bounds = GetComponent<BoxCollider>().bounds;
		Collider[] componentsInChildren = vehicle.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider.enabled && !collider.isTrigger && bounds.Intersects(collider.bounds))
			{
				return true;
			}
		}
		return false;
	}

	public bool ShouldStop(Vector3 position, Vector3 velocity)
	{
		float num = DistanceToStopLine(position) - 2.5f;
		if (num <= 0f || signalState == SignalState.Green)
		{
			return false;
		}
		if (Vector3.Dot(velocity, base.transform.forward) < -0.1f)
		{
			return false;
		}
		float num2 = Mathf.Max(0f, Vector3.Dot(velocity, base.transform.forward));
		if (signalState != SignalState.Red)
		{
			return num >= num2 * num2 / 5f + 1f;
		}
		return true;
	}

	public void SetSignal(SignalState state)
	{
		signalState = state;
		isStopped = state != SignalState.Green;
		SignalChanged?.Invoke();
	}

	private void Reset()
	{
		GetComponent<BoxCollider>().isTrigger = true;
	}

	private void OnDisable()
	{
		occupants.Clear();
		priority = 0;
		SetSignal(SignalState.Red);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.GetComponentInParent<NPCCarController>() != null || other.GetComponentInParent<CarAIController>() != null)
		{
			occupants.Add(other);
		}
		priority = occupants.Count;
	}

	private void OnTriggerExit(Collider other)
	{
		occupants.Remove(other);
		priority = occupants.Count;
	}

	private void OnDrawGizmos()
	{
		BoxCollider component = GetComponent<BoxCollider>();
		if (!(component == null))
		{
			Matrix4x4 matrix = Gizmos.matrix;
			Gizmos.matrix = base.transform.localToWorldMatrix;
			Color color = ((signalState == SignalState.Green) ? Color.green : ((signalState == SignalState.Yellow) ? Color.yellow : Color.red));
			Gizmos.color = new Color(color.r, color.g, color.b, 0.25f);
			Gizmos.DrawCube(component.center, component.size);
			Gizmos.color = color;
			Gizmos.DrawWireCube(component.center, component.size);
			Gizmos.matrix = matrix;
		}
	}
}
