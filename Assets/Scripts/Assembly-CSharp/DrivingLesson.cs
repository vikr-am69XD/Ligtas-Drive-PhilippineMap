using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class DrivingLesson : MonoBehaviour
{
	public DrivingSkill skill;

	public Vector3 direction;

	[TextArea(3, 12)]
	public string message;

	private bool shown;

	private void OnTriggerEnter(Collider other)
	{
		TryShow(other);
	}

	private void OnTriggerStay(Collider other)
	{
		TryShow(other);
	}

	private void TryShow(Collider other)
	{
		if (!enabled || TutorialRouteFlow.Instance || shown || RuleBasedAI.Instance == null || RuleBasedAI.Instance.module != DrivingModule.Tutorial)
		{
			return;
		}
		PrometeoCarController componentInParent = other.GetComponentInParent<PrometeoCarController>();
		if ((bool)componentInParent && !componentInParent.isNPC)
		{
			Rigidbody component = componentInParent.GetComponent<Rigidbody>();
			if ((!component || !(Vector3.Dot(component.linearVelocity, direction) < 0.1f)) && !(TutorialManager.Instance == null))
			{
				shown = true;
				TutorialManager.Instance.ShowTutorial(DrivingPrompts.LessonTitle(skill, message) + "\n\n" + Instruction(skill) + "\n\nPress Enter or Continue.");
			}
		}
	}

	public static string Instruction(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => "S: brake. Hold Space to stay stopped.\nStop before the sign. Wait 2 seconds.\nLook both ways. W: go when safe.", 
			DrivingSkill.SchoolZone => "Hold S to slow down.\nStay at 20 km/h or less.\nUse W gently. Watch for children.", 
			DrivingSkill.TrafficLight => "Red: brake with S. Stop before the line.\nHold Space to stay stopped.\nYellow: stop if safe. If too close, keep going.\nGreen: press W if there is space ahead.\nKeep the crossing clear.", 
			DrivingSkill.Crosswalk => "S: brake. Hold Space to stay stopped.\nStop before the crossing. Wait for everyone.\nCheck for more people. W: go when clear.", 
			DrivingSkill.TrafficYield => "S: brake. Hold Space to stay stopped.\nStop before you enter. Let all cars pass.\nW: go when you have enough space.", 
			_ => "Q: left signal. E: right signal.\nSignal before turning. Check for cars.\nA / D: steer left / right.\nPress Q or E again to turn the signal off.", 
		};
	}
}

