using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSettings : MonoBehaviour
{
	public const string SensitivityKey = "settings.lookSensitivity";
	public static float LookSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), .25f, 3f);
	public static void SetLookSensitivity(float value) { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, .25f, 3f)); PlayerPrefs.Save(); }

	public const string MusicKey = "settings.music";

	public const string SfxKey = "settings.sfx";

	public const string WidthKey = "settings.width";

	public const string HeightKey = "settings.height";

	private static GameSettings instance;

	private readonly Dictionary<AudioSource, float> levels = new Dictionary<AudioSource, float>();

	private float nextScan;

	public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("settings.music", 1f));

	public static float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("settings.sfx", 1f));

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Clear()
	{
		instance = null;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Boot()
	{
		Ensure();
		ApplySavedResolution();
		SceneTransition.Prewarm();
	}

	public static void Ensure()
	{
		if (!instance)
		{
			GameObject obj = new GameObject("Game Settings");
			instance = obj.AddComponent<GameSettings>();
			Object.DontDestroyOnLoad(obj);
		}
	}

	private void Awake()
	{
		if ((bool)instance && instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		instance = this;
		SceneManager.sceneLoaded += Loaded;
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= Loaded;
		if (instance == this)
		{
			instance = null;
		}
	}

	private void Loaded(Scene scene, LoadSceneMode mode)
	{
		ApplyVolumes();
	}

	private void Update()
	{
		if (!(Time.unscaledTime < nextScan))
		{
			nextScan = Time.unscaledTime + 0.5f;
			ApplyVolumes();
		}
	}

	public static void SetMusic(float value)
	{
		PlayerPrefs.SetFloat("settings.music", Mathf.Clamp01(value));
		PlayerPrefs.Save();
		Ensure();
		instance.ApplyVolumes();
	}

	public static void SetSfx(float value)
	{
		PlayerPrefs.SetFloat("settings.sfx", Mathf.Clamp01(value));
		PlayerPrefs.Save();
		Ensure();
		instance.ApplyVolumes();
	}

	public static bool IsMusic(AudioSource source)
	{
		if (!(source.name == "BGM"))
		{
			return source.name.ToLowerInvariant().Contains("music");
		}
		return true;
	}

	public static void Register(AudioSource source, float baseVolume)
	{
		Ensure();
		instance.levels[source] = baseVolume;
		source.volume = baseVolume * (IsMusic(source) ? MusicVolume : SfxVolume);
	}

	public void ApplyVolumes()
	{
		foreach(var dead in levels.Keys.Where(source => !source).ToArray()) levels.Remove(dead);
		AudioSource[] array = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (AudioSource audioSource in array)
		{
			if (!levels.TryGetValue(audioSource, out var value))
			{
				value = audioSource.volume;
				levels[audioSource] = value;
			}
			audioSource.volume = value * (IsMusic(audioSource) ? MusicVolume : SfxVolume);
		}
	}

	public static void SetResolution(int width, int height)
	{
		if (width >= 640 && height >= 480)
		{
			PlayerPrefs.SetInt("settings.width", width);
			PlayerPrefs.SetInt("settings.height", height);
			PlayerPrefs.Save();
			if (!Application.isEditor)
			{
				Screen.SetResolution(width, height, Screen.fullScreenMode);
			}
		}
	}

	private static void ApplySavedResolution()
	{
		int num = PlayerPrefs.GetInt("settings.width", 0);
		int num2 = PlayerPrefs.GetInt("settings.height", 0);
		if (num >= 640 && num2 >= 480 && !Application.isEditor)
		{
			Screen.SetResolution(num, num2, Screen.fullScreenMode);
		}
	}
}
