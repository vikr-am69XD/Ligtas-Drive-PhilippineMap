using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(1100)]
public class DriverMirror : MonoBehaviour
{
	public Camera driverCamera;

	public Renderer mirrorSurface;

	public Transform reflectionPlane;

	[Range(128f, 1024f)]
	public int resolution = 512;

	public float clipOffset = 0.002f;

	public LayerMask reflectionLayers = -1;

	private static readonly HashSet<DriverMirror> mirrors = new HashSet<DriverMirror>();

	private static bool rendering;

	private Camera reflectedCamera;

	private RenderTexture target;

	private MaterialPropertyBlock properties;

	private CameraCullingSettings cullingSettings;

	public RenderTexture ReflectionTexture => target;

	public Camera ReflectionCamera => reflectedCamera;

	public int RenderedFrames { get; private set; }

	public Matrix4x4 LastReflectionMatrix { get; private set; }

	private void OnEnable()
	{
		mirrors.Add(this);
	}

	private void OnDisable()
	{
		mirrors.Remove(this);
		Release();
	}

	private void LateUpdate()
	{
		RenderReflection();
	}

	public void RenderReflection()
	{
		if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || SceneTransition.IsLoading || rendering || !driverCamera || !mirrorSurface || !reflectionPlane || !mirrorSurface.enabled || !mirrorSurface.gameObject.activeInHierarchy)
		{
			return;
		}
		Vector3 normalized = reflectionPlane.forward.normalized;
		Vector3 position = reflectionPlane.position;
		if (Vector3.Dot(normalized, driverCamera.transform.position - position) <= 0f || !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(driverCamera), mirrorSurface.bounds) || !ViewportRect(out var rect))
		{
			return;
		}
		EnsureCamera();
		int num = Mathf.Clamp(Mathf.RoundToInt((float)resolution / (driverCamera.aspect * rect.width / rect.height) / 128f) * 128, 128, 1024);
		if (!target || target.width != resolution || target.height != num)
		{
			if ((bool)target)
			{
				target.Release();
				Object.Destroy(target);
			}
			target = new RenderTexture(resolution, num, 24, RenderTextureFormat.ARGBHalf)
			{
				name = base.name + " Live Reflection",
				hideFlags = HideFlags.DontSave,
				antiAliasing = 1,
				useMipMap = false
			};
			target.Create();
		}
		reflectedCamera.CopyFrom(driverCamera);
		reflectedCamera.enabled = false;
		reflectedCamera.cameraType = CameraType.Reflection;
		reflectedCamera.targetTexture = target;
		reflectedCamera.cullingMask = driverCamera.cullingMask & reflectionLayers.value;
		reflectedCamera.allowMSAA = false;
		reflectedCamera.rect = new Rect(0f, 0f, 1f, 1f);
		if (!cullingSettings)
		{
			cullingSettings = driverCamera.GetComponent<CameraCullingSettings>();
		}
		if ((bool)cullingSettings)
		{
			cullingSettings.ApplyToMirror(reflectedCamera);
		}
		UniversalAdditionalCameraData universalAdditionalCameraData = reflectedCamera.GetUniversalAdditionalCameraData();
		universalAdditionalCameraData.renderType = CameraRenderType.Base;
		universalAdditionalCameraData.renderPostProcessing = false;
		universalAdditionalCameraData.renderShadows = true;
		universalAdditionalCameraData.requiresColorTexture = false;
		universalAdditionalCameraData.requiresDepthTexture = false;
		LastReflectionMatrix = ReflectionMatrix(position, normalized);
		Vector3 position2 = LastReflectionMatrix.MultiplyPoint(driverCamera.transform.position);
		reflectedCamera.transform.SetPositionAndRotation(position2, Quaternion.LookRotation(LastReflectionMatrix.MultiplyVector(driverCamera.transform.forward), LastReflectionMatrix.MultiplyVector(driverCamera.transform.up)));
		reflectedCamera.worldToCameraMatrix = driverCamera.worldToCameraMatrix * LastReflectionMatrix;
		Matrix4x4 identity = Matrix4x4.identity;
		identity.m00 = 1f / rect.width;
		identity.m11 = 1f / rect.height;
		identity.m03 = (0f - (rect.xMin + rect.xMax - 1f)) / rect.width;
		identity.m13 = (0f - (rect.yMin + rect.yMax - 1f)) / rect.height;
		Matrix4x4 projectionMatrix = driverCamera.projectionMatrix;
		Matrix4x4 matrix4x = Matrix4x4.Perspective(driverCamera.fieldOfView, driverCamera.aspect, driverCamera.nearClipPlane, reflectedCamera.farClipPlane);
		projectionMatrix.m22 = matrix4x.m22;
		projectionMatrix.m23 = matrix4x.m23;
		reflectedCamera.projectionMatrix = identity * projectionMatrix;
		Matrix4x4 projectionMatrix2 = reflectedCamera.projectionMatrix;
		Vector3 lhs = reflectedCamera.worldToCameraMatrix.MultiplyPoint(position + normalized * clipOffset);
		Vector3 normalized2 = reflectedCamera.worldToCameraMatrix.MultiplyVector(normalized).normalized;
		reflectedCamera.projectionMatrix = reflectedCamera.CalculateObliqueMatrix(new Vector4(normalized2.x, normalized2.y, normalized2.z, 0f - Vector3.Dot(lhs, normalized2)));
		reflectedCamera.cullingMatrix = projectionMatrix2 * reflectedCamera.worldToCameraMatrix;
		List<KeyValuePair<Renderer, bool>> list = new List<KeyValuePair<Renderer, bool>>();
		bool invertCulling = GL.invertCulling;
		try
		{
			rendering = true;
			foreach (DriverMirror mirror in mirrors)
			{
				if ((bool)mirror && (bool)mirror.mirrorSurface)
				{
					list.Add(new KeyValuePair<Renderer, bool>(mirror.mirrorSurface, mirror.mirrorSurface.forceRenderingOff));
					mirror.mirrorSurface.forceRenderingOff = true;
				}
			}
			GL.invertCulling = !invertCulling;
			UniversalRenderPipeline.SingleCameraRequest data = new UniversalRenderPipeline.SingleCameraRequest
			{
				destination = target
			};
			if (RenderPipeline.SupportsRenderRequest(reflectedCamera, data))
			{
				RenderPipeline.SubmitRenderRequest(reflectedCamera, data);
				RenderedFrames++;
			}
			if (properties == null)
			{
				properties = new MaterialPropertyBlock();
			}
			mirrorSurface.GetPropertyBlock(properties);
			properties.SetTexture("_ReflectionTex", target);
			properties.SetMatrix("_MirrorVP", GL.GetGPUProjectionMatrix(reflectedCamera.projectionMatrix, renderIntoTexture: true) * reflectedCamera.worldToCameraMatrix);
			properties.SetFloat("_MirrorYFlip", SystemInfo.graphicsUVStartsAtTop ? 1f : 0f);
			mirrorSurface.SetPropertyBlock(properties);
		}
		finally
		{
			GL.invertCulling = invertCulling;
			foreach (KeyValuePair<Renderer, bool> item in list)
			{
				if ((bool)item.Key)
				{
					item.Key.forceRenderingOff = item.Value;
				}
			}
			rendering = false;
		}
	}

	private bool ViewportRect(out Rect rect)
	{
		Bounds bounds = mirrorSurface.bounds;
		Vector2 vector = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 vector2 = new Vector2(float.MinValue, float.MinValue);
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((i & 1) != 0) ? 1 : (-1), ((i & 2) != 0) ? 1 : (-1), ((i & 4) != 0) ? 1 : (-1)));
			Vector3 vector3 = driverCamera.WorldToViewportPoint(position);
			if (vector3.z <= driverCamera.nearClipPlane)
			{
				rect = default;
				return false;
			}
			vector = Vector2.Min(vector, vector3);
			vector2 = Vector2.Max(vector2, vector3);
		}
		Vector2 vector4 = (vector2 - vector) * 0.04f;
		vector -= vector4;
		vector2 += vector4;
		rect = Rect.MinMaxRect(vector.x, vector.y, vector2.x, vector2.y);
		if (rect.width > 0.0001f)
		{
			return rect.height > 0.0001f;
		}
		return false;
	}

	private void EnsureCamera()
	{
		if (!reflectedCamera)
		{
			GameObject gameObject = new GameObject(base.name + " Reflection Camera", typeof(Camera), typeof(UniversalAdditionalCameraData))
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			reflectedCamera = gameObject.GetComponent<Camera>();
			reflectedCamera.enabled = false;
		}
	}

	private void Release()
	{
		if ((bool)target)
		{
			target.Release();
			Object.Destroy(target);
			target = null;
		}
		if ((bool)reflectedCamera)
		{
			Object.Destroy(reflectedCamera.gameObject);
			reflectedCamera = null;
		}
	}

	public static Matrix4x4 ReflectionMatrix(Vector3 point, Vector3 normal)
	{
		normal.Normalize();
		float num = 0f - Vector3.Dot(normal, point);
		Matrix4x4 identity = Matrix4x4.identity;
		identity.m00 = 1f - 2f * normal.x * normal.x;
		identity.m01 = -2f * normal.x * normal.y;
		identity.m02 = -2f * normal.x * normal.z;
		identity.m03 = -2f * num * normal.x;
		identity.m10 = -2f * normal.y * normal.x;
		identity.m11 = 1f - 2f * normal.y * normal.y;
		identity.m12 = -2f * normal.y * normal.z;
		identity.m13 = -2f * num * normal.y;
		identity.m20 = -2f * normal.z * normal.x;
		identity.m21 = -2f * normal.z * normal.y;
		identity.m22 = 1f - 2f * normal.z * normal.z;
		identity.m23 = -2f * num * normal.z;
		return identity;
	}
}
