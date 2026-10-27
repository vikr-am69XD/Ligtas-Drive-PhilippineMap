using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TurnSignalController : MonoBehaviour
{
	[Header("UI Raw Images")]
	public RawImage leftSignalImage;

	public RawImage rightSignalImage;

	[Header("Blink Settings")]
	public float blinkSpeed = 0.5f;

	private Coroutine leftCoroutine;

	private Coroutine rightCoroutine;

	public bool leftOn;

	public bool rightOn;

	private void Start()
	{
		leftSignalImage.enabled = false;
		rightSignalImage.enabled = false;
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Q))
		{
			leftOn = !leftOn;
			if (rightOn)
			{
				rightOn = false;
				StopRightSignal();
			}
			if (leftOn)
			{
				leftCoroutine = StartCoroutine(BlinkLeftSignal());
			}
			else
			{
				StopLeftSignal();
			}
		}
		if (Input.GetKeyDown(KeyCode.E))
		{
			rightOn = !rightOn;
			if (leftOn)
			{
				leftOn = false;
				StopLeftSignal();
			}
			if (rightOn)
			{
				rightCoroutine = StartCoroutine(BlinkRightSignal());
			}
			else
			{
				StopRightSignal();
			}
		}
	}

	private IEnumerator BlinkLeftSignal()
	{
		while (true)
		{
			leftSignalImage.enabled = !leftSignalImage.enabled;
			yield return new WaitForSeconds(blinkSpeed);
		}
	}

	private IEnumerator BlinkRightSignal()
	{
		while (true)
		{
			rightSignalImage.enabled = !rightSignalImage.enabled;
			yield return new WaitForSeconds(blinkSpeed);
		}
	}

	private void StopLeftSignal()
	{
		if (leftCoroutine != null)
		{
			StopCoroutine(leftCoroutine);
		}
		leftSignalImage.enabled = false;
	}

	private void StopRightSignal()
	{
		if (rightCoroutine != null)
		{
			StopCoroutine(rightCoroutine);
		}
		rightSignalImage.enabled = false;
	}
}
