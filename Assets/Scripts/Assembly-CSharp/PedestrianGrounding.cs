using UnityEngine;

[DefaultExecutionOrder(1500)]
public class PedestrianGrounding : MonoBehaviour
{
	public Animator animator;

	public float soleDepth = 0.07f;

	public float fallbackFootOffset;

	private static readonly RaycastHit[] hits = new RaycastHit[48];

	private Transform left;

	private Transform right;

	public float GroundHeight { get; private set; }

	public float FootClearance { get; private set; }

	private void OnEnable()
	{
		if (!animator)
		{
			animator = GetComponentInChildren<Animator>();
		}
		if ((bool)animator && (bool)animator.avatar && animator.avatar.isHuman)
		{
			left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
			right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
		}
	}

	private void LateUpdate()
	{
		CorrectGrounding();
	}

	public void CorrectGrounding()
	{
		if (TryGround(base.transform.position, out var ground))
		{
			float num = (((bool)left && (bool)right) ? (Mathf.Min(left.position.y, right.position.y) - soleDepth) : (base.transform.position.y + fallbackFootOffset));
			float num2 = ground.point.y + 0.012f - num;
			Vector3 position = base.transform.position;
			position.y += num2;
			base.transform.position = position;
			GroundHeight = ground.point.y;
			FootClearance = num + num2 - ground.point.y;
		}
	}

	public static bool TryGround(Vector3 p, out RaycastHit ground)
	{
		int num = Physics.RaycastNonAlloc(p + Vector3.up * 2.5f, Vector3.down, hits, 8f, -3265, QueryTriggerInteraction.Ignore);
		ground = default;
		bool result = false;
		float num2 = float.NegativeInfinity;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!(raycastHit.normal.y < 0.7f) && !(raycastHit.point.y > p.y + 1.3f) && !raycastHit.collider.GetComponentInParent<PedestrianGrounding>() && !raycastHit.collider.GetComponentInParent<PrometeoCarController>() && raycastHit.point.y > num2)
			{
				ground = raycastHit;
				num2 = raycastHit.point.y;
				result = true;
			}
		}
		return result;
	}
}
