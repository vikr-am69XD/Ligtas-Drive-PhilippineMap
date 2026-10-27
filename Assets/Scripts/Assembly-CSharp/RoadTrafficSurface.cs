using UnityEngine;

public static class RoadTrafficSurface
{
	private static readonly RaycastHit[] hits = new RaycastHit[48];

	public static bool Contains(Vector3 position, Quaternion rotation, float length, float width, Collider[] roads)
	{
		if (roads == null || roads.Length == 0)
		{
			return false;
		}
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				Vector3 vector = position + rotation * new Vector3((float)i * (width * 0.5f + 0.15f), 0f, (float)j * (length * 0.5f + 0.15f));
				if (!PedestrianGrounding.TryGround(vector, out var ground) || ground.point.y > 0.18f)
				{
					return false;
				}
				bool flag = false;
				Collider[] array = roads;
				for (int k = 0; k < array.Length; k++)
				{
					if (array[k] == ground.collider)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					int num = Physics.RaycastNonAlloc(vector + Vector3.up * 2.5f, Vector3.down, hits, 8f, -3265, QueryTriggerInteraction.Ignore);
					for (int l = 0; l < num; l++)
					{
						if (flag)
						{
							break;
						}
						if (!(hits[l].normal.y > 0.7f) || !(ground.point.y - hits[l].point.y < 0.05f))
						{
							continue;
						}
						array = roads;
						for (int k = 0; k < array.Length; k++)
						{
							if (array[k] == hits[l].collider)
							{
								flag = true;
								break;
							}
						}
					}
				}
				if (!flag)
				{
					return false;
				}
			}
		}
		return true;
	}
}
