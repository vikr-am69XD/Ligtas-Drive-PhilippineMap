using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RouteProfile
{
	public string profileName;

	public GameObject waypointFolder;

	public List<GameObject> stopSignChallenges = new List<GameObject>();

	public List<GameObject> schoolZoneChallenges = new List<GameObject>();

	public List<GameObject> crosswalkChallenges = new List<GameObject>();

	public List<GameObject> trafficYieldChallenges = new List<GameObject>();

	public List<GameObject> turnSignalChallenges = new List<GameObject>();

	public List<GameObject> trafficLightChallenges = new List<GameObject>();

	public List<GameObject> For(DrivingSkill skill)
	{
		return skill switch
		{
			DrivingSkill.StopSign => stopSignChallenges, 
			DrivingSkill.SchoolZone => schoolZoneChallenges, 
			DrivingSkill.Crosswalk => crosswalkChallenges, 
			DrivingSkill.TrafficYield => trafficYieldChallenges, 
			DrivingSkill.TrafficLight => trafficLightChallenges, 
			_ => turnSignalChallenges, 
		};
	}
}
