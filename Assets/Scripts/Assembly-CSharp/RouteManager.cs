using System.Collections.Generic;
using UnityEngine;

public class RouteManager : MonoBehaviour
{
	public enum RouteChoice
	{
		A = 0,
		B = 1
	}

	[Header("In-World Markers")]
	[Tooltip("Drag your 3D floating markers here in order")]
	public List<GameObject> routeMarkers = new List<GameObject>();

	public RouteChoice selectedRoute;

	public List<GameObject> availableRoutes = new List<GameObject>();

	private int currentIndex;

	public bool finishOnLastCheckpoint;

	public static RouteManager Instance { get; private set; }

	public bool RouteCompleted
	{
		get
		{
			if (routeMarkers.Count > 0)
			{
				return currentIndex >= routeMarkers.Count;
			}
			return false;
		}
	}

	public int CurrentCheckpoint => currentIndex;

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
		if (availableRoutes.Count > 0 && Object.FindFirstObjectByType<DynamicDirector>() == null)
		{
			SelectRoute((int)selectedRoute);
			return;
		}
		foreach (GameObject routeMarker in routeMarkers)
		{
			if (routeMarker != null)
			{
				routeMarker.SetActive(value: false);
			}
		}
		if (routeMarkers.Count > 0 && routeMarkers[0] != null)
		{
			routeMarkers[0].SetActive(value: true);
		}
	}

	public void CheckpointReached(GameObject markerHit)
	{
		if (currentIndex >= routeMarkers.Count || !(markerHit == routeMarkers[currentIndex]))
		{
			return;
		}
		routeMarkers[currentIndex].SetActive(value: false);
		currentIndex++;
		if (currentIndex < routeMarkers.Count && routeMarkers[currentIndex] != null)
		{
			routeMarkers[currentIndex].SetActive(value: true);
			return;
		}
		Debug.Log("[Route Manager] Final destination reached!");
		ModuleCourse component = GetComponent<ModuleCourse>();
		if ((!(component != null) || !component.FinishLeg()) && finishOnLastCheckpoint && RuleBasedAI.Instance != null)
		{
			RuleBasedAI.Instance.ShowResults();
		}
	}

	public void SelectRoute(int index)
	{
		if (index < 0 || index >= availableRoutes.Count || availableRoutes[index] == null)
		{
			return;
		}
		foreach (GameObject availableRoute in availableRoutes)
		{
			if (availableRoute == null)
			{
				continue;
			}
			RouteChallengeCoverage component = availableRoute.GetComponent<RouteChallengeCoverage>();
			if (component != null)
			{
				foreach (GameObject challenge in component.challenges)
				{
					if (challenge != null)
					{
						challenge.SetActive(value: false);
					}
				}
			}
			availableRoute.SetActive(value: false);
		}
		GameObject gameObject = availableRoutes[index];
		selectedRoute = (RouteChoice)index;
		gameObject.SetActive(value: true);
		RouteChallengeCoverage component2 = gameObject.GetComponent<RouteChallengeCoverage>();
		if (component2 != null)
		{
			foreach (GameObject challenge2 in component2.challenges)
			{
				if (challenge2 != null)
				{
					challenge2.SetActive(value: true);
				}
			}
		}
		List<GameObject> list = new List<GameObject>();
		foreach (Transform item in gameObject.transform)
		{
			if (item.GetComponent<CheckpointTrigger>() != null)
			{
				list.Add(item.gameObject);
			}
		}
		SetDynamicRoute(list);
		if ((bool)DynamicDirector.Instance && DynamicDirector.Instance.IsReady)
		{
			DynamicDirector.Instance.ApplyScenarioFilter(gameObject);
		}
	}

	public void SetDynamicRoute(List<GameObject> newMarkers)
	{
		foreach (GameObject routeMarker in routeMarkers)
		{
			if (routeMarker != null)
			{
				routeMarker.SetActive(value: false);
			}
		}
		routeMarkers = newMarkers;
		currentIndex = 0;
		foreach (GameObject routeMarker2 in routeMarkers)
		{
			if (routeMarker2 != null)
			{
				routeMarker2.SetActive(value: false);
			}
		}
		if (routeMarkers.Count > 0 && routeMarkers[0] != null)
		{
			routeMarkers[0].SetActive(value: true);
		}
	}
}
