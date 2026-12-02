using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class IntersectionOccupancy : MonoBehaviour
{
	public bool Occupied
	{
		get
		{
			BoxCollider component = GetComponent<BoxCollider>();
			Collider[] array = Physics.OverlapBox(base.transform.TransformPoint(component.center), Vector3.Scale(component.size * 0.5f, base.transform.lossyScale), base.transform.rotation, -1, QueryTriggerInteraction.Ignore);
			foreach (Collider collider in array)
			{
				if (collider.GetComponentInParent<PrometeoCarController>() != null || collider.GetComponentInParent<CarAIController>() != null || collider.GetComponentInParent<PedestrianWalker>() != null)
				{
					return true;
				}
			}
			return false;
		}
	}

	public bool Contains(Vector3 position)
	{
		return GetComponent<BoxCollider>().bounds.Contains(position);
	}
}
