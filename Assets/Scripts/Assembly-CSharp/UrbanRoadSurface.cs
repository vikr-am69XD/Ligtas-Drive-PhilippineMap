using UnityEngine;

public class UrbanRoadSurface : MonoBehaviour { public bool sidewalk; }

public static class RoadSurfaceRegistry
{
    public static bool IsRoad(Collider c)
    {
        if(!c||c.isTrigger)return false;var urban=c.GetComponent<UrbanRoadSurface>();if(urban)return !urban.sidewalk;
        string n=c.name.Replace(' ','_');return n=="AA_-_Preset_001_-_Curve.080"||n.Contains("_Crossing.");
    }
    public static bool IsSidewalk(Collider c)
    {
        if(!c||c.isTrigger)return false;var urban=c.GetComponent<UrbanRoadSurface>();if(urban)return urban.sidewalk;
        string n=c.name.Replace(' ','_');return n=="AA_-_Preset_001_-_Curve.024"||n=="AA_-_Preset_001_-_Curve.667";
    }
}
