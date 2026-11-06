public static class DrivingPrompts
{
	public const string Continue = "Press Enter or Continue.";

	public const string Controls = "W: drive\nS: brake / reverse\nA / D: steer\nSpace: handbrake\nQ / E: left / right signal\nEsc: pause";

	public static string Introduction(DrivingModule module)
	{
		if(module==DrivingModule.Tutorial)return "KEEP TO THE RIGHT LANE\n\nFollow the flat cyan chevrons on the road.\nW: drive. S: brake. A / D: steer.\nOut of lane for 3 seconds = a penalty.\nTurns are allowed. Rejoin the chevrons after turning.\n\nH: review. Esc: pause.\nEnter: drive.";
        string text;
		string text2;
		switch (module)
		{
		case DrivingModule.Tutorial:
			text = "LEARN TO DRIVE";
			text2 = "Keep right. Follow the flat cyan chevrons.\nLearn each road rule before you try it.\nMistakes here do not affect your test scores.";
			break;
		case DrivingModule.TrafficSigns:
			text = "SIGNS AND LIGHTS TEST";
			text2 = "Follow both routes.\nObey signs and lights. Signal before turning.\nYour score helps choose your next practice.";
			break;
		case DrivingModule.PedestrianYielding:
			text = "PEOPLE AND CARS TEST";
			text2 = "Follow both routes.\nStop for people crossing. Let other cars pass.\nWait for the last person or car.";
			break;
		default:
			text = "YOUR PRACTICE";
			text2 = "Practise the rules you need help with.\nCheck your goal at the top.\nPractice does not change your test scores.";
			break;
		}
		return text + "\n\n" + text2 + "\nKeep right. Follow the flat cyan chevrons." + "\n\nW: drive\nS: brake / reverse\nA / D: steer\nSpace: handbrake\nQ / E: left / right signal\nEsc: pause\n\nPress Enter or Continue.";
	}

	public static string LessonTitle(DrivingSkill skill, string previous)
	{
		switch (skill)
		{
		case DrivingSkill.StopSign:
			return "Stop sign ahead.";
		case DrivingSkill.SchoolZone:
			return "School zone ahead.";
		case DrivingSkill.TrafficLight:
			return "Traffic lights ahead.";
		case DrivingSkill.Crosswalk:
			return "People will cross ahead.";
		case DrivingSkill.TrafficYield:
			return "Cars will pass ahead.";
		default:
			if (!previous.ToLowerInvariant().Contains("left"))
			{
				if (!previous.ToLowerInvariant().Contains("right"))
				{
					return "Turn ahead.";
				}
				return "Right turn ahead.";
			}
			return "Left turn ahead.";
		}
	}
}




