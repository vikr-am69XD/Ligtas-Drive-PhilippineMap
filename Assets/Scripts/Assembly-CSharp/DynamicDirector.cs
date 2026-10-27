using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DynamicDirector : MonoBehaviour
{
	public List<RouteProfile> possibleRoutes = new List<RouteProfile>();

	[Range(0f, 1f)]
	public float weaknessThreshold = 0.75f;

	public int scenariosPerWeakness = 2;

	public bool coverAllRouteScenarios;

	public string PracticeFocus { get; private set; }

	public RouteProfile SelectedRoute { get; private set; }

	public List<DrivingSkill> FocusSkills { get; private set; } = new List<DrivingSkill>();

	public static DynamicDirector Instance { get; private set; }

	public bool IsReady { get; private set; }

	public bool Practices(DrivingSkill skill)
	{
		if (IsReady)
		{
			if (FocusSkills.Count != 0)
			{
				return FocusSkills.Contains(skill);
			}
			return true;
		}
		return false;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void Start()
	{
		foreach (RouteProfile possibleRoute in possibleRoutes)
		{
			if ((bool)possibleRoute.waypointFolder)
			{
				possibleRoute.waypointFolder.SetActive(value: false);
			}
			foreach (DrivingSkill value in Enum.GetValues(typeof(DrivingSkill)))
			{
				foreach (GameObject item in possibleRoute.For(value))
				{
					if ((bool)item)
					{
						item.SetActive(value: false);
					}
				}
			}
		}
		FocusSkills = DrivingPerformance.WeakSkills(weaknessThreshold);
		float num = -1f;
		List<RouteProfile> list = new List<RouteProfile>();
		foreach (RouteProfile possibleRoute2 in possibleRoutes)
		{
			float num2 = 0f;
			foreach (DrivingSkill focusSkill in FocusSkills)
			{
				DrivingPerformance.TryGetAssessment(focusSkill, out var rate);
				num2 += (1f - rate) * (float)Mathf.Min(possibleRoute2.For(focusSkill).Distinct().Count(), 3);
			}
			if (num2 > num)
			{
				num = num2;
				list.Clear();
			}
			if (Mathf.Approximately(num2, num))
			{
				list.Add(possibleRoute2);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		SelectedRoute = list[UnityEngine.Random.Range(0, list.Count)];
		RouteManager instance = RouteManager.Instance;
		if ((bool)instance)
		{
			int num3 = instance.availableRoutes.IndexOf(SelectedRoute.waypointFolder);
			if (num3 >= 0)
			{
				instance.SelectRoute(num3);
			}
		}
		IsReady = true;
		ApplyScenarioFilter();
		bool flag = Enum.GetValues(typeof(DrivingSkill)).Cast<DrivingSkill>().Any((DrivingSkill s) => DrivingPerformance.TryGetAssessment(s, out var _));
		PracticeFocus = ((FocusSkills.Count != 0) ? ("Focus: " + string.Join(", ", FocusSkills.Select(DrivingPerformance.Label))) : (flag ? "Balanced practice — assessed skills meet the 75% target." : "Balanced practice — complete both assessments for a personalised focus."));
		Debug.Log("[Adaptive] " + SelectedRoute.profileName + " — " + PracticeFocus);
	}

	public void ApplyScenarioFilter(GameObject route = null)
	{
		if (!IsReady)
		{
			return;
		}
		if ((bool)route)
		{
			SelectedRoute = possibleRoutes.FirstOrDefault((RouteProfile p) => p.waypointFolder == route);
		}
		if (SelectedRoute == null)
		{
			return;
		}
		GameObject[] array = (from c in base.gameObject.scene.GetRootGameObjects().SelectMany((GameObject root) => root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
			where c is StopSignZone || c is SchoolZone || c is TrafficLightViolationTrigger || c is RouteBYieldEncounter || c is VehicleYieldZone || c is CrosswalkYieldZone || c is UrbanTurnAssessment
			select c.gameObject).Distinct().ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			array[num].SetActive(value: false);
		}
		foreach (RouteProfile possibleRoute in possibleRoutes)
		{
			foreach (DrivingSkill value in Enum.GetValues(typeof(DrivingSkill)))
			{
				foreach (GameObject item in possibleRoute.For(value))
				{
					if ((bool)item)
					{
						item.SetActive(value: false);
					}
				}
			}
		}
		bool flag = FocusSkills.Count == 0;
		foreach (DrivingSkill value2 in Enum.GetValues(typeof(DrivingSkill)))
		{
			List<GameObject> list = (from x in SelectedRoute.For(value2)
				where x
				select x).Distinct().ToList();
			if (list.Count == 0)
			{
				continue;
			}
			bool flag2 = FocusSkills.Contains(value2);
			int num2 = ((flag2 | flag) ? (coverAllRouteScenarios ? list.Count : (flag2 ? Mathf.Min(list.Count, Mathf.Max(1, scenariosPerWeakness + 1)) : Mathf.Min(list.Count, 2))) : 0);
			for (int num3 = 0; num3 < num2; num3++)
			{
				int index = UnityEngine.Random.Range(0, list.Count);
				GameObject obj = list[index];
				list.RemoveAt(index);
				obj.SetActive(value: true);
				RouteBYieldEncounter component = obj.GetComponent<RouteBYieldEncounter>();
				if (((bool)component & flag2) && DrivingPerformance.TryGetAssessment(value2, out var rate))
				{
					component.requiredStopTime = Mathf.Lerp(0.75f, 1.5f, 1f - rate);
				}
			}
		}
	}
}
