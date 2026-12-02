using System.Collections.Generic;
using UnityEngine;

public class StopSignZone : MonoBehaviour
{
	[Header("Settings")]
	[Tooltip("How long the player must be stopped in seconds")]
	public float requiredStopTime = 2f;

	[Tooltip("Speed threshold to count as stopped (kph)")]
	public float stoppedSpeedThreshold = 0.5f;

	private PrometeoCarController currentCar;

	private float stopTimer;

	private bool carInside;

	private bool hasScored;

	private bool stoppedCorrectly;

	private readonly HashSet<Collider> contacts = new HashSet<Collider>();

	[Header("Module End")]
	[Tooltip("Tick this on the LAST stop sign zone only")]
	public bool isLastZone;

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!(componentInParent == null) && !componentInParent.isNPC)
		{
			contacts.Add(other);
			if (!carInside)
			{
				currentCar = componentInParent;
				carInside = true;
				stopTimer = 0f;
				hasScored = false;
				stoppedCorrectly = false;
				Debug.Log("[StopSign] " + componentInParent.name + " entered stop zone");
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
		if (contacts.Count <= 0 && !hasScored)
		{
			bool flag = stoppedCorrectly;
			Debug.Log(flag ? $"[StopSign] {componentInParent.name} passed ✅ (stopped for {stopTimer:F1}s)" : $"[StopSign] {componentInParent.name} FAILED ❌ (only stopped for {stopTimer:F1}s)");
			if (RuleBasedAI.Instance != null)
			{
				RuleBasedAI.Instance.ReportStopSign(flag);
				Debug.Log($"[StopSign] Reported to RuleBasedAI — passed: {flag}");
			}
			else
			{
				Debug.LogError("[StopSign] RuleBasedAI.Instance is NULL — make sure RuleBasedAI GameObject exists in scene!");
			}
			hasScored = true;
			carInside = false;
			currentCar = null;
			if (isLastZone && RuleBasedAI.Instance != null)
			{
				RuleBasedAI.Instance.ShowResults();
			}
		}
	}

	private void Update()
	{
		if (carInside && !(currentCar == null))
		{
			if (Mathf.Abs(currentCar.carSpeed) < stoppedSpeedThreshold)
			{
				stopTimer += Time.deltaTime;
			}
			else
			{
				stopTimer = 0f;
			}
			if (stopTimer >= requiredStopTime)
			{
				stoppedCorrectly = true;
			}
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
		Gizmos.DrawCube(base.transform.position, base.transform.localScale);
		Gizmos.color = Color.red;
		Gizmos.DrawWireCube(base.transform.position, base.transform.localScale);
	}

	private void OnDisable()
	{
		contacts.Clear();
		currentCar = null;
		carInside = false;
	}
}
