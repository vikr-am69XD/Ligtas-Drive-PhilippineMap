using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RouteBYieldEncounter : MonoBehaviour
{
	public List<Rigidbody> priorityCars = new List<Rigidbody>();

	public Vector3 trafficStart;

	public Vector3 trafficEnd;

	public Vector3 conflictPoint;

	public Vector3 decisionLine;

	public Vector3 activationDirection = Vector3.forward;

	public float trafficSpeed = 6f;

	public float headway = 1.8f;

	public float requiredStopTime = 0.75f;

	public bool waitUntilAllActorsExit;

	public ViolationUI feedback;

	public DrivingSkill skill = DrivingSkill.TrafficYield;

	public VehicleYieldZone.RequiredSignal requiredSignal;

	private PrometeoCarController player;

	private float elapsed;

	private float stoppedTime;

	private bool scored;

	private float[] travelled;

	private float[] speeds;

	private bool[] started;

	private bool[] finished;

	public bool TrafficCleared { get; private set; }

	public bool Triggered { get; private set; }

	public bool HasScored => scored;

	public bool Passed { get; private set; }

	private bool SignalOnlyPractice
	{
		get
		{
			if ((bool)RuleBasedAI.Instance && RuleBasedAI.Instance.module == DrivingModule.Adaptive && !RuleBasedAI.Instance.Evaluates(skill))
			{
				return RuleBasedAI.Instance.Evaluates(DrivingSkill.TurnSignal);
			}
			return false;
		}
	}

	public void RestartForRetry()
	{
		OnEnable();
	}

	private void OnEnable()
	{
		Triggered = false;
		TrafficCleared = false;
		Passed = false;
		elapsed = (stoppedTime = 0f);
		scored = false;
		player = null;
		travelled = new float[priorityCars.Count];
		speeds = new float[priorityCars.Count];
		started = new bool[priorityCars.Count];
		finished = new bool[priorityCars.Count];
		foreach (Rigidbody priorityCar in priorityCars)
		{
			if (priorityCar != null)
			{
				priorityCar.gameObject.SetActive(value: false);
			}
		}
	}

	public void ClearTrafficForRecovery()
	{
		foreach (Rigidbody priorityCar in priorityCars)
		{
			if ((bool)priorityCar)
			{
				priorityCar.gameObject.SetActive(value: false);
			}
		}
		if (finished != null)
		{
			for (int i = 0; i < finished.Length; i++)
			{
				finished[i] = true;
			}
		}
		TrafficCleared = true;
	}

	private void OnDisable()
	{
		foreach (Rigidbody priorityCar in priorityCars)
		{
			if ((bool)priorityCar)
			{
				priorityCar.gameObject.SetActive(value: false);
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		TryActivate(other);
	}

	private void OnTriggerStay(Collider other)
	{
		TryActivate(other);
	}

	private void TryActivate(Collider other)
	{
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if (componentInParent == null || componentInParent.isNPC || Triggered || ((bool)RuleBasedAI.Instance && RuleBasedAI.Instance.module == DrivingModule.Adaptive && !RuleBasedAI.Instance.Evaluates(skill) && (!SignalOnlyPractice || requiredSignal == VehicleYieldZone.RequiredSignal.None)))
		{
			return;
		}
		Rigidbody component = componentInParent.GetComponent<Rigidbody>();
		if (!(component != null) || !(Vector3.Dot(component.linearVelocity, activationDirection) < 0.1f))
		{
			player = componentInParent;
			Triggered = true;
			if (feedback != null)
			{
				feedback.ShowMessage(SignalOnlyPractice ? ("Use your " + requiredSignal.ToString().ToLower() + " signal before turning.") : ((skill == DrivingSkill.Crosswalk) ? "Stop for people in your lane. Go when clear." : "Stop. Let the cars pass first."), Color.yellow);
			}
		}
	}

	private void FixedUpdate()
	{
		if (!Triggered)
		{
			return;
		}
		if (travelled == null || travelled.Length != priorityCars.Count)
		{
			travelled = new float[priorityCars.Count];
			speeds = new float[priorityCars.Count];
			started = new bool[priorityCars.Count];
			finished = new bool[priorityCars.Count];
		}
		elapsed += Time.fixedDeltaTime;
		Vector3 normalized = (trafficEnd - trafficStart).normalized;
		float num = Vector3.Distance(trafficStart, trafficEnd);
		bool trafficCleared = true;
		for (int i = 0; !SignalOnlyPractice && i < priorityCars.Count; i++)
		{
			Rigidbody rigidbody = priorityCars[i];
			if (rigidbody == null || finished[i])
			{
				continue;
			}
            if(skill==DrivingSkill.Crosswalk && started[i] && !rigidbody.gameObject.activeInHierarchy){finished[i]=true;continue;}
			if (elapsed < (float)i * headway)
			{
				trafficCleared = false;
				continue;
			}
			Quaternion rotation = Quaternion.LookRotation(normalized);
			if (!started[i])
			{
				if (skill != DrivingSkill.Crosswalk && !NpcVehicleSafety.SpawnClear(rigidbody.transform, trafficStart, rotation))
				{
					trafficCleared = false;
					continue;
				}
				rigidbody.position = trafficStart;
				rigidbody.rotation = rotation;
				rigidbody.transform.SetPositionAndRotation(trafficStart, rotation);
				started[i] = true;
			}
			float num2 = travelled[i];
			if (num2 < Vector3.Distance(trafficStart, conflictPoint) + 6f)
			{
				trafficCleared = false;
			}
			if (num2 >= num)
			{
				rigidbody.gameObject.SetActive(value: false);
				finished[i] = true;
				continue;
			}
			if (!rigidbody.gameObject.activeSelf)
			{
				rigidbody.gameObject.SetActive(value: true);
				Animator[] componentsInChildren = rigidbody.GetComponentsInChildren<Animator>();
				foreach (Animator animator in componentsInChildren)
				{
					if (!(animator.runtimeAnimatorController != null))
					{
						continue;
					}
					AnimatorControllerParameter[] parameters = animator.parameters;
					foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
					{
						if (animatorControllerParameter.name == "isWalking" && animatorControllerParameter.type == AnimatorControllerParameterType.Bool)
						{
							animator.SetBool("isWalking", value: true);
						}
					}
				}
			}
			float num3 = trafficSpeed * Time.fixedDeltaTime;
			if (skill != DrivingSkill.Crosswalk)
			{
				float horizon = Mathf.Max(12f, speeds[i] * speeds[i] / 10f + speeds[i] * 1.5f + 2f);
				float num4 = NpcVehicleSafety.Clearance(rigidbody.transform, trafficStart + normalized * num2, rotation, horizon);
				float num5 = Mathf.Min(trafficSpeed, Mathf.Sqrt(10f * Mathf.Max(0f, num4 - 1f)));
				speeds[i] = Mathf.MoveTowards(speeds[i], num5, Time.fixedDeltaTime * ((num5 < speeds[i]) ? 5f : 2.5f));
				num3 = Mathf.Min(speeds[i] * Time.fixedDeltaTime, Mathf.Max(0f, num4 - 0.75f));
				if (num3 <= 0.0001f)
				{
					speeds[i] = 0f;
				}
			}
			travelled[i] = Mathf.Min(num, num2 + num3);
			rigidbody.MovePosition(trafficStart + normalized * travelled[i]);
			rigidbody.MoveRotation(rotation);
		}
		if(skill!=DrivingSkill.Crosswalk&&waitUntilAllActorsExit&&finished!=null)foreach(bool done in finished)if(!done){trafficCleared=false;break;}
		if(skill==DrivingSkill.Crosswalk){trafficCleared=true;for(int i=0;i<priorityCars.Count;i++){var actor=priorityCars[i];if(!actor||!started[i]||finished[i]||!actor.gameObject.activeInHierarchy)continue;if(DrivingAssessmentGeometry.PedestrianConflicts(actor.position,normalized*trafficSpeed,conflictPoint,activationDirection)){trafficCleared=false;break;}}}
        TrafficCleared = trafficCleared;
		if (player == null || scored)
		{
			return;
		}
		if (!TrafficCleared && Mathf.Abs(player.carSpeed) <= 2f)
		{
			stoppedTime += Time.fixedDeltaTime;
		}
		if (!(skill==DrivingSkill.Crosswalk ? DrivingAssessmentGeometry.FrontDistance(player,conflictPoint-activationDirection.normalized*1.5f,activationDirection.normalized)>.15f : Vector3.Dot(player.transform.position-decisionLine,base.transform.forward)>0f))
		{
			return;
		}
		bool flag = (Passed = TrafficCleared && (skill==DrivingSkill.Crosswalk || stoppedTime >= requiredStopTime));
		scored = true;
		if (RuleBasedAI.Instance != null)
		{
			if (skill == DrivingSkill.Crosswalk)
			{
				RuleBasedAI.Instance.ReportCrosswalk(flag);
			}
			else
			{
				RuleBasedAI.Instance.ReportYieldToCar(flag);
			}
			if (requiredSignal != VehicleYieldZone.RequiredSignal.None)
			{
				TurnSignalController turnSignalController = Object.FindFirstObjectByType<TurnSignalController>();
				bool passed = turnSignalController != null && ((requiredSignal != VehicleYieldZone.RequiredSignal.Left) ? (turnSignalController.rightOn && !turnSignalController.leftOn) : (turnSignalController.leftOn && !turnSignalController.rightOn));
				RuleBasedAI.Instance.ReportTurnSignal(passed);
			}
		}
		else if (feedback != null)
		{
			feedback.ShowMessage(flag ? "Good! You waited for the cars." : "You went too soon. Wait for all cars.", flag ? Color.green : Color.red);
		}
	}
}
