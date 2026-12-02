using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuSettings : MonoBehaviour
{
	public Slider sensitivitySlider;
	public TMP_Text sensitivityValue;
	public Slider musicSlider;

	public Slider sfxSlider;

	public TMP_Dropdown resolutionDropdown;

	public TMP_Text musicValue;

	public TMP_Text sfxValue;

	private readonly List<Vector2Int> sizes = new List<Vector2Int>();

	private void Start()
	{
		Initialize();
	}

	public void Initialize()
	{
		GameSettings.Ensure();
		if(sensitivitySlider){ sensitivitySlider.onValueChanged.RemoveListener(ChangeSensitivity); sensitivitySlider.SetValueWithoutNotify(GameSettings.LookSensitivity); sensitivitySlider.onValueChanged.AddListener(ChangeSensitivity); }
		Time.timeScale = 1f;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		musicSlider.onValueChanged.RemoveListener(ChangeMusic);
		sfxSlider.onValueChanged.RemoveListener(ChangeSfx);
		musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
		sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
		musicSlider.onValueChanged.AddListener(ChangeMusic);
		sfxSlider.onValueChanged.AddListener(ChangeSfx);
		UpdateValues();
		resolutionDropdown.onValueChanged.RemoveListener(SelectResolution);
		sizes.Clear();
		sizes.AddRange(from r in (from r in Screen.resolutions
				select new Vector2Int(r.width, r.height) into r
				where r.x >= 640 && r.y >= 480
				select r).Distinct()
			orderby r.x, r.y
			select r);
		Vector2Int item = new Vector2Int(Screen.width, Screen.height);
		if (item.x >= 640 && item.y >= 480 && !sizes.Contains(item))
		{
			sizes.Add(item);
		}
		if (sizes.Count == 0)
		{
			sizes.Add(new Vector2Int(1280, 720));
		}
		resolutionDropdown.ClearOptions();
		resolutionDropdown.AddOptions(sizes.Select((Vector2Int s) => s.x + " x " + s.y).ToList());
		Vector2Int item2 = new Vector2Int(PlayerPrefs.GetInt("settings.width", item.x), PlayerPrefs.GetInt("settings.height", item.y));
		int num = sizes.IndexOf(item2);
		if (num < 0)
		{
			num = Mathf.Max(0, sizes.IndexOf(item));
		}
		resolutionDropdown.SetValueWithoutNotify(num);
		resolutionDropdown.RefreshShownValue();
		resolutionDropdown.onValueChanged.AddListener(SelectResolution);
	}

	public void SelectResolution(int index)
	{
		if (index >= 0 && index < sizes.Count)
		{
			GameSettings.SetResolution(sizes[index].x, sizes[index].y);
		}
	}

	private void ChangeMusic(float value)
	{
		GameSettings.SetMusic(value);
		UpdateValues();
	}

	private void ChangeSfx(float value)
	{
		GameSettings.SetSfx(value);
		UpdateValues();
	}

	public void ChangeSensitivity(float value) { GameSettings.SetLookSensitivity(value); UpdateValues(); }

	private void UpdateValues()
	{
		if(sensitivityValue) sensitivityValue.text = GameSettings.LookSensitivity.ToString("0.00") + "x";
		if ((bool)musicValue)
		{
			musicValue.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";
		}
		if ((bool)sfxValue)
		{
			sfxValue.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";
		}
	}

	private void OnDestroy()
	{
		if(sensitivitySlider) sensitivitySlider.onValueChanged.RemoveListener(ChangeSensitivity);
		if ((bool)musicSlider)
		{
			musicSlider.onValueChanged.RemoveListener(ChangeMusic);
		}
		if ((bool)sfxSlider)
		{
			sfxSlider.onValueChanged.RemoveListener(ChangeSfx);
		}
		if ((bool)resolutionDropdown)
		{
			resolutionDropdown.onValueChanged.RemoveListener(SelectResolution);
		}
	}
}
