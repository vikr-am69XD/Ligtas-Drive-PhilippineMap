using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class DriveUITheme
{
	public static readonly Color Background = new Color(0.025f, 0.045f, 0.075f, 1f);

	public static readonly Color Panel = new Color(0.045f, 0.075f, 0.115f, 0.96f);

	public static readonly Color Raised = new Color(0.09f, 0.135f, 0.19f, 1f);

	public static readonly Color Accent = new Color(0.25f, 0.85f, 0.73f, 1f);

	public static readonly Color Ink = new Color(0.025f, 0.075f, 0.09f, 1f);

	public static readonly Color Text = new Color(0.93f, 0.96f, 0.99f, 1f);

	public static readonly Color Muted = new Color(0.64f, 0.73f, 0.81f, 1f);

	public static Sprite Rounded => Resources.Load<Sprite>("UI/CleanPanel");

	public static TMP_FontAsset Font => TMP_Settings.defaultFontAsset;

	public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
	{
		RectTransform component = new GameObject(name, typeof(RectTransform))
		{
			layer = 5
		}.GetComponent<RectTransform>();
		component.SetParent(parent, worldPositionStays: false);
		Vector2 vector = (component.pivot = new Vector2(0.5f, 0.5f));
		Vector2 anchorMin = (component.anchorMax = vector);
		component.anchorMin = anchorMin;
		component.sizeDelta = size;
		component.anchoredPosition = position;
		return component;
	}

	public static Image Surface(RectTransform rect, Color color, bool blocks = false)
	{
		Image image = rect.GetComponent<Image>();
		if (!image)
		{
			image = rect.gameObject.AddComponent<Image>();
		}
		image.sprite = Rounded;
		image.type = Image.Type.Sliced;
		image.color = color;
		image.raycastTarget = blocks;
		return image;
	}

	public static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Vector2 bounds, Vector2 position, bool bold = false)
	{
		TextMeshProUGUI textMeshProUGUI = Rect(name, parent, bounds, position).gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.font = Font;
		textMeshProUGUI.text = value;
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.color = Text;
		textMeshProUGUI.alignment = TextAlignmentOptions.MidlineLeft;
		textMeshProUGUI.fontStyle = (bold ? FontStyles.Bold : FontStyles.Normal);
		textMeshProUGUI.raycastTarget = false;
		return textMeshProUGUI;
	}
}
