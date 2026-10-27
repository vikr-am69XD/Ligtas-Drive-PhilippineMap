using UnityEngine;

public class PriorityJeepVariant : MonoBehaviour
{
	public GameObject jeepVisual;

	public Renderer[] carRenderers;

	public BoxCollider jeepBody;

	[Range(0f, 1f)]
	public float jeepChance = 0.4f;

	public bool IsJeep { get; private set; }

	private void OnEnable()
	{
		ChooseVariant();
	}

	public void ChooseVariant()
	{
		IsJeep = Random.value < jeepChance;
		if ((bool)jeepVisual)
		{
			jeepVisual.SetActive(IsJeep);
		}
		if ((bool)jeepBody)
		{
			jeepBody.enabled = IsJeep;
		}
		Renderer[] array = carRenderers;
		foreach (Renderer renderer in array)
		{
			if ((bool)renderer)
			{
				renderer.enabled = !IsJeep;
			}
		}
	}
}
