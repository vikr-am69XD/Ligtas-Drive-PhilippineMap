using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerRoadRecovery
{
	public struct Pose
	{
		public Vector3 position;

		public Quaternion rotation;

		public Pose(Vector3 p, Quaternion r)
		{
			position = p;
			rotation = r;
		}
	}

	private readonly Transform player;

	private readonly List<Collider> roads = new List<Collider>();

	private readonly Collider[] roadSurfaces;

	private readonly List<Pose> history = new List<Pose>();

	private readonly Vector3 centre;

	private readonly Vector3 halfSize;

	private readonly Pose spawn;

	private float rideHeight = 1.05f;

	public PlayerRoadRecovery(Transform player, Rigidbody body)
	{
		this.player = player;
		spawn = new Pose(player.position, player.rotation);
		Bounds bounds = new Bounds(new Vector3(0f, -0.24f, 0f), new Vector3(1.86f, 1.2f, 4.75f));
		bool flag = true;
		Collider[] componentsInChildren = player.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider.isTrigger || collider is WheelCollider || collider.attachedRigidbody != body || !(collider is BoxCollider boxCollider))
			{
				continue;
			}
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					for (int l = -1; l <= 1; l += 2)
					{
						Vector3 vector = player.InverseTransformPoint(boxCollider.transform.TransformPoint(boxCollider.center + Vector3.Scale(boxCollider.size * 0.5f, new Vector3(j, k, l))));
						if (flag)
						{
							bounds = new Bounds(vector, Vector3.zero);
							flag = false;
						}
						else
						{
							bounds.Encapsulate(vector);
						}
					}
				}
			}
		}
		Vector3 lossyScale = player.lossyScale;
		centre = Vector3.Scale(bounds.center, lossyScale);
		halfSize = Vector3.Scale(bounds.extents, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
		MeshCollider[] array = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None);
		foreach (MeshCollider meshCollider in array)
		{
			if (!(meshCollider.gameObject.scene != player.gameObject.scene) && !meshCollider.isTrigger)
			{
				string text = meshCollider.name.Replace(' ', '_');
				if (RoadSurfaceRegistry.IsRoad(meshCollider))
				{
					roads.Add(meshCollider);
				}
			}
		}
		roadSurfaces = roads.ToArray();
	}

	public bool IsSafe(Vector3 position, Quaternion rotation)
	{
		if (roads.Count == 0)
		{
			return false;
		}
		if (!RoadTrafficSurface.Contains(position + rotation * centre, rotation, halfSize.z * 2f, halfSize.x * 2f, roadSurfaces))
		{
			return false;
		}
		if (!PedestrianGrounding.TryGround(position, out var ground))
		{
			return false;
		}
		Collider[] array = Physics.OverlapBox(position + rotation * centre, halfSize + Vector3.one * 0.15f, rotation, -1, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!collider.transform.IsChildOf(player) && !roads.Contains(collider) && !(collider.bounds.max.y <= ground.point.y + 0.08f))
			{
				return false;
			}
		}
		return true;
	}

	public void Remember()
	{
		Quaternion quaternion = Quaternion.Euler(0f, player.eulerAngles.y, 0f);
		if (Quaternion.Angle(player.rotation, quaternion) > 8f || !IsSafe(player.position, quaternion))
		{
			return;
		}
		if (PedestrianGrounding.TryGround(player.position, out var ground))
		{
			rideHeight = Mathf.Clamp(player.position.y - ground.point.y, 0.9f, 1.2f);
		}
		if (history.Count <= 0 || !(Vector3.Distance(history[history.Count - 1].position, player.position) < 1.5f) || !(Quaternion.Angle(history[history.Count - 1].rotation, quaternion) < 12f))
		{
			history.Add(new Pose(player.position, quaternion));
			if (history.Count > 80)
			{
				history.RemoveAt(0);
			}
		}
	}

	private bool TryPose(Pose candidate, out Pose result)
	{
		result = candidate;
		if (!PedestrianGrounding.TryGround(candidate.position, out var ground))
		{
			return false;
		}
		result.position.y = ground.point.y + rideHeight;
		return IsSafe(result.position, result.rotation);
	}

	public bool TryFind(out Pose result)
	{
		for (int num = history.Count - 1; num >= 0; num--)
		{
			if (TryPose(history[num], out result))
			{
				return true;
			}
		}
		if (TryPose(spawn, out result))
		{
			return true;
		}
		for (int num2 = history.Count - 1; num2 >= 0; num2 -= 5)
		{
			for (int i = 3; i <= 18; i += 3)
			{
				int[] array = new int[2] { -1, 1 };
				foreach (int num3 in array)
				{
					Pose candidate = history[num2];
					candidate.position += candidate.rotation * Vector3.forward * (i * num3);
					if (TryPose(candidate, out result))
					{
						return true;
					}
				}
			}
		}
		RouteManager instance = RouteManager.Instance;
		if ((bool)instance)
		{
			for (int num4 = Mathf.Min(instance.CurrentCheckpoint, instance.routeMarkers.Count - 1); num4 >= 0; num4--)
			{
				if ((bool)instance.routeMarkers[num4])
				{
					Vector3 position = instance.routeMarkers[num4].transform.position;
					Vector3 forward = ((num4 + 1 < instance.routeMarkers.Count && (bool)instance.routeMarkers[num4 + 1]) ? (instance.routeMarkers[num4 + 1].transform.position - position) : (position - ((num4 > 0 && (bool)instance.routeMarkers[num4 - 1]) ? instance.routeMarkers[num4 - 1].transform.position : spawn.position)));
					forward.y = 0f;
					if (!(forward.sqrMagnitude < 0.01f))
					{
						Quaternion r = Quaternion.LookRotation(forward);
						for (int k = 0; k <= 15; k += 3)
						{
							if (TryPose(new Pose(position - forward.normalized * k, r), out result))
							{
								return true;
							}
						}
					}
				}
			}
		}
		result = default;
		return false;
	}
}
