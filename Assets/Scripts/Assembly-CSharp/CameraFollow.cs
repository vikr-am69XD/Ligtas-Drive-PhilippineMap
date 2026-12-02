using UnityEngine;

[DefaultExecutionOrder(500)]
public class CameraFollow : MonoBehaviour
{
	[Header("Driver Head Position")]
	public Transform driverSeat;

	public Transform forwardReference;

	[Header("Mouse Look Settings")]
	public float mouseSensitivity = 150f;

	[Header("Look Limits (degrees)")]
	public float maxYaw = 120f;

	public float maxPitch = 40f;

	private float currentYaw;

	private float currentPitch;

	private int settledFrames;

	private void Awake()
	{
		ResetLook();
	}

	private void OnEnable()
	{
		ResetLook();
	}

	public void ResetLook()
	{
		currentYaw = (currentPitch = 0f);
		settledFrames = 0;
		if (!forwardReference && (bool)driverSeat)
		{
			PrometeoCarController componentInParent = driverSeat.GetComponentInParent<PrometeoCarController>();
			forwardReference = (componentInParent ? componentInParent.transform : driverSeat);
		}
		ApplyPose();
	}

	private void ApplyPose()
	{
		if ((bool)driverSeat)
		{
			base.transform.SetPositionAndRotation(driverSeat.position, (forwardReference ? forwardReference.rotation : driverSeat.rotation) * Quaternion.Euler(currentPitch, currentYaw, 0f));
		}
	}

	private void Start()
	{
		if (Time.timeScale > 0f && (!TutorialManager.Instance || !TutorialManager.Instance.IsOpen))
		{
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		}
	}

	private void LateUpdate()
	{
		if ((bool)driverSeat)
		{
			if (!(Time.timeScale > 0f) || Cursor.lockState != CursorLockMode.Locked || !Application.isFocused)
			{
				settledFrames = 0;
				ApplyPose();
				return;
			}
			if (settledFrames++ < 2)
			{
				ApplyPose();
				return;
			}
			ApplyLookDelta(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")));
			ApplyPose();
		}
	}
	public void ApplyLookDelta(Vector2 movement)
	{
		// Mouse axes already contain frame movement. Do not multiply by frame time.
		float scale = mouseSensitivity / 60f * GameSettings.LookSensitivity;
		currentYaw = Mathf.Clamp(currentYaw + movement.x * scale, -maxYaw, maxYaw);
		currentPitch = Mathf.Clamp(currentPitch - movement.y * scale, -maxPitch, maxPitch);
	}

}
