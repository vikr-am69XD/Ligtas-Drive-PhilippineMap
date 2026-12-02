using System.Collections.Generic;
using UnityEngine;

public class MLEvaluator
{
	private class PerformanceStat
	{
		public string Name;

		public float Score;

		public int ClusterIndex;
	}

	private static float AssessmentRate(DrivingSkill skill)
	{
		if (!DrivingPerformance.TryGetAssessment(skill, out var rate))
		{
			return 1f;
		}
		return rate;
	}

	public static List<string> AnalyzePlayerWeaknesses()
	{
		List<PerformanceStat> list = new List<PerformanceStat>
		{
			new PerformanceStat
			{
				Name = "StopSign",
				Score = AssessmentRate(DrivingSkill.StopSign)
			},
			new PerformanceStat
			{
				Name = "SchoolZone",
				Score = AssessmentRate(DrivingSkill.SchoolZone)
			},
			new PerformanceStat
			{
				Name = "Crosswalk",
				Score = AssessmentRate(DrivingSkill.Crosswalk)
			},
			new PerformanceStat
			{
				Name = "TrafficYield",
				Score = AssessmentRate(DrivingSkill.TrafficYield)
			},
			new PerformanceStat
			{
				Name = "TrafficLight",
				Score = AssessmentRate(DrivingSkill.TrafficLight)
			},
			new PerformanceStat
			{
				Name = "TurnSignal",
				Score = AssessmentRate(DrivingSkill.TurnSignal)
			}
		};
		float num = 1f;
		float num2 = 1f;
		foreach (PerformanceStat item in list)
		{
			if (item.Score < num2)
			{
				num2 = item.Score;
			}
		}
		float num3 = num2;
		if (num3 >= 0.95f)
		{
			Debug.Log("[ML Analyzer] Player is highly skilled. No weak clusters detected.");
			return new List<string>();
		}
		int num4 = 10;
		for (int i = 0; i < num4; i++)
		{
			foreach (PerformanceStat item2 in list)
			{
				float num5 = Mathf.Abs(item2.Score - num);
				float num6 = Mathf.Abs(item2.Score - num3);
				item2.ClusterIndex = ((!(num5 < num6)) ? 1 : 0);
			}
			float num7 = 0f;
			float num8 = 0f;
			int num9 = 0;
			int num10 = 0;
			foreach (PerformanceStat item3 in list)
			{
				if (item3.ClusterIndex == 0)
				{
					num7 += item3.Score;
					num9++;
				}
				else
				{
					num8 += item3.Score;
					num10++;
				}
			}
			float num11 = ((num9 > 0) ? (num7 / (float)num9) : num);
			float num12 = ((num10 > 0) ? (num8 / (float)num10) : num3);
			if (Mathf.Approximately(num, num11) && Mathf.Approximately(num3, num12))
			{
				break;
			}
			num = num11;
			num3 = num12;
		}
		List<string> list2 = new List<string>();
		foreach (PerformanceStat item4 in list)
		{
			if (item4.ClusterIndex == 1)
			{
				list2.Add(item4.Name);
				Debug.Log($"[ML Analyzer] Weakness Identified: {item4.Name} ({item4.Score * 100f}%)");
			}
		}
		return list2;
	}
}
