using UnityEngine;

public class StopScript : MonoBehaviour
{
	[Tooltip("If true the car that touches the trigger will stop.")]
	public bool stop = true;

	public int priority;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void FixedUpdate()
	{
		priority = 0;
	}

	private void OnTriggerStay(Collider other)
	{
		CarAIController component = other.gameObject.GetComponent<CarAIController>();
		if (component != null)
		{
			priority++;
			if (stop && !component.objectDetected)
			{
				component.SetSpeed(0);
				component.CheckPointSearch = false;
			}
			if (!stop && !component.objectDetected)
			{
				component.SetSpeed(component.speedLimit);
				component.CheckPointSearch = true;
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		CarAIController component = other.gameObject.GetComponent<CarAIController>();
		if (component != null)
		{
			component.SetSpeed(component.speedLimit);
			component.CheckPointSearch = true;
		}
	}
}
