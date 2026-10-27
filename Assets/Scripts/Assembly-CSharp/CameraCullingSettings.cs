using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraCullingSettings : MonoBehaviour
{
	[Min(200f)]
	public float mainViewDistance = 500f;

	[Min(80f)]
	public float mainTrafficDistance = 180f;

	[Min(80f)]
	public float mirrorViewDistance = 180f;

	[Min(60f)]
	public float mirrorTrafficDistance = 120f;

	public bool occlusionCulling = true;

	private float[] mainDistances;

	private float[] mirrorDistances;

	public int WorldMask => -5121;

	private void OnEnable()
	{
		Apply();
	}

	public void Apply()
	{
		Camera component = GetComponent<Camera>();
		component.farClipPlane = mainViewDistance;
		component.useOcclusionCulling = occlusionCulling;
		component.cullingMask &= WorldMask;
		mainDistances = Distances(mainViewDistance, mainTrafficDistance);
		mirrorDistances = Distances(mirrorViewDistance, mirrorTrafficDistance);
		component.layerCullDistances = mainDistances;
	}

	private static float[] Distances(float scenery, float traffic)
	{
		float[] array = new float[32];
		for (int i = 0; i < 32; i++)
		{
			array[i] = scenery;
		}
		int num = LayerMask.NameToLayer("Vehicle");
		if (num >= 0)
		{
			array[num] = Mathf.Min(traffic, scenery);
		}
		return array;
	}

	public void ApplyToMirror(Camera camera)
	{
		if (mirrorDistances == null)
		{
			Apply();
		}
		camera.farClipPlane = Mathf.Min(mainViewDistance, mirrorViewDistance);
		camera.layerCullDistances = mirrorDistances;
		camera.cullingMask &= WorldMask;
		camera.useOcclusionCulling = occlusionCulling;
	}
}
