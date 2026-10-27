using UnityEngine;
using UnityEngine.AI;

public class PedestrianWander : MonoBehaviour
{
	public float wanderRadius = 15f;

	public float waitTimer = 3f;

	private void Start()
	{
		NavMeshAgent component = GetComponent<NavMeshAgent>();
		if ((bool)component)
		{
			component.enabled = false;
		}
		SidewalkPedestrian sidewalkPedestrian = GetComponent<SidewalkPedestrian>();
		if (!sidewalkPedestrian)
		{
			sidewalkPedestrian = base.gameObject.AddComponent<SidewalkPedestrian>();
		}
		sidewalkPedestrian.pauseSeconds = waitTimer;
		sidewalkPedestrian.animator = GetComponentInChildren<Animator>();
		sidewalkPedestrian.RepairRoute();
		base.enabled = false;
	}

	public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
	{
		if (PedestrianSidewalkSurface.BuildRoute(origin, out var points))
		{
			return points[1];
		}
		return origin;
	}
}
