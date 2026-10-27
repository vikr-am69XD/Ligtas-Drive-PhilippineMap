using System.Collections.Generic;
using UnityEngine;

public class PedestrianWalker : MonoBehaviour
{
	[Header("Path Setup")]
	public WaypointManager waypointManager;

	[Header("Movement Settings")]
	public float walkSpeed = 1.2f;

	public float turnSpeed = 5f;

	public float reachDistance = 0.2f;

	[Header("Testing")]
	[Tooltip("Check this to make her walk immediately when the game starts.")]
	public bool walkOnStart;

	public IntersectionController signalIntersection;

	private Animator animator;

	private List<Transform> waypoints = new List<Transform>();

	private int currentWaypointIndex;

	private bool isMoving;

	private void Start()
	{
		animator = GetComponent<Animator>();
		if (animator != null)
		{
			animator.applyRootMotion = false;
		}
		if (waypointManager != null)
		{
			waypoints = waypointManager.GetWaypoints();
		}
		else
		{
			Debug.LogError("[PedestrianWalker] No WaypointManager assigned to " + base.gameObject.name);
		}
		if (walkOnStart)
		{
			StartWalking();
		}
	}

	private void Update()
	{
		if (!isMoving || waypoints.Count == 0 || currentWaypointIndex >= waypoints.Count)
		{
			return;
		}
		Transform transform = waypoints[currentWaypointIndex];
		if (signalIntersection != null && signalIntersection.crossing != null)
		{
			IntersectionOccupancy crossing = signalIntersection.crossing;
			Vector3 position = Vector3.MoveTowards(base.transform.position, transform.position, walkSpeed * Time.deltaTime + 0.5f);
			if (!crossing.Contains(base.transform.position) && crossing.Contains(position) && !signalIntersection.PedestriansMayCross)
			{
				if (animator != null)
				{
					animator.SetBool("isWalking", value: false);
				}
				return;
			}
			if (animator != null)
			{
				animator.SetBool("isWalking", value: true);
			}
		}
		Vector3 forward = transform.position - base.transform.position;
		forward.y = 0f;
		if (forward.magnitude > reachDistance)
		{
			Quaternion b = Quaternion.LookRotation(forward);
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, b, Time.deltaTime * turnSpeed);
			Vector3 position2 = transform.position;
			position2.y = base.transform.position.y;
			base.transform.position = Vector3.MoveTowards(base.transform.position, position2, walkSpeed * Time.deltaTime);
		}
		else
		{
			currentWaypointIndex++;
			if (currentWaypointIndex >= waypoints.Count)
			{
				StopWalking();
			}
		}
	}

	public void StartWalking()
	{
		if (waypoints.Count > 0 && currentWaypointIndex < waypoints.Count)
		{
			isMoving = true;
			if (animator != null)
			{
				animator.SetBool("isWalking", value: true);
			}
		}
	}

	public void StopWalking()
	{
		isMoving = false;
		if (animator != null)
		{
			animator.SetBool("isWalking", value: false);
		}
	}
}
