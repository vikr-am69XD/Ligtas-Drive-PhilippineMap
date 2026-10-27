using System.Collections;
using TMPro;
using UnityEngine;

public class ViolationUI : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("TextMeshPro text element for feedback messages")]
	public TextMeshProUGUI messageText;

	public CanvasGroup feedbackGroup;

	[Tooltip("How long the message stays on screen")]
	public float displayDuration = 2f;

	[Tooltip("How fast the message fades out")]
	public float fadeDuration = 0.5f;

	private Coroutine currentCoroutine;

	private void Start()
	{
		if (messageText != null)
		{
			SetAlpha(0f);
		}
	}

	public void ShowMessage(string message, Color color)
	{
		if (!(messageText == null))
		{
			messageText.gameObject.SetActive(value: true);
			if (currentCoroutine != null)
			{
				StopCoroutine(currentCoroutine);
			}
			currentCoroutine = StartCoroutine(DisplayMessage(message, color));
		}
	}

	private IEnumerator DisplayMessage(string message, Color color)
	{
		messageText.text = message;
		messageText.color = color;
		SetAlpha(1f);
		yield return new WaitForSecondsRealtime(displayDuration);
		float elapsed = 0f;
		while (elapsed < fadeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			SetAlpha(Mathf.Lerp(1f, 0f, elapsed / fadeDuration));
			yield return null;
		}
		SetAlpha(0f);
		currentCoroutine = null;
	}

	private void SetAlpha(float value)
	{
		if ((bool)feedbackGroup)
		{
			feedbackGroup.alpha = value;
			messageText.alpha = 1f;
		}
		else
		{
			messageText.alpha = value;
		}
	}
}
