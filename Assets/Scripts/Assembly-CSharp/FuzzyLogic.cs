using UnityEngine;

public static class FuzzyLogic
{
	private static float D_VeryClose(float d)
	{
		return Trap(d, 0f, 0f, 6f, 12f);
	}

	private static float D_Close(float d)
	{
		return Tri(d, 8f, 15f, 24f);
	}

	private static float D_Far(float d)
	{
		return Trap(d, 18f, 30f, 999f, 999f);
	}

	private static float S_Slow(float s)
	{
		return Trap(s, 0f, 0f, 0.35f, 0.55f);
	}

	private static float S_Normal(float s)
	{
		return Tri(s, 0.4f, 0.75f, 1.05f);
	}

	private static float S_Fast(float s)
	{
		return Trap(s, 0.9f, 1.15f, 999f, 999f);
	}

	private static float A_Straight(float a)
	{
		return Trap(a, 0f, 0f, 8f, 18f);
	}

	private static float A_Moderate(float a)
	{
		return Tri(a, 12f, 30f, 52f);
	}

	private static float A_Sharp(float a)
	{
		return Trap(a, 42f, 60f, 999f, 999f);
	}

	private static float St_Slight(float a)
	{
		return Trap(a, 0f, 0f, 8f, 18f);
	}

	private static float St_Moderate(float a)
	{
		return Tri(a, 12f, 28f, 48f);
	}

	private static float St_Hard(float a)
	{
		return Trap(a, 38f, 55f, 999f, 999f);
	}

	public static float GetThrottle(float distance, float speedRatio, float angleToTarget)
	{
		float num = D_VeryClose(distance);
		float a = D_Close(distance);
		D_Far(distance);
		float b = S_Slow(speedRatio);
		float b2 = S_Normal(speedRatio);
		float b3 = S_Fast(speedRatio);
		float a2 = A_Straight(angleToTarget);
		float a3 = A_Moderate(angleToTarget);
		float a4 = A_Sharp(angleToTarget);
		float num2 = num;
		float num3 = Min(a, b3);
		float num4 = Min(a, b2);
		float num5 = Min(a, b);
		float num6 = Min(a4, b3);
		float num7 = Min(a4, b2);
		float num8 = Min(a4, b);
		float num9 = Min(a3, b3);
		float num10 = Min(a3, b2);
		float num11 = Min(a3, b);
		float num12 = Min(a2, b);
		float num13 = Min(a2, b2);
		float num14 = Min(a2, b3);
		float num15 = Mathf.Clamp((speedRatio - 1.25f) * 4f, 0f, 1f);
		float num16 = num2 * -1f + num3 * -0.8f + num4 * -0.4f + num5 * 0f + num6 * -1f + num7 * -0.8f + num8 * -0.1f + num9 * -0.6f + num10 * 0f + num11 * 0.5f + num12 * 1f + num13 * 0.6f + num14 * -0.2f + num15 * -1f;
		float num17 = num2 + num3 + num4 + num5 + num6 + num7 + num8 + num9 + num10 + num11 + num12 + num13 + num14 + num15;
		if (num17 < 0.001f)
		{
			return 0.5f;
		}
		return Mathf.Clamp(num16 / num17, -1f, 1f);
	}

	public static float GetSteer(float angleToWaypoint, bool isLeft)
	{
		float num = St_Slight(angleToWaypoint);
		float num2 = St_Moderate(angleToWaypoint);
		float num3 = St_Hard(angleToWaypoint);
		float num4 = num * 0.2f + num2 * 0.65f + num3 * 1f;
		float num5 = num + num2 + num3;
		if (num5 < 0.001f)
		{
			return 0f;
		}
		float num6 = Mathf.Clamp(num4 / num5, 0f, 1f);
		if (!isLeft)
		{
			return num6;
		}
		return 0f - num6;
	}

	private static float Tri(float x, float a, float b, float c)
	{
		if (x <= a || x >= c)
		{
			return 0f;
		}
		if (x <= b)
		{
			return (x - a) / (b - a);
		}
		return (c - x) / (c - b);
	}

	private static float Trap(float x, float a, float b, float c, float d)
	{
		if (x <= a || x >= d)
		{
			return 0f;
		}
		if (x >= b && x <= c)
		{
			return 1f;
		}
		if (x < b)
		{
			return (x - a) / (b - a);
		}
		return (d - x) / (d - c);
	}

	private static float Min(float a, float b)
	{
		return Mathf.Min(a, b);
	}
}
