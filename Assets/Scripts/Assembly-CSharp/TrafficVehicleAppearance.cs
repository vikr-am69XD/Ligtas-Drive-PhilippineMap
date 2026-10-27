using UnityEngine;

public class TrafficVehicleAppearance : MonoBehaviour
{
	public GameObject[] models;

	public Material[] paintPalette;

	public Renderer[] paintedRenderers;

	public Renderer[] plainPaintRenderers;

	public bool randomModel = true;

	private void Start()
	{
		Randomize();
	}

	public void Randomize()
	{
		if (models != null && models.Length != 0)
		{
			int num = (randomModel ? Random.Range(0, models.Length) : 0);
			for (int i = 0; i < models.Length; i++)
			{
				if ((bool)models[i])
				{
					models[i].SetActive(i == num);
				}
			}
		}
		if (paintPalette == null || paintPalette.Length == 0)
		{
			return;
		}
		int num2 = Random.Range(0, paintPalette.Length);
		Material material = paintPalette[num2];
		Renderer[] array = paintedRenderers;
		foreach (Renderer renderer in array)
		{
			if ((bool)renderer)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				sharedMaterials[0] = material;
				renderer.sharedMaterials = sharedMaterials;
			}
		}
		Color[] array2 = new Color[7]
		{
			Color.black,
			new Color(0.1f, 0.25f, 0.6f),
			new Color(0.4f, 0.43f, 0.46f),
			new Color(0.08f, 0.4f, 0.17f),
			new Color(0.6f, 0.06f, 0.03f),
			Color.white,
			new Color(0.8f, 0.6f, 0.04f)
		};
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		materialPropertyBlock.SetColor("_BaseColor", array2[num2 % array2.Length]);
		array = plainPaintRenderers;
		foreach (Renderer renderer2 in array)
		{
			if ((bool)renderer2)
			{
				renderer2.SetPropertyBlock(materialPropertyBlock, 0);
			}
		}
	}
}
