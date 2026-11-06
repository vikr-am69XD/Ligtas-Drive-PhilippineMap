using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
	[Header("UI Elements")]
	public GameObject tutorialPanel;

	public TextMeshProUGUI tutorialText;

	private readonly Queue<string> pending = new Queue<string>();

	public static TutorialManager Instance { get; private set; }

	public bool IsOpen
	{
		get
		{
			if (tutorialPanel != null)
			{
				return tutorialPanel.activeSelf;
			}
			return false;
		}
	}

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			Instance = this;
		}
	}

	private void Start()
	{
		if (tutorialPanel != null)
		{
			tutorialPanel.SetActive(value: false);
		}
	}

	public void ShowTutorial(string message)
	{
		if (IsOpen)
		{
			pending.Enqueue(message);
		}
		else if (tutorialPanel != null && tutorialText != null)
		{
			tutorialText.text = message;
			tutorialPanel.SetActive(value: true);
			Time.timeScale = 0f;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}
	}

	public void CloseTutorial()
	{
		if (tutorialPanel != null)
		{
			tutorialPanel.SetActive(value: false);
			if (pending.Count > 0)
			{
				ShowTutorial(pending.Dequeue());
				return;
			}
			Time.timeScale = 1f;
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		}
	}

	private void Update()
	{
		if (IsOpen && Input.GetKeyDown(KeyCode.Return))
		{
			CloseTutorial();
		}
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}
}
