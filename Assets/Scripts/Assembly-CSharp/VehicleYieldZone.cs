using System.Collections.Generic;
using UnityEngine;

public class VehicleYieldZone : MonoBehaviour
{
	public enum RequiredSignal
	{
		None = 0,
		Left = 1,
		Right = 2
	}

	[Header("Yield Logic")]
	[Tooltip("Add all the danger zones to check for oncoming NPC cars.")]
	public List<Transform> oncomingTrafficZones = new List<Transform>();

	[Tooltip("Max speed allowed if an NPC is approaching (kph).")]
	public float maxSpeedWhenYielding = 2f;

	[Header("Turn Signal Logic")]
	[Tooltip("Which turn signal must the player use while in this zone?")]
	public RequiredSignal requiredTurnSignal;

	private bool playerInZone;

	private bool hasFailedYield;

	private bool hasScoredYield;

	private bool hasScoredSignal;

	private PrometeoCarController playerCar;

	private TurnSignalController turnSignalController;

	private readonly HashSet<Collider> contacts = new HashSet<Collider>();

	private bool sawTraffic;

	private void Start()
	{
		turnSignalController = Object.FindObjectOfType<TurnSignalController>();
		if (turnSignalController == null && requiredTurnSignal != RequiredSignal.None)
		{
			Debug.LogWarning("[YieldZone] TurnSignalController missing from scene!");
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent != null && !componentInParent.isNPC)
		{
			contacts.Add(other);
			if (!playerInZone)
			{
				playerCar = componentInParent;
				playerInZone = true;
				hasFailedYield = false;
				hasScoredYield = false;
				hasScoredSignal = false;
				sawTraffic = false;
			}
		}
	}

	private void Update()
	{
		if (playerInZone && !hasFailedYield && !hasScoredYield)
		{
			if (IsNPCPresent())
			{
				sawTraffic = true;
			}
			if (IsNPCPresent() && Mathf.Abs(playerCar.carSpeed) > maxSpeedWhenYielding)
			{
				hasFailedYield = true;
				ScoreYield(passed: false);
				Debug.LogWarning("[YieldZone] Player cut off an NPC car!");
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!(componentInParent != null) || componentInParent.isNPC || !(componentInParent == playerCar))
		{
			return;
		}
		contacts.Remove(other);
		if (contacts.Count > 0)
		{
			return;
		}
		playerInZone = false;
		if (sawTraffic && !hasFailedYield && !hasScoredYield)
		{
			ScoreYield(passed: true);
			Debug.Log("[YieldZone] Player safely yielded to traffic.");
		}
		if (requiredTurnSignal != RequiredSignal.None && !hasScoredSignal && turnSignalController != null)
		{
			bool passed = false;
			if (requiredTurnSignal == RequiredSignal.Left && turnSignalController.leftOn)
			{
				passed = true;
			}
			else if (requiredTurnSignal == RequiredSignal.Right && turnSignalController.rightOn)
			{
				passed = true;
			}
			ScoreSignal(passed);
		}
		playerCar = null;
	}

	private bool IsNPCPresent()
	{
		if (oncomingTrafficZones.Count == 0)
		{
			return false;
		}
		foreach (Transform oncomingTrafficZone in oncomingTrafficZones)
		{
			if (oncomingTrafficZone == null)
			{
				continue;
			}
			Collider[] array = Physics.OverlapBox(oncomingTrafficZone.position, oncomingTrafficZone.localScale / 2f, oncomingTrafficZone.rotation);
			for (int i = 0; i < array.Length; i++)
			{
				PrometeoCarController componentInParent = array[i].GetComponentInParent<PrometeoCarController>();
				if (componentInParent != null && componentInParent.isNPC)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void ScoreYield(bool passed)
	{
		hasScoredYield = true;
		if (RuleBasedAI.Instance != null)
		{
			RuleBasedAI.Instance.ReportYieldToCar(passed);
		}
	}

	private void ScoreSignal(bool passed)
	{
		hasScoredSignal = true;
		if (RuleBasedAI.Instance != null)
		{
			RuleBasedAI.Instance.ReportTurnSignal(passed);
		}
	}

	private void OnDisable()
	{
		contacts.Clear();
		playerInZone = false;
		playerCar = null;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.3f);
		Gizmos.DrawCube(base.transform.position, base.transform.localScale);
		Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
		foreach (Transform oncomingTrafficZone in oncomingTrafficZones)
		{
			if (oncomingTrafficZone != null)
			{
				Gizmos.DrawCube(oncomingTrafficZone.position, oncomingTrafficZone.localScale);
			}
		}
	}
}
