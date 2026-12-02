using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SchoolZone : MonoBehaviour
{
	[Header("Settings")]
	[Tooltip("Speed limit inside the school zone in kph")]
	public float speedLimit = 20f;
 public float speedTolerance=2f;
 public float overspeedGraceSeconds=1f;
 private float overspeedTime;

	[Tooltip("Compliance threshold to earn full points (0.0 to 1.0)")]
	public float fullPointsThreshold = 0.8f;

	[Tooltip("Compliance threshold to earn partial points (0.0 to 1.0)")]
	public float partialPointsThreshold = 0.5f;

	[Tooltip("Points awarded for full compliance")]
	public int fullPoints = 15;

	[Tooltip("Points awarded for partial compliance")]
	public int partialPoints = 7;

	[Header("Speed Indicator")]
	[Tooltip("Optional — Legacy Text element that changes color inside zone")]
	public Text speedIndicatorText;

	[Tooltip("Color when under speed limit")]
	public Color safeColor = Color.green;

	[Tooltip("Color when over speed limit")]
	public Color dangerColor = Color.red;

	[Tooltip("Default color outside zone")]
	public Color defaultColor = Color.white;

	private PrometeoCarController currentCar;

	private bool carInside;

	private bool hasScored;

	private float totalTimeInZone;

	private float timeUnderLimit;

	private readonly HashSet<Collider> contacts = new HashSet<Collider>();

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!other.isTrigger && !(componentInParent == null) && !componentInParent.isNPC)
		{
			contacts.Add(other);
			if (!carInside)
			{
				currentCar = componentInParent;
				carInside = true;
				hasScored = false;
				totalTimeInZone = 0f;
				timeUnderLimit = 0f;
 overspeedTime=0;
				Debug.Log($"[SchoolZone] {componentInParent.name} entered school zone — speed limit: {speedLimit} kph");
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!currentCar || !componentInParent || componentInParent.isNPC || componentInParent != currentCar)
		{
			return;
		}
		contacts.Remove(other);
		if (contacts.Count > 0 || hasScored)
		{
			return;
		}
		float num = ((totalTimeInZone > 0f) ? (timeUnderLimit / totalTimeInZone) : 1f);
		Debug.Log($"[SchoolZone] {componentInParent.name} exited — compliance: {num * 100f:F0}% ({timeUnderLimit:F1}s under limit / {totalTimeInZone:F1}s total)");
		if (RuleBasedAI.Instance != null)
		{
			if (num >= fullPointsThreshold)
			{
				RuleBasedAI.Instance.ReportSchoolZone(fullPass: true, partialPass: false);
				Debug.Log($"[SchoolZone] Full points — {num * 100f:F0}% compliance ✅");
			}
			else if (num >= partialPointsThreshold)
			{
				RuleBasedAI.Instance.ReportSchoolZone(fullPass: false, partialPass: true);
				Debug.Log($"[SchoolZone] Partial points — {num * 100f:F0}% compliance ⚠\ufe0f");
			}
			else
			{
				RuleBasedAI.Instance.ReportSchoolZone(fullPass: false, partialPass: false);
				Debug.Log($"[SchoolZone] No points — {num * 100f:F0}% compliance ❌");
			}
		}
		else
		{
			Debug.LogError("[SchoolZone] RuleBasedAI.Instance is NULL!");
		}
		hasScored = true;
		if (speedIndicatorText != null)
		{
			speedIndicatorText.color = defaultColor;
		}
		carInside = false;
		currentCar = null;
	}

	private void Update(){SampleSpeed(Time.deltaTime);}
 public void SampleSpeed(float delta)
	{
        if(Time.timeScale<=0||SceneTransition.IsLoading)return;
		if (carInside && !(currentCar == null))
		{
			float num = DrivingAssessmentGeometry.SpeedKph(currentCar);
 if(num>speedLimit+Mathf.Max(0,speedTolerance))overspeedTime+=delta;else overspeedTime=0;
 bool compliant=overspeedTime<=Mathf.Max(0,overspeedGraceSeconds);
			totalTimeInZone += delta;
			if (compliant)
			{
				timeUnderLimit += delta;
			}
			if (speedIndicatorText != null)
			{
				speedIndicatorText.color = (compliant ? safeColor : dangerColor);
			}
		}
	}

	private void OnDisable()
	{
		contacts.Clear();
		currentCar = null;
		carInside = false;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
		Gizmos.DrawCube(base.transform.position, base.transform.localScale);
		Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
		Gizmos.DrawWireCube(base.transform.position, base.transform.localScale);
	}
}
