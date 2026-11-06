using UnityEngine;

public class PauseManager : MonoBehaviour
{
	public GameObject pauseMenu;

	public GameObject playerHUD;

	private bool isPaused;

	private bool hudWasVisible;

	private float previousTimeScale = 1f;

	private CursorLockMode previousCursorLock;

	private bool previousCursorVisible;

	public bool IsPaused => isPaused;

	private bool AnotherModalOpen
	{
		get
		{
			if(ViolationFeedback.Instance&&ViolationFeedback.Instance.BlocksGameplay)return true;
			if (!SceneTransition.IsLoading && (!TutorialManager.Instance || !TutorialManager.Instance.IsOpen))
			{
				if ((bool)RuleBasedAI.Instance)
				{
					return RuleBasedAI.Instance.ResultsShown;
				}
				return false;
			}
			return true;
		}
	}

	private void Awake()
	{
		if ((bool)pauseMenu)
		{
			pauseMenu.SetActive(value: false);
		}
	}

	private void Update()
	{
		if (!AnotherModalOpen && Input.GetKeyDown(KeyCode.Escape))
		{
			if (isPaused)
			{
				ResumeGame();
			}
			else
			{
				PauseGame();
			}
		}
	}

	public void PauseGame()
	{
		if ((bool)pauseMenu && !isPaused && !AnotherModalOpen)
		{
			previousTimeScale = ((Time.timeScale > 0f) ? Time.timeScale : 1f);
			previousCursorLock = Cursor.lockState;
			previousCursorVisible = Cursor.visible;
			hudWasVisible = (bool)playerHUD && playerHUD.activeSelf;
			pauseMenu.SetActive(value: true);
			pauseMenu.transform.SetAsLastSibling();
			if ((bool)playerHUD && !pauseMenu.transform.IsChildOf(playerHUD.transform) && !base.transform.IsChildOf(playerHUD.transform))
			{
				playerHUD.SetActive(value: false);
			}
			Time.timeScale = 0f;
			isPaused = true;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}
	}

	public void ResumeGame()
	{
		if (isPaused && !SceneTransition.IsLoading)
		{
			if ((bool)pauseMenu)
			{
				pauseMenu.SetActive(value: false);
			}
			if ((bool)playerHUD)
			{
				playerHUD.SetActive(hudWasVisible);
			}
			Time.timeScale = previousTimeScale;
			isPaused = false;
			Cursor.lockState = previousCursorLock;
			Cursor.visible = previousCursorVisible;
		}
	}

	public void RestartLevel()
	{
		if (SceneTransition.IsLoading) return;
		isPaused = false;
		if(pauseMenu) pauseMenu.SetActive(false);
		Time.timeScale = 1f;
		SceneTransition.Go(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
	}

	public void ExitToMainMenu()
	{
		if (!SceneTransition.IsLoading)
		{
			isPaused = false;
			if ((bool)pauseMenu)
			{
				pauseMenu.SetActive(value: false);
			}
			Time.timeScale = 1f;
			SceneTransition.Go("mainMenu");
		}
	}
}
