using System;
using TMPro;
using UnityEngine;

public class RuleBasedAI : MonoBehaviour
{
	public DrivingModule module;

	public int sessionScore;

	public TextMeshProUGUI scoreText;

	public TextMeshProUGUI finalScoreText;

	public TextMeshProUGUI stopSignResultText;

	public TextMeshProUGUI crosswalkResultText;

	public TextMeshProUGUI yieldCarResultText;

	public TextMeshProUGUI turnSignalResultText;

	public TextMeshProUGUI schoolZoneResultText;

	public TextMeshProUGUI trafficLightResultText;

	public TextMeshProUGUI moduleSummaryText;

	public GameObject resultsPanel;

	[HideInInspector]
	public int stopSignAttempts;

	[HideInInspector]
	public int stopSignPassed;

	[HideInInspector]
	public int schoolZoneAttempts;

	[HideInInspector]
	public int schoolZoneFullPassed;

	[HideInInspector]
	public int schoolZonePartialPassed;

	[HideInInspector]
	public int crosswalkAttempts;

	[HideInInspector]
	public int crosswalkPassed;

	[HideInInspector]
	public int yieldCarAttempts;

	[HideInInspector]
	public int yieldCarPassed;

	[HideInInspector]
	public int turnSignalAttempts;

	[HideInInspector]
	public int turnSignalPassed;

	[HideInInspector]
	public int trafficLightAttempts;

	[HideInInspector]
	public int trafficLightPassed;

	private ViolationUI feedback;

	public static RuleBasedAI Instance { get; private set; }

	public bool ResultsShown { get; private set; }

	public float OverallCompliance
	{
		get
		{
			int num = 0;
			int num2 = 0;
			foreach (DrivingSkill value in Enum.GetValues(typeof(DrivingSkill)))
			{
				if (Evaluates(value))
				{
					num += Attempts(value);
					num2 += Passes(value);
				}
			}
			if (num <= 0)
			{
				return 0f;
			}
			return (float)num2 / (float)num;
		}
	}

	public int pedestrianCollisions { get; private set; }

	public int vehicleCollisions { get; private set; }

	public int obstacleCollisions { get; private set; }

