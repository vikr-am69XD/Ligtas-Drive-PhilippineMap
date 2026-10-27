using UnityEngine;

public class MarkerAnimation : MonoBehaviour
{
	[Header("Animation Settings")]
	[Tooltip("How fast the marker spins (degrees per second)")]
	public float spinSpeed = 90f;

	[Tooltip("How fast the marker bobs up and down")]
	public float bobSpeed = 2f;

	[Tooltip("How high and low the marker travels from its center")]
	public float bobHeight = 0.5f;

	private Vector3 startPosition;

	private void Start()
	{
		startPosition = base.transform.position;
	}

	private void Update()
	{
		base.transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
		float y = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
		base.transform.position = new Vector3(startPosition.x, y, startPosition.z);
	}
}
