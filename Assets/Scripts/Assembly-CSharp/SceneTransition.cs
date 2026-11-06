using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
	private Image fill;

	private Image blockerImage;

	private TMP_Text status;

	private GameObject environment;

	private readonly Dictionary<Canvas, bool> sceneCanvases = new Dictionary<Canvas, bool>();

	private static ResourceRequest viewRequest;

	public static bool IsLoading { get; private set; }

	public static int CompletedTransitions { get; private set; }

	public static string LastDestination { get; private set; }

	public static void Prewarm()
	{
		if (viewRequest == null)
		{
			viewRequest = Resources.LoadAsync<GameObject>("UI/LoadingIntersection");
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Clear()
	{
		IsLoading = false;
		CompletedTransitions = 0;
		LastDestination = null;
		viewRequest = null;
	}

	public static void Go(string scene)
	{
		if (!IsLoading)
		{
			if (!Application.CanStreamedLevelBeLoaded(scene))
			{
				Debug.LogError("Scene is not in build settings: " + scene);
				return;
			}
			IsLoading = true;
			LastDestination = scene;
			GameObject obj = new GameObject("Loading transition");
			Object.DontDestroyOnLoad(obj);
			SceneTransition sceneTransition = obj.AddComponent<SceneTransition>();
			sceneTransition.Build(scene);
			sceneTransition.StartCoroutine(sceneTransition.Load(scene));
		}
	}

	private static string Title(string scene)
	{
		return scene switch
		{
			"mainMenu" => "Main menu", 
			"TutorialModule" => "Tutorial", 
			"TrafficSignModule" => "Signs and lights", 
			"PedestrianAndYieldingModule" => "People and cars", 
			"AdaptiveModule" => "Your practice", 
			_ => "Driving course", 
		};
	}

	private void Build(string scene)
	{
		Time.timeScale = 0f;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		HideSceneUI();
		Canvas.preWillRenderCanvases += HideSceneUI;
		Prewarm();
		GameObject obj = new GameObject("Loading UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		Canvas component = obj.GetComponent<Canvas>();
		component.renderMode = RenderMode.ScreenSpaceOverlay;
		component.sortingOrder = 3000;
		CanvasScaler component2 = obj.GetComponent<CanvasScaler>();
		component2.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		component2.referenceResolution = new Vector2(1920f, 1080f);
		component2.matchWidthOrHeight = 0.5f;
		RectTransform rectTransform = DriveUITheme.Rect("Input blocker", component.transform, Vector2.zero, Vector2.zero);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		blockerImage = DriveUITheme.Surface(rectTransform, DriveUITheme.Background, blocks: true);
		blockerImage.sprite = null;
		blockerImage.type = Image.Type.Simple;
		RectTransform rectTransform2 = DriveUITheme.Rect("Loading card", component.transform, new Vector2(780f, 210f), new Vector2(0f, 140f));
		Vector2 anchorMin = (rectTransform2.anchorMax = new Vector2(0.5f, 0f));
		rectTransform2.anchorMin = anchorMin;
		DriveUITheme.Surface(rectTransform2, DriveUITheme.Panel, blocks: true);
		DriveUITheme.Label("Destination", rectTransform2, "Opening " + Title(scene), 32f, new Vector2(680f, 48f), new Vector2(0f, 52f), bold: true).alignment = TextAlignmentOptions.Center;
		status = DriveUITheme.Label("Progress", rectTransform2, "Getting the road ready…", 22f, new Vector2(680f, 40f), new Vector2(0f, 8f));
		status.color = DriveUITheme.Muted;
		status.alignment = TextAlignmentOptions.Center;
		RectTransform rectTransform3 = DriveUITheme.Rect("Progress track", rectTransform2, new Vector2(650f, 10f), new Vector2(0f, -44f));
		DriveUITheme.Surface(rectTransform3, DriveUITheme.Raised);
		RectTransform rectTransform4 = DriveUITheme.Rect("Progress fill", rectTransform3, Vector2.zero, Vector2.zero);
		rectTransform4.anchorMin = Vector2.zero;
		rectTransform4.anchorMax = new Vector2(0f, 1f);
		anchorMin = (rectTransform4.offsetMax = Vector2.zero);
		rectTransform4.offsetMin = anchorMin;
		fill = DriveUITheme.Surface(rectTransform4, DriveUITheme.Accent);
		TextMeshProUGUI textMeshProUGUI = DriveUITheme.Label("Brand", component.transform, "LIGTAS DRIVE", 23f, new Vector2(360f, 44f), new Vector2(42f, -40f), bold: true);
		RectTransform rectTransform5 = textMeshProUGUI.rectTransform;
		anchorMin = (textMeshProUGUI.rectTransform.anchorMax = new Vector2(0f, 1f));
		rectTransform5.anchorMin = anchorMin;
		textMeshProUGUI.rectTransform.pivot = new Vector2(0f, 1f);
	}

	private void LateUpdate()
	{
		if (IsLoading)
		{
			HideSceneUI();
		}
	}

	private void HideSceneUI()
	{
		Canvas[] array = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Canvas canvas in array)
		{
			if (!canvas.transform.IsChildOf(base.transform))
			{
				if (!sceneCanvases.ContainsKey(canvas))
				{
					sceneCanvases.Add(canvas, canvas.enabled);
				}
				canvas.enabled = false;
			}
		}
	}

	private IEnumerator Load(string scene)
	{
		yield return null;
		// Keep loading independent of the editor Game view being focused.
		yield return null;
		while (!viewRequest.isDone)
		{
			yield return null;
		}
		GameObject gameObject = viewRequest.asset as GameObject;
		if ((bool)gameObject)
		{
			environment = Object.Instantiate(gameObject, base.transform);
			environment.transform.position = new Vector3(10000f, 0f, 10000f);
			blockerImage.color = new Color(0f, 0f, 0f, 0.12f);
		}
		yield return null;
		AsyncOperation operation = SceneManager.LoadSceneAsync(scene);
		operation.allowSceneActivation = false;
		float started = Time.realtimeSinceStartup;
		while (operation.progress < 0.9f || Time.realtimeSinceStartup - started < 0.5f)
		{
			float num = Mathf.Clamp01(operation.progress / 0.9f);
			fill.rectTransform.anchorMax = new Vector2(num, 1f);
			status.text = "Loading " + Mathf.RoundToInt(num * 100f) + "%";
			yield return null;
		}
		fill.rectTransform.anchorMax = Vector2.one;
		status.text = "Getting ready…";
		operation.allowSceneActivation = true;
		while (!operation.isDone)
		{
			yield return null;
		}
		yield return null;
		yield return null;
		CompletedTransitions++;
		IsLoading = false;
		Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		Canvas.preWillRenderCanvases -= HideSceneUI;
		foreach (KeyValuePair<Canvas, bool> sceneCanvase in sceneCanvases)
		{
			if ((bool)sceneCanvase.Key)
			{
				sceneCanvase.Key.enabled = sceneCanvase.Value;
			}
		}
		sceneCanvases.Clear();
		if (IsLoading && LastDestination == SceneManager.GetActiveScene().name)
		{
			IsLoading = false;
		}
	}
}

