using UnityEngine;

public class LoadingIntersectionTraffic : MonoBehaviour
{
	public Transform[] vehicles;

	public float[] distances;

	public float speed = 5f;

	public Renderer[] redLenses;

	public Renderer[] yellowLenses;

	public Renderer[] greenLenses;

	public bool[] eastWestSignals;

	private float clock;

	private void OnEnable()
	{
		ResetSequence();
	}

	public void ResetSequence()
	{
		clock = 0f;
		distances = new float[4] { -32f, 4f, -25f, 27f };
		if (vehicles != null)
		{
			for (int i = 0; i < vehicles.Length; i++)
			{
				Pose(i);
			}
			Signals();
		}
	}

	private void Signals()
	{
		if (redLenses != null)
		{
			float num = clock % 26f;
			for (int i = 0; i < redLenses.Length; i++)
			{
				bool num2 = eastWestSignals[i];
				bool flag = (num2 ? (num < 10f) : (num >= 13f && num < 23f));
				bool flag2 = (num2 ? (num >= 10f && num < 12f) : (num >= 23f && num < 25f));
				Lens(redLenses[i], new Color(1f, 0.08f, 0.05f), !flag && !flag2);
				Lens(yellowLenses[i], new Color(1f, 0.72f, 0.04f), flag2);
				Lens(greenLenses[i], new Color(0.08f, 1f, 0.28f), flag);
			}
		}
	}

	private static void Lens(Renderer renderer, Color color, bool lit)
	{
		if ((bool)renderer)
		{
			MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
			renderer.GetPropertyBlock(materialPropertyBlock);
			materialPropertyBlock.SetColor("_BaseColor", color * (lit ? 1f : 0.18f));
			materialPropertyBlock.SetColor("_Color", color * (lit ? 1f : 0.18f));
			materialPropertyBlock.SetColor("_EmissionColor", lit ? (color * 3f) : Color.black);
			renderer.SetPropertyBlock(materialPropertyBlock);
		}
	}

	private void Pose(int i)
	{
		if ((bool)vehicles[i])
		{
			Vector3 vector = i switch
			{
				2 => Vector3.forward, 
				1 => Vector3.left, 
				0 => Vector3.right, 
				_ => Vector3.back, 
			};
			Vector3 vector2 = i switch
			{
				2 => new Vector3(3.7f, 0f, 0f), 
				1 => new Vector3(0f, 0f, 3.7f), 
				0 => new Vector3(0f, 0f, -3.7f), 
				_ => new Vector3(-3.7f, 0f, 0f), 
			};
			vehicles[i].localPosition = vector * distances[i] + vector2 + Vector3.up * 0.16f;
			vehicles[i].localRotation = Quaternion.LookRotation(vector);
		}
	}

	private void Update()
	{
		clock += Time.unscaledDeltaTime;
		Signals();
		for (int i = 0; i < vehicles.Length; i++)
		{
			if ((bool)vehicles[i])
			{
				bool num = ((i < 2) ? (clock % 26f < 10f) : (clock % 26f >= 13f && clock % 26f < 23f));
				float num2 = distances[i] + speed * Time.unscaledDeltaTime;
				if (!num && distances[i] <= -17f)
				{
					num2 = Mathf.Min(num2, -17f);
				}
				if (num2 > 46f)
				{
					num2 = -46f;
				}
				distances[i] = num2;
				Pose(i);
			}
		}
	}
}
