using UnityEngine;

public class PlayerOnlyBoundary : MonoBehaviour
{
	public const int BoundaryLayer = 10;

	public const int PlayerLayer = 11;

	private void Awake()
	{
		ConfigureLayers();
	}

	public static void ConfigureLayers()
	{
		for (int i = 0; i < 32; i++)
		{
			Physics.IgnoreLayerCollision(10, i, i != 11);
		}
	}

	private void OnDrawGizmosSelected()
	{
		BoxCollider component = GetComponent<BoxCollider>();
		if ((bool)component)
		{
			Gizmos.matrix = base.transform.localToWorldMatrix;
			Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
			Gizmos.DrawCube(component.center, component.size);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireCube(component.center, component.size);
		}
	}
}
