using System.Collections.Generic;
using UnityEngine;

public static class TrafficLensAppearance
{
	private static readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();

	private static readonly Dictionary<Material, Material> runtimeMaterials = new Dictionary<Material, Material>();

	public static Material CreateMaterial(Color color)
	{
		Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
		material.EnableKeyword("_EMISSION");
		material.SetColor("_BaseColor", new Color(color.r * 0.12f, color.g * 0.12f, color.b * 0.12f, 1f));
		material.SetColor("_EmissionColor", color * 5f);
		material.SetTexture("_BaseMap", Texture2D.whiteTexture);
		material.SetTexture("_EmissionMap", Texture2D.whiteTexture);
		material.SetFloat("_Metallic", 0f);
		material.SetFloat("_Smoothness", 0.4f);
		return material;
	}

	public static void Apply(GameObject lens, Color color, bool illuminated)
	{
		if (!lens)
		{
			return;
		}
		lens.SetActive(value: true);
		Renderer[] componentsInChildren = lens.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			renderer.enabled = true;
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!Application.isPlaying || ((bool)material && material.HasProperty("_EmissionColor") && material.IsKeywordEnabled("_EMISSION")))
				{
					continue;
				}
				if (!material)
				{
					sharedMaterials[j] = CreateMaterial(color);
					sharedMaterials[j].hideFlags = HideFlags.DontSave;
				}
				else
				{
					if (!runtimeMaterials.TryGetValue(material, out var value))
					{
						value = CreateMaterial(color);
						value.name = material.name + " luminous lens";
						value.hideFlags = HideFlags.DontSave;
						runtimeMaterials[material] = value;
					}
					sharedMaterials[j] = value;
				}
				flag = true;
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
			for (int k = 0; k < sharedMaterials.Length; k++)
			{
				renderer.GetPropertyBlock(properties, k);
				Color value2 = (illuminated ? color : new Color(color.r * 0.12f, color.g * 0.12f, color.b * 0.12f, 1f));
				properties.SetColor("_BaseColor", value2);
				properties.SetColor("_Color", value2);
				properties.SetColor("_EmissionColor", illuminated ? (color * 5f) : Color.black);
				renderer.SetPropertyBlock(properties, k);
				properties.Clear();
			}
		}
	}
}
