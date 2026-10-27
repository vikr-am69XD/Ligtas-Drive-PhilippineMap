using System.Collections.Generic;
using UnityEngine;

public class WaypointManager : MonoBehaviour
{
	[Header("Waypoint Settings")]
	public Color gizmoColor = Color.cyan;

	public float gizmoRadius = 0.5f;

	public bool showLabels = true;

	public List<Transform> GetWaypoints()
	{
		List<Transform> list = new List<Transform>();
		foreach (Transform item in base.transform)
		{
			list.Add(item);
		}
		return list;
	}

	private void OnDrawGizmos()
	{
		List<Transform> waypoints = GetWaypoints();
		if (waypoints.Count == 0)
		{
			return;
		}
		for (int i = 0; i < waypoints.Count; i++)
		{
			if (!(waypoints[i] == null))
			{
				Gizmos.color = gizmoColor;
				Gizmos.DrawSphere(waypoints[i].position, gizmoRadius);
				if (i < waypoints.Count - 1 && waypoints[i + 1] != null)
				{
					Gizmos.color = Color.white;
					Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
					Vector3 normalized = (waypoints[i + 1].position - waypoints[i].position).normalized;
					Vector3 vector = (waypoints[i].position + waypoints[i + 1].position) / 2f;
					Gizmos.color = gizmoColor;
					Gizmos.DrawRay(vector, normalized * 1.5f);
				}
				if (i == waypoints.Count - 1 && waypoints[0] != null)
				{
					Gizmos.color = Color.yellow;
					Gizmos.DrawLine(waypoints[i].position, waypoints[0].position);
				}
			}
		}
	}
}
