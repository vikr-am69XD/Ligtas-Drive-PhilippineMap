using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultScreenButtons : MonoBehaviour
{
	public void RestartLevel()
	{
		Time.timeScale = 1f;
		SceneTransition.Go(SceneManager.GetActiveScene().name);
	}

	public void GoToMainMenu()
	{
		Time.timeScale = 1f;
		SceneTransition.Go("mainMenu");
	}
}
