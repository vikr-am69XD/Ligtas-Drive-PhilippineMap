using UnityEngine;

public class MockDataInjector : MonoBehaviour
{
	[Header("Test Mode")]
	public bool injectFakeData = false;

	[Header("Fake Player Scores (0.0 to 1.0)")]
	public float stopSignScore = 0.3f;

	public float schoolZoneScore = 0.95f;

	public float crosswalkScore = 0.4f;

	public float trafficYieldScore = 0.85f;

	public float turnSignalScore = 0.9f;

	private void Awake()
	{
		if (injectFakeData)
		{
			PlayerPrefs.SetFloat("stopSign_compliance_rate", stopSignScore);
			PlayerPrefs.SetFloat("schoolZone_compliance_rate", schoolZoneScore);
			PlayerPrefs.SetFloat("crosswalk_compliance_rate", crosswalkScore);
			PlayerPrefs.SetFloat("yieldCar_compliance_rate", trafficYieldScore);
			PlayerPrefs.SetFloat("turnSignal_compliance_rate", turnSignalScore);
			PlayerPrefs.Save();
			Debug.Log("\ud83d\udee0\ufe0f [Debug] Fake Player Data Injected!");
		}
	}
}
