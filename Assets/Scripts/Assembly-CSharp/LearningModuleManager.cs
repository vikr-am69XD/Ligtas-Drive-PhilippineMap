using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LearningModuleManager : MonoBehaviour
{
	[Header("Checklist UI")]
	public TextMeshProUGUI engineTask;

	public TextMeshProUGUI leftMirrorTask;

	public TextMeshProUGUI rightMirrorTask;

	public TextMeshProUGUI seatbeltTask;

	public TextMeshProUGUI handbrakeTask;

	public TextMeshProUGUI stopSignTask;

	public GameObject checklistCanvas;

	[Header("Car Controls UI")]
	public GameObject carControlsCanvas;

	public TextMeshProUGUI stopSignInstructionText;

	[Header("Score Screen UI")]
	public GameObject scoreScreenCanvas;

	public TextMeshProUGUI scoreMessage;

	[Header("References")]
	public Camera playerCamera;

	public float interactDistance = 3f;

	[Header("Car")]
	public PrometeoCarController carController;

	private bool engineDone;

	private bool leftMirrorDone;

	private bool rightMirrorDone;

	private bool seatbeltDone;

	private bool handbrakeDone;

	private bool stopSignDone;

	private bool moduleCompleted;

	private Vector3 startPosition;

	private Quaternion startRotation;

	public bool EngineStarted => engineDone;

	private void Start()
	{
		UpdateChecklist();
		startPosition = carController.transform.position;
		startRotation = carController.transform.rotation;
		carController.enabled = false;
		checklistCanvas.SetActive(value: true);
		carControlsCanvas.SetActive(value: false);
		scoreScreenCanvas.SetActive(value: false);
		if (stopSignInstructionText != null)
		{
			stopSignInstructionText.gameObject.SetActive(value: false);
		}
	}

	private void Update()
	{
		if (!moduleCompleted)
		{
			HandleEngineStart();
			HandleInteraction();
		}
	}

	private void HandleEngineStart()
	{
		if (!engineDone && Input.GetKey(KeyCode.Space) && Input.GetKey(KeyCode.R))
		{
			engineDone = true;
			Debug.Log("Engine Started");
			UpdateChecklist();
		}
	}

	private void HandleInteraction()
	{
		if (!Input.GetKeyDown(KeyCode.F) || !Physics.Raycast(playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)), out var hitInfo, interactDistance))
		{
			return;
		}
		InteractableTask component = hitInfo.collider.GetComponent<InteractableTask>();
		if (!(component != null) || component.completed)
		{
			return;
		}
		component.completed = true;
		switch (component.taskType)
		{
		case InteractableTask.TaskType.LeftMirror:
			leftMirrorDone = true;
			break;
		case InteractableTask.TaskType.RightMirror:
			rightMirrorDone = true;
			break;
		case InteractableTask.TaskType.Seatbelt:
			seatbeltDone = true;
			break;
		case InteractableTask.TaskType.Handbrake:
			if (engineDone && leftMirrorDone && rightMirrorDone && seatbeltDone)
			{
				handbrakeDone = true;
				carController.enabled = true;
				carController.isNPC = false;
				checklistCanvas.SetActive(value: false);
				carControlsCanvas.SetActive(value: true);
				if (stopSignInstructionText != null)
				{
					stopSignInstructionText.gameObject.SetActive(value: true);
				}
				Debug.Log("Handbrake released — now drive to stop sign");
			}
			break;
		}
		UpdateChecklist();
		Debug.Log(component.taskType.ToString() + " completed");
	}

	public void OnStopSignPassed()
	{
		stopSignDone = true;
		if (stopSignInstructionText != null)
		{
			stopSignInstructionText.gameObject.SetActive(value: false);
		}
		UpdateChecklist();
		moduleCompleted = true;
		ShowScoreScreen(passed: true);
	}

	public void OnStopSignFailed()
	{
		stopSignDone = false;
		if (stopSignInstructionText != null)
		{
			stopSignInstructionText.gameObject.SetActive(value: false);
		}
		moduleCompleted = true;
		ShowScoreScreen(passed: false);
	}

	private void ShowScoreScreen(bool passed)
	{
		checklistCanvas.SetActive(value: false);
		carControlsCanvas.SetActive(value: false);
		scoreScreenCanvas.SetActive(value: true);
		scoreMessage.text = (passed ? "<color=green>You Passed!</color>" : "<color=red>You Failed!</color>");
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		Time.timeScale = 0f;
	}

	public void RetryModule()
	{
		SceneTransition.Go(SceneManager.GetActiveScene().name);
		Time.timeScale = 1f;
	}

	public void ExitModule()
	{
		Debug.Log("Exit pressed — implement your exit logic here");
	}

	private void UpdateChecklist()
	{
		engineTask.text = (engineDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Hold Space. Press R to start.";
		leftMirrorTask.text = (leftMirrorDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Look at the left mirror. Press F.";
		rightMirrorTask.text = (rightMirrorDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Look at the right mirror. Press F.";
		seatbeltTask.text = (seatbeltDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Seat belt: look at it. Press F.";
		handbrakeTask.text = (handbrakeDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Release handbrake: look at it. Press F.";
		stopSignTask.text = (stopSignDone ? "<color=green>[DONE]</color> " : "[ ] ") + "Stop at the sign. Wait 2 seconds.";
	}
}
