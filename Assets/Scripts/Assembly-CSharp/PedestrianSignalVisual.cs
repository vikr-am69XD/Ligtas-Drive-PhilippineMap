using UnityEngine;

[ExecuteAlways]
public class PedestrianSignalVisual : MonoBehaviour
{
	public IntersectionController intersection;

	public GameObject redMesh;

	public GameObject greenMesh;

	public Light lightSource;

	private void Update()
	{
		bool flag = intersection != null && intersection.PedestriansMayCross;
		TrafficLensAppearance.Apply(redMesh, Color.red, !flag);
		TrafficLensAppearance.Apply(greenMesh, Color.green, flag);
		if (lightSource != null)
		{
			TrafficLightVisuals.AlignSource(lightSource, flag ? greenMesh : redMesh, base.transform.forward);
			lightSource.enabled = true;
			lightSource.color = (flag ? Color.green : Color.red);
		}
	}
}
