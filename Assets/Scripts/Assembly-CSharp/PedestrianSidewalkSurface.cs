using System;
using UnityEngine;

public static class PedestrianSidewalkSurface
{
	public static bool Contains(Vector3 position)
	{
		for (int i = 0; i < 9; i++)
		{
			Vector3 p = position;
			if (i > 0)
			{
				float f = (float)(i - 1) * MathF.PI / 4f;
				p += new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 0.32f;
			}
			if (!PedestrianGrounding.TryGround(p, out var ground))
			{
				return false;
			}
			string text = ground.collider.name.Replace(' ', '_');
			if (!RoadSurfaceRegistry.IsSidewalk(ground.collider))
			{
				return false;
			}
		}
		for (int j = 0; j < 16; j++)
		{
			float f2 = (float)j * MathF.PI / 8f;
			if (PedestrianGrounding.TryGround(position + new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)) * 5f, out var ground2))
			{
				string text2 = ground2.collider.name.Replace(' ', '_');
				if (RoadSurfaceRegistry.IsRoad(ground2.collider))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool Segment(Vector3 start, Vector3 end)
	{
		int num = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / 0.25f));
		for (int i = 0; i <= num; i++)
		{
			Vector3 vector = Vector3.Lerp(start, end, (float)i / (float)num);
			if (!Contains(vector) || !Clearance(vector))
			{
				return false;
			}
		}
		return true;
	}

	public static bool Clearance(Vector3 point)
	{
		if (!PedestrianGrounding.TryGround(point, out var ground))
		{
			return false;
		}
		Vector3 vector = new Vector3(point.x, ground.point.y + 0.4f, point.z);
		Collider[] array = Physics.OverlapCapsule(vector, vector + Vector3.up * 1.05f, 0.32f, -5121, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!collider.GetComponentInParent<PedestrianImpact>() && !collider.GetComponentInParent<PedestrianGrounding>() && !collider.GetComponentInParent<PrometeoCarController>() && !collider.GetComponentInParent<NPCCarController>() && !collider.GetComponentInParent<VehicleImpact>())
			{
				return false;
			}
		}
		return true;
	}

	public static bool BuildLocalRoute(Vector3 origin, out Vector3[] points)
	{
		points = null;
		if (!Contains(origin) || !Clearance(origin))
		{
			return false;
		}
		float num = 1.5f;
		for (int i = 0; i < 2; i++)
		{
			Vector3 vector = ((i == 0) ? Vector3.forward : Vector3.right);
			float num2 = 0f;
			float num3 = 0f;
			for (float num4 = 0.25f; num4 <= 5f; num4 += 0.25f)
			{
				Vector3 vector2 = origin - vector * num4;
				if (!Contains(vector2) || !Clearance(vector2))
				{
					break;
				}
				num2 = num4;
			}
			for (float num5 = 0.25f; num5 <= 5f; num5 += 0.25f)
			{
				Vector3 vector3 = origin + vector * num5;
				if (!Contains(vector3) || !Clearance(vector3))
				{
					break;
				}
				num3 = num5;
			}
			if (!(num2 + num3 <= num))
			{
				num = num2 + num3;
				points = new Vector3[3]
				{
					origin - vector * num2,
					origin,
					origin + vector * num3
				};
			}
		}
		return points != null;
	}

	public static bool BuildRoute(Vector3 origin, out Vector3[] points)
	{
		for (float num = 0f; num <= 30f; num += 0.75f)
		{
			int num2 = ((num == 0f) ? 1 : Mathf.CeilToInt(num * 8f));
			for (int i = 0; i < num2; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)num2;
				Vector3 vector = origin + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
				if (Contains(vector) && Clearance(vector) && PedestrianGrounding.TryGround(vector, out var ground))
				{
					vector.y = ground.point.y + 0.012f;
					if (BuildLocalRoute(vector, out points))
					{
						return true;
					}
				}
			}
		}
		points = null;
		return false;
	}
}