	public event Action<DrivingSkill, bool> AttemptRecorded;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		Instance = this;
		Time.timeScale = 1f;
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
		feedback = UnityEngine.Object.FindFirstObjectByType<ViolationUI>();
		if ((bool)resultsPanel)
		{
			resultsPanel.SetActive(value: false);
		}
		UpdateScoreUI();
	}

	public bool Evaluates(DrivingSkill skill)
	{
		if (module == DrivingModule.TrafficSigns)
		{
			if (skill != DrivingSkill.StopSign && skill != DrivingSkill.SchoolZone && skill != DrivingSkill.TrafficLight)
			{
				return skill == DrivingSkill.TurnSignal;
			}
			return true;
		}
		if (module == DrivingModule.PedestrianYielding)
		{
			if (skill != DrivingSkill.Crosswalk)
			{
				return skill == DrivingSkill.TrafficYield;
			}
			return true;
		}
		if (module == DrivingModule.Adaptive)
		{
			if (DynamicDirector.Instance != null)
			{
				return DynamicDirector.Instance.Practices(skill);
			}
			return false;
		}
		return true;
	}

	public int Attempts(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => stopSignAttempts, 
			DrivingSkill.SchoolZone => schoolZoneAttempts, 
			DrivingSkill.TrafficLight => trafficLightAttempts, 
			DrivingSkill.Crosswalk => crosswalkAttempts, 
			DrivingSkill.TrafficYield => yieldCarAttempts, 
			_ => turnSignalAttempts, 
		};
	}

	public int Passes(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => stopSignPassed, 
			DrivingSkill.SchoolZone => schoolZoneFullPassed, 
			DrivingSkill.TrafficLight => trafficLightPassed, 
			DrivingSkill.Crosswalk => crosswalkPassed, 
			DrivingSkill.TrafficYield => yieldCarPassed, 
			_ => turnSignalPassed, 
		};
	}

	public void ReportStopSign(bool passed)
	{
		Record(DrivingSkill.StopSign, passed, 10);
	}

	public void ReportCrosswalk(bool passed)
	{
		Record(DrivingSkill.Crosswalk, passed, 15);
	}

	public void ReportObstacleCollision(int penalty)
	{
		if (!ResultsShown)
		{
			obstacleCollisions++;
			ViolationFeedback.ReportCollision(2);
			sessionScore = Mathf.Max(0, sessionScore - penalty);
			UpdateScoreUI();
		}
	}

	public void ReportVehicleCollision(int penalty)
	{
		if (!ResultsShown)
		{
			vehicleCollisions++;
			ViolationFeedback.ReportCollision(1);
			if (Evaluates(DrivingSkill.TrafficYield))
			{
				Record(DrivingSkill.TrafficYield, passed: false, 0, 0, true);
			}
			sessionScore = Mathf.Max(0, sessionScore - penalty);
			UpdateScoreUI();
		}
	}

	public void ReportPedestrianCollision(int penalty)
	{
		if (!ResultsShown)
		{
			pedestrianCollisions++;
			ViolationFeedback.ReportCollision(0);
			if (Evaluates(DrivingSkill.Crosswalk))
			{
				Record(DrivingSkill.Crosswalk, passed: false, 0, 0, true);
			}
			sessionScore = Mathf.Max(0, sessionScore - penalty);
			UpdateScoreUI();
		}
	}

	public void ReportYieldToCar(bool passed)
	{
		Record(DrivingSkill.TrafficYield, passed, 15);
	}

	public void ReportTurnSignal(bool passed)
	{
		Record(DrivingSkill.TurnSignal, passed, 10);
	}

	public void ReportTrafficLight(bool passed)
	{
		Record(DrivingSkill.TrafficLight, passed, 15);
	}

	public void ReportSchoolZone(bool fullPass, bool partialPass)
	{
		if (Evaluates(DrivingSkill.SchoolZone) && !ResultsShown)
		{
			if (partialPass && !fullPass)
			{
				schoolZonePartialPassed++;
			}
			Record(DrivingSkill.SchoolZone, fullPass, 15, partialPass ? 7 : 0);
		}
	}

	private void Record(DrivingSkill skill, bool passed, int points, int partialPoints = 0, bool collision = false)
	{
		if (!Evaluates(skill) || ResultsShown || (!collision && ViolationFeedback.Instance && ViolationFeedback.Instance.LevelFailed))
		{
			return;
		}
		switch (skill)
		{
		case DrivingSkill.StopSign:
			stopSignAttempts++;
			if (passed)
			{
				stopSignPassed++;
			}
			break;
		case DrivingSkill.SchoolZone:
			schoolZoneAttempts++;
			if (passed)
			{
				schoolZoneFullPassed++;
			}
			break;
		case DrivingSkill.TrafficLight:
			trafficLightAttempts++;
			if (passed)
			{
				trafficLightPassed++;
			}
			break;
		case DrivingSkill.Crosswalk:
			crosswalkAttempts++;
			if (passed)
			{
				crosswalkPassed++;
			}
			break;
		case DrivingSkill.TrafficYield:
			yieldCarAttempts++;
			if (passed)
			{
				yieldCarPassed++;
			}
			break;
		case DrivingSkill.TurnSignal:
			turnSignalAttempts++;
			if (passed)
			{
				turnSignalPassed++;
			}
			break;
		}
		sessionScore += (passed ? points : partialPoints);
		UpdateScoreUI();
		if (!passed && !collision) ViolationFeedback.Report(skill);
		if ((bool)feedback && passed)
		{
			feedback.ShowMessage((passed ? "Passed: " : "Needs practice: ") + DrivingPerformance.Label(skill), passed ? Color.green : Color.yellow);
		}
		if (module != DrivingModule.Tutorial && module != DrivingModule.Adaptive)
		{
			string text = DrivingPerformance.Key(skill);
			int num = PlayerPrefs.GetInt(text + "_attempts", 0) + 1;
			int num2 = PlayerPrefs.GetInt(text + "_passed", 0) + (passed ? 1 : 0);
			PlayerPrefs.SetInt(text + "_attempts", num);
			PlayerPrefs.SetInt(text + "_passed", num2);
			PlayerPrefs.SetFloat(text + "_compliance_rate", (float)num2 / (float)num);
			PlayerPrefs.Save();
		}
		AttemptRecorded?.Invoke(skill, passed);
	}

	public void RecordLaneViolation(bool wrongWay){if(ResultsShown||ViolationFeedback.Instance&&ViolationFeedback.Instance.LevelFailed)return;sessionScore=Mathf.Max(0,sessionScore-5);UpdateScoreUI();ViolationFeedback.ReportLane(wrongWay);}

	private void UpdateScoreUI()
	{
		if ((bool)scoreText)
		{
			scoreText.text = ((module == DrivingModule.Tutorial) ? "Practice score: " : "Score: ") + sessionScore + ((pedestrianCollisions > 0) ? ("  |  Pedestrian hits: " + pedestrianCollisions) : "") + ((vehicleCollisions > 0) ? ("  |  Vehicle hits: " + vehicleCollisions) : "") + ((obstacleCollisions > 0) ? ("  |  Crashes: " + obstacleCollisions) : "");
		}
	}

	public string ResultLine(DrivingSkill skill)
	{
		if (!Evaluates(skill))
		{
			return "";
		}
		int num = Attempts(skill);
		return DrivingPerformance.Label(skill) + ": " + ((num == 0) ? "Not encountered" : (Passes(skill) + "/" + num + " (" + (100f * (float)Passes(skill) / (float)num).ToString("F0") + "%)"));
	}

	public void ShowResults()
	{
		if(ViolationFeedback.Instance&&ViolationFeedback.Instance.LevelFailed)return;
		if (!ResultsShown)
		{
			ResultsShown = true;
			DrivingPerformance.SaveCompleted(this);
			Time.timeScale = 0f;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			if ((bool)resultsPanel)
			{
				resultsPanel.SetActive(value: true);
			}
			if ((bool)finalScoreText)
			{
				finalScoreText.text = ((module == DrivingModule.Tutorial) ? "Tutorial complete — practice score: " : "Final score: ") + sessionScore + ((pedestrianCollisions > 0) ? ("\nPedestrian hits: " + pedestrianCollisions) : "") + ((vehicleCollisions > 0) ? ("\nVehicle hits: " + vehicleCollisions) : "") + ((obstacleCollisions > 0) ? ("\nCrashes: " + obstacleCollisions) : "");
			}
			Set(stopSignResultText, DrivingSkill.StopSign);
			Set(schoolZoneResultText, DrivingSkill.SchoolZone);
			Set(trafficLightResultText, DrivingSkill.TrafficLight);
			Set(crosswalkResultText, DrivingSkill.Crosswalk);
			Set(yieldCarResultText, DrivingSkill.TrafficYield);
			Set(turnSignalResultText, DrivingSkill.TurnSignal);
			if ((bool)moduleSummaryText)
			{
				moduleSummaryText.text = ((module == DrivingModule.Tutorial) ? "You have practised the full course. Next, complete both assessment modules to build your personalised level." : ((module == DrivingModule.Adaptive) ? "Practice results saved separately. Repeat the assessments to update your personalised level." : "Assessment saved. Your adaptive level will use these compliance rates."));
			}
			if ((bool)moduleSummaryText)
			{
				moduleSummaryText.text = ((module == DrivingModule.Tutorial) ? "Practice compliance: " : "Module compliance: ") + (OverallCompliance * 100f).ToString("F0") + "%\n" + moduleSummaryText.text;
			}
			PlayerPrefs.SetInt("session_score", sessionScore);
			PlayerPrefs.Save();
		}
	}

	private void Set(TextMeshProUGUI text, DrivingSkill skill)
	{
		if ((bool)text)
		{
			text.gameObject.SetActive(Evaluates(skill));
			text.text = ResultLine(skill);
		}
	}
}

