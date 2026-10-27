using UnityEngine;

public class AutoMeshSetup : MonoBehaviour
{
	[Header("Settings")]
	[Tooltip("If true, sets MeshCollider as convex (needed for Rigidbody objects)")]
	public bool makeConvex;

	[Tooltip("If true, skips objects that already have a collider")]
	public bool skipExistingColliders = true;

	[Tooltip("If true, also processes inactive GameObjects")]
	public bool includeInactive = true;

	[Header("Info")]
	[HideInInspector]
	public int lastProcessedCount;

	[HideInInspector]
	public int lastSkippedCount;

	public void RunSetup()
	{
		lastProcessedCount = 0;
		lastSkippedCount = 0;
		ProcessObject(base.gameObject);
		Debug.Log($"[AutoMeshSetup] Done! Processed: {lastProcessedCount}, Skipped: {lastSkippedCount}");
	}

	private void ProcessObject(GameObject obj)
	{
		MeshFilter[] componentsInChildren = obj.GetComponentsInChildren<MeshFilter>(includeInactive);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter == null || meshFilter.sharedMesh == null)
			{
				continue;
			}
			GameObject gameObject = meshFilter.gameObject;
			if (skipExistingColliders && gameObject.GetComponent<Collider>() != null)
			{
				lastSkippedCount++;
				continue;
			}
			MeshCollider component = gameObject.GetComponent<MeshCollider>();
			if (component != null)
			{
				Object.Destroy(component);
			}
			MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
			meshCollider.sharedMesh = meshFilter.sharedMesh;
			meshCollider.convex = makeConvex;
			lastProcessedCount++;
			Debug.Log("[AutoMeshSetup] Added MeshCollider to: " + gameObject.name);
		}
	}
}
