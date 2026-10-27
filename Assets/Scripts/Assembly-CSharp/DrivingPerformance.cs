using System;
using System.Collections.Generic;
using UnityEngine;

public static class DrivingPerformance
{
	public static string Key(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => "stopSign", 
			DrivingSkill.SchoolZone => "schoolZone", 
			DrivingSkill.TrafficLight => "trafficLight", 
			DrivingSkill.Crosswalk => "crosswalk", 
			DrivingSkill.TrafficYield => "yieldCar", 
			_ => "turnSignal", 
		};
	}

	public static string Label(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => "Stop signs", 
			DrivingSkill.SchoolZone => "Speed-limit compliance", 
			DrivingSkill.TrafficLight => "Traffic lights", 
			DrivingSkill.Crosswalk => "Pedestrian yielding", 
			DrivingSkill.TrafficYield => "Vehicle yielding", 
			_ => "Turn signals", 
		};
	}

	public static string Source(DrivingSkill skill)
	{
		if (skill != DrivingSkill.Crosswalk && skill != DrivingSkill.TrafficYield)
		{
			return "TrafficSigns";
		}
		return "PedestrianYielding";
	}

	public static string AssessmentKey(DrivingSkill skill)
	{
		return "assessment_" + Source(skill) + "_" + Key(skill);
	}

	public static bool TryGetAssessment(DrivingSkill skill, out float rate)
	{
		string text = AssessmentKey(skill);
		if (PlayerPrefs.GetInt(text + "_attempts", 0) > 0)
		{
			rate = PlayerPrefs.GetFloat(text + "_rate");
			return true;
		}
		if (PlayerPrefs.GetInt(Source(skill) + "_completed", 0) > 0)
		{
			rate = 1f;
			return false;
		}
		text = Key(skill);
		rate = PlayerPrefs.GetFloat(text + "_compliance_rate", 1f);
		return PlayerPrefs.GetInt(text + "_attempts", 0) > 0;
	}

	public static List<DrivingSkill> WeakSkills(float threshold)
	{
		List<DrivingSkill> list = new List<DrivingSkill>();
		foreach (DrivingSkill value in Enum.GetValues(typeof(DrivingSkill)))
		{
			if (TryGetAssessment(value, out var rate) && rate < threshold)
			{
				list.Add(value);
			}
		}
		list.Sort((DrivingSkill a, DrivingSkill b) =>
		{
			TryGetAssessment(a, out var rate2);
			TryGetAssessment(b, out var rate3);
			return rate2.CompareTo(rate3);
		});
		return list;
	}

	public static void SaveCompleted(RuleBasedAI score)
	{
		if (score.module == DrivingModule.Tutorial)
		{
			PlayerPrefs.SetInt("tutorial_completed", 1);
			PlayerPrefs.Save();
			return;
		}
		foreach (DrivingSkill value in Enum.GetValues(typeof(DrivingSkill)))
		{
			if (score.Evaluates(value))
			{
				string text = ((score.module == DrivingModule.Adaptive) ? ("practice_" + Key(value)) : ("assessment_" + score.module.ToString() + "_" + Key(value)));
				PlayerPrefs.SetInt(text + "_attempts", score.Attempts(value));
				PlayerPrefs.SetInt(text + "_passed", score.Passes(value));
				if (score.Attempts(value) > 0)
				{
					PlayerPrefs.SetFloat(text + "_rate", (float)score.Passes(value) / (float)score.Attempts(value));
				}
				else
				{
					PlayerPrefs.DeleteKey(text + "_rate");
				}
			}
		}
		PlayerPrefs.SetInt(score.module.ToString() + "_completed", 1);
		PlayerPrefs.SetFloat(score.module.ToString() + "_compliance_rate", score.OverallCompliance);
		PlayerPrefs.Save();
	}
}
