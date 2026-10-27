using UnityEngine;

[ExecuteAlways]
public class TrafficLightVisuals : MonoBehaviour
{
	public IntersectionStopPoint linkedStopPoint;

	public GameObject redMesh;

	public GameObject yellowMesh;

	public GameObject greenMesh;

	public Light trafficLightSource;

	public Color redColor = Color.red;

	public Color yellowColor = Color.yellow;

	public Color greenColor = Color.green;

	public float yellowDuration = 2f;

	private void OnEnable()
	{
		if (linkedStopPoint != null)
		{
			linkedStopPoint.SignalChanged += Refresh;
		}
		Refresh();
	}

	private void OnDisable()
	{
		if (linkedStopPoint != null)
		{
			linkedStopPoint.SignalChanged -= Refresh;
		}
	}

	private void Refresh()
	{
		IntersectionStopPoint.SignalState num = ((linkedStopPoint != null) ? linkedStopPoint.signalState : IntersectionStopPoint.SignalState.Red);
		bool flag = num == IntersectionStopPoint.SignalState.Red;
		bool flag2 = num == IntersectionStopPoint.SignalState.Yellow;
		TrafficLensAppearance.Apply(redMesh, redColor, flag);
		TrafficLensAppearance.Apply(yellowMesh, yellowColor, flag2);
		TrafficLensAppearance.Apply(greenMesh, greenColor, !flag && !flag2);
		if (trafficLightSource != null)
		{
			AlignSource(trafficLightSource, flag ? redMesh : (flag2 ? yellowMesh : greenMesh), linkedStopPoint ? (-linkedStopPoint.transform.forward) : base.transform.forward);
			trafficLightSource.color = (flag ? redColor : (flag2 ? yellowColor : greenColor));
			trafficLightSource.intensity = 3f;
			trafficLightSource.enabled = true;
		}
	}

	public static void AlignSource(Light source, GameObject lens, Vector3 outward)
	{
		if ((bool)source && (bool)lens)
		{
			Renderer componentInChildren = lens.GetComponentInChildren<Renderer>();
			if ((bool)componentInChildren)
			{
				outward.Normalize();
				source.transform.SetPositionAndRotation(componentInChildren.bounds.center + outward * 0.015f, Quaternion.LookRotation(outward, Vector3.up));
			}
		}
	}
}
