using UnityEngine;

public class playButtonScript : MonoBehaviour
{
	public void Play()
	{
		SceneTransition.Go("level 1");
	}

	public void TutorialModule()
	{
		SceneTransition.Go("TutorialModule");
	}

	public void TrafficSignModule()
	{
		SceneTransition.Go("TrafficSignModule");
	}

	public void PedestrianModule()
	{
		SceneTransition.Go("PedestrianAndYieldingModule");
	}

	public void AdaptiveModule()
	{
		SceneTransition.Go("AdaptiveModule");
	}

	public void Quit()
	{
		Application.Quit();
	}
}
