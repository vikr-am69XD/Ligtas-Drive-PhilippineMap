using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

public class ModuleCourse : MonoBehaviour
{
	public DrivingModule module;

	public TextMeshProUGUI objectiveText;

	public bool driveBothRoutes = true;

	public string introduction;

	private RouteManager routes;

	private int leg;

	private RuleBasedAI scoring;

	private IEnumerator Start()
	{
		yield return null;
		routes = GetComponent<RouteManager>();
		scoring = RuleBasedAI.Instance;
		if (scoring != null)
		{
			scoring.AttemptRecorded += OnAttempt;
		}
		if (module != DrivingModule.Adaptive)
		{
			routes.SelectRoute(0);
			PlaceAtStart();
		}
		else
		{
			PlaceAtStart();
		}
		if (TutorialManager.Instance != null)
		{
			TutorialManager.Instance.ShowTutorial(DrivingPrompts.Introduction(module));
		}
	}

	private void LateUpdate(){if(objectiveText&&!objectiveText.text.Contains("Keep right"))objectiveText.text+="\nKeep right. Follow the flat cyan chevrons.";}

	private void Update()
	{
		if (!routes || !objectiveText || scoring == null || scoring.ResultsShown)
		{
			return;
		}
		string text = ((module == DrivingModule.Tutorial) ? "Learn to drive" : ((module == DrivingModule.Adaptive) ? "Your practice" : ((module == DrivingModule.TrafficSigns) ? "Signs and lights test" : "People and cars test")));
		objectiveText.text = text + "  |  Route " + routes.selectedRoute.ToString() + "  |  Checkpoint " + Mathf.Min(routes.CurrentCheckpoint + 1, routes.routeMarkers.Count) + "/" + routes.routeMarkers.Count;
		if (module == DrivingModule.Adaptive)
		{
			DynamicDirector dynamicDirector = Object.FindFirstObjectByType<DynamicDirector>();
			if ((bool)dynamicDirector)
			{
				TextMeshProUGUI textMeshProUGUI = objectiveText;
				textMeshProUGUI.text = textMeshProUGUI.text + "\n" + dynamicDirector.PracticeFocus;
			}
		}
		else
		{
			TextMeshProUGUI textMeshProUGUI2 = objectiveText;
			textMeshProUGUI2.text = textMeshProUGUI2.text + "\n" + ((module == DrivingModule.Tutorial) ? "Keep right. Follow the flat cyan chevrons." : ((module == DrivingModule.TrafficSigns) ? "Obey signs and lights. Signal before turning." : "Stop for people. Let other cars pass."));
		}
	}

	public bool FinishLeg()
	{
		if (module == DrivingModule.Adaptive || !driveBothRoutes || leg > 0 || routes.availableRoutes.Count < 2)
		{
			return false;
		}
		leg++;
		routes.SelectRoute(1);
		PlaceAtStart();
		if ((bool)TutorialManager.Instance)
		{
			TutorialManager.Instance.ShowTutorial("Route A done!\nYou are now at Route B.\nYour score is saved.\n\nPress Enter or Continue.");
		}
		return true;
	}

	public void PlaceAtStart()
	{
		if (!routes || routes.routeMarkers.Count == 0)
		{
			return;
		}
		PrometeoCarController prometeoCarController = Object.FindObjectsByType<PrometeoCarController>(FindObjectsSortMode.None).FirstOrDefault((PrometeoCarController c) => !c.isNPC);
		if ((bool)prometeoCarController)
		{
			Vector3 position = routes.routeMarkers[0].transform.position;
			UniformRoutePath uniformRoutePath = routes.availableRoutes.FirstOrDefault((GameObject r) => (bool)r && r.activeSelf)?.GetComponent<UniformRoutePath>();
			Vector3 vector = (((bool)uniformRoutePath && uniformRoutePath.roadControlPoints.Length > 1) ? (uniformRoutePath.roadControlPoints[1] - uniformRoutePath.roadControlPoints[0]).normalized : Vector3.back);
			vector.y = 0f;
			Vector3 position2 = position - vector * 7f;
			position2.y = prometeoCarController.transform.position.y;
			prometeoCarController.transform.SetPositionAndRotation(position2, Quaternion.LookRotation(vector));
			Rigidbody component = prometeoCarController.GetComponent<Rigidbody>();
			if ((bool)component)
			{
				component.position = position2;
				component.rotation = prometeoCarController.transform.rotation;
				component.linearVelocity = Vector3.zero;
				component.angularVelocity = Vector3.zero;
			}
			prometeoCarController.carSpeed = 0f;
			Physics.SyncTransforms();
		}
	}

	private void OnAttempt(DrivingSkill skill, bool passed)
	{
		// Initial approach lessons teach the controls. Failed attempts now use
		// the short symbol card rather than queueing another blocking lesson.
	}

	private void OnDestroy()
	{
		if (scoring != null)
		{
			scoring.AttemptRecorded -= OnAttempt;
		}
	}
}


