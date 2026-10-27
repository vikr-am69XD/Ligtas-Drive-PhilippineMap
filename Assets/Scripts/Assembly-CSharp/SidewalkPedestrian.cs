using UnityEngine;

public class SidewalkPedestrian : MonoBehaviour
{
	public Vector3[] sidewalkPoints;

	public float walkSpeed = 1.1f;

	public float pauseSeconds = 2f;

	public Animator animator;

	private int index = 1;

	private int direction = 1;

	private float wait;

	private float blockedSeconds;

	private void Start()
	{
		if (!animator)
		{
			animator = GetComponentInChildren<Animator>();
		}
		wait = Random.Range(0f, pauseSeconds);
		if ((bool)animator)
		{
			animator.applyRootMotion = false;
		}
		RepairRoute();
	}

	public bool RepairRoute()
	{
		bool flag = sidewalkPoints != null && sidewalkPoints.Length >= 2 && PedestrianSidewalkSurface.Contains(base.transform.position) && PedestrianSidewalkSurface.Clearance(base.transform.position);
		if (flag)
		{
			for (int i = 1; i < sidewalkPoints.Length; i++)
			{
				if (!PedestrianSidewalkSurface.Segment(sidewalkPoints[i - 1], sidewalkPoints[i]))
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			return true;
		}
		if (!PedestrianSidewalkSurface.BuildRoute(base.transform.position, out var points))
		{
			sidewalkPoints = null;
			Animate(walking: false);
			return false;
		}
		sidewalkPoints = points;
		base.transform.position = points[1];
		index = 2;
		direction = 1;
		return true;
	}

	private void Update()
	{
		Step(Time.deltaTime);
	}

	public void Step(float deltaTime)
	{
		if (deltaTime <= 0f || sidewalkPoints == null || sidewalkPoints.Length < 2)
		{
			return;
		}
		if (wait > 0f)
		{
			wait -= deltaTime;
			Animate(walking: false);
			return;
		}
		Vector3 vector = sidewalkPoints[index];
		vector.y = base.transform.position.y;
		Vector3 forward = vector - base.transform.position;
		if (forward.sqrMagnitude < 0.06f)
		{
			index += direction;
			if (index >= sidewalkPoints.Length)
			{
				direction = -1;
				index = sidewalkPoints.Length - 2;
				wait = Random.Range(pauseSeconds * 0.5f, pauseSeconds * 1.5f);
			}
			else if (index < 0)
			{
				direction = 1;
				index = 1;
				wait = Random.Range(pauseSeconds * 0.5f, pauseSeconds * 1.5f);
			}
			Animate(walking: false);
			return;
		}
		float num = walkSpeed * deltaTime;
		Vector3 vector2 = Vector3.MoveTowards(base.transform.position, vector, num);
		Collider[] array = Physics.OverlapSphere(vector2 + Vector3.up * 0.8f, 0.48f, -1, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			PedestrianImpact componentInParent = array[i].GetComponentInParent<PedestrianImpact>();
			if ((bool)componentInParent && componentInParent.gameObject != base.gameObject)
			{
				Animate(walking: false);
				blockedSeconds += deltaTime;
				if (blockedSeconds > 1.5f)
				{
					Backtrack();
					wait = Random.Range(0.2f, 0.5f);
					blockedSeconds = 0f;
				}
				return;
			}
		}
		if (!PedestrianSidewalkSurface.Contains(vector2) || !PedestrianGrounding.TryGround(vector2, out var ground) || Mathf.Abs(ground.point.y - base.transform.position.y) > 1.1f)
		{
			Replan();
			return;
		}
		Vector3 vector3 = new Vector3(base.transform.position.x, ground.point.y, base.transform.position.z);
		RaycastHit[] array2 = Physics.CapsuleCastAll(vector3 + Vector3.up * 0.34f, vector3 + Vector3.up * 1.5f, 0.27f, forward.normalized, num + 0.12f, -5121, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (raycastHit.normal.y < 0.6f && !raycastHit.collider.transform.IsChildOf(base.transform))
			{
				Replan();
				return;
			}
		}
		blockedSeconds = 0f;
		base.transform.position = vector2;
		base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), deltaTime * 5f);
		Animate(walking: true);
	}

	private void Backtrack()
	{
		direction = -direction;
		index = Mathf.Clamp(index + direction, 0, sidewalkPoints.Length - 1);
	}

	private void Replan()
	{
		Animate(walking: false);
		wait = 0.3f;
		if (!PedestrianSidewalkSurface.BuildLocalRoute(base.transform.position, out var points))
		{
			Backtrack();
			return;
		}
		sidewalkPoints = points;
		index = ((!(Vector3.Distance(base.transform.position, points[0]) > Vector3.Distance(base.transform.position, points[2]))) ? 2 : 0);
		direction = ((index != 0) ? 1 : (-1));
		blockedSeconds = 0f;
	}

	private void Animate(bool walking)
	{
		if ((bool)animator)
		{
			animator.SetBool("isWalking", walking);
		}
	}
}
