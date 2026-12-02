using System.Collections.Generic;
using UnityEngine;

public class CrosswalkYieldZone : MonoBehaviour
{
	public float maxYieldSpeed = 2f;

	private readonly HashSet<Collider> pedestrians = new HashSet<Collider>();

	private readonly HashSet<Collider> playerContacts = new HashSet<Collider>();

	private PrometeoCarController player;

	private bool sawPedestrian;

	private bool scored;

	private void OnTriggerEnter(Collider other)
	{
		if (other.GetComponentInParent<PedestrianWalker>() != null)
		{
			pedestrians.Add(other);
			return;
		}
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if ((bool)componentInParent && !componentInParent.isNPC)
		{
			playerContacts.Add(other);
			if (!(player != null))
			{
				player = componentInParent;
				sawPedestrian = pedestrians.Count > 0;
				scored = false;
			}
		}
	}

	private void Update()
	{
		pedestrians.RemoveWhere((Collider c) => !c || !c.gameObject.activeInHierarchy);
		if ((bool)player && !scored && pedestrians.Count > 0)
		{
			sawPedestrian = true;
			if (Mathf.Abs(player.carSpeed) > maxYieldSpeed)
			{
				Score(passed: false);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		pedestrians.Remove(other);
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (!componentInParent || componentInParent != player)
		{
			return;
		}
		playerContacts.Remove(other);
		if (playerContacts.Count <= 0)
		{
			if (sawPedestrian && !scored)
			{
				Score(pedestrians.Count == 0);
			}
			player = null;
		}
	}

	private void Score(bool passed)
	{
		scored = true;
		if ((bool)RuleBasedAI.Instance)
		{
			RuleBasedAI.Instance.ReportCrosswalk(passed);
		}
	}

	private void OnDisable()
	{
		pedestrians.Clear();
		playerContacts.Clear();
		player = null;
	}
}
