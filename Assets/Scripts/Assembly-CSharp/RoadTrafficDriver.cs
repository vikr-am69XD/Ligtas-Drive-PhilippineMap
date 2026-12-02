using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(NPCCarController), typeof(Rigidbody))]
public class RoadTrafficDriver : MonoBehaviour
{
	private struct WheelVisual
	{
		public Transform pivot;

		public float radius;
	}

	public Vector3[] path;

	public bool repeatFromStart;

	public float length = 4.5f;

	public float width = 1.8f;

	public float initialDelay;

	public Collider[] roadSurfaces;

	private Rigidbody body;

	private NPCCarController npc;

	private PrometeoCarController car;

	private IntersectionStopPoint[] lights;

	private StopSignZone[] signs;

	private readonly HashSet<StopSignZone> served = new HashSet<StopSignZone>();

	private int index = 1;

	private float speed;

	private float wait;
    private bool pendingSpawn;
    private float boundaryStallTime;
    private Renderer[] pooledRenderers;
    private bool[] renderingStates;
    private Collider[] pooledColliders;
    private bool[] collisionStates;
    public bool WaitingToSpawn => pendingSpawn;

	private float stopTime;

	private StopSignZone activeSign;

	private readonly List<WheelVisual> wheels = new List<WheelVisual>();

	public float SpeedKph => speed * 3.6f;

	public int CompletedTrips { get; private set; }

	public bool WaitingForSignal { get; private set; }

	public bool WaitingAtStopSign { get; private set; }

	public int CompletedStops { get; private set; }

	public bool WaitingForObstacle { get; private set; }

	public bool RoadBoundaryBlocked { get; private set; }

	public void InitializeWheelVisuals()
	{
		if (wheels.Count > 0)
		{
			return;
		}
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			string text = renderer.name.ToLowerInvariant();
			if (text.StartsWith("wheel") || text.Contains("_wheel_"))
			{
				var mesh=renderer.GetComponent<MeshFilter>();
				var local=mesh&&mesh.sharedMesh?mesh.sharedMesh.bounds:renderer.localBounds;
				var world=new Bounds(renderer.transform.TransformPoint(local.center),Vector3.zero);
				for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
					world.Encapsulate(renderer.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3(x,y,z))));
				bool reuse=renderer.transform.parent&&renderer.transform.parent.name==renderer.name+" Traffic Axle";
				Transform transform = reuse?renderer.transform.parent:new GameObject(renderer.name + " Traffic Axle").transform;
				var visualPosition=renderer.transform.position;var visualRotation=renderer.transform.rotation;
				transform.SetPositionAndRotation(world.center, base.transform.rotation);
				if(!reuse)transform.SetParent(renderer.transform.parent, worldPositionStays: true);
				float radius = Mathf.Clamp(world.extents.y, 0.15f, 0.65f);
				renderer.transform.SetParent(transform, worldPositionStays: true);
				if(reuse)renderer.transform.SetPositionAndRotation(visualPosition,visualRotation);
				wheels.Add(new WheelVisual
				{
					pivot = transform,
					radius = radius
				});
			}
		}
	}

	public void SpinWheelVisuals(float metres)
	{
		foreach (WheelVisual wheel in wheels)
		{
			if ((bool)wheel.pivot && wheel.pivot.gameObject.activeInHierarchy)
			{
				wheel.pivot.Rotate(Vector3.right, metres / wheel.radius * 57.29578f, Space.Self);
			}
		}
	}

	private void Start()
	{
		body = GetComponent<Rigidbody>();
		npc = GetComponent<NPCCarController>();
		car = GetComponent<PrometeoCarController>();
		lights = UnityEngine.Object.FindObjectsByType<IntersectionStopPoint>(FindObjectsSortMode.None);
		signs = UnityEngine.Object.FindObjectsByType<StopSignZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        InitializeWheelVisuals();
        pooledRenderers=GetComponentsInChildren<Renderer>(true);
        renderingStates=new bool[pooledRenderers.Length];
        for(int i=0;i<pooledRenderers.Length;i++)renderingStates[i]=pooledRenderers[i].forceRenderingOff;
        pooledColliders=GetComponentsInChildren<Collider>(true);
        collisionStates=new bool[pooledColliders.Length];
        for(int i=0;i<pooledColliders.Length;i++)collisionStates[i]=pooledColliders[i].enabled;
        QueueSpawn(initialDelay);
	}

	private void FixedUpdate()
	{
		if (path == null || path.Length < 2)
		{
			return;
		}
        if(pendingSpawn){
            wait-=Time.fixedDeltaTime;
            if(wait>0)return;
            if(path==null||path.Length<2||!SpawnClear(path[0])){wait=1;return;}
            body.position=path[0];body.rotation=Quaternion.LookRotation(path[1]-path[0]);
            transform.SetPositionAndRotation(body.position,body.rotation);
            index=1;speed=0;served.Clear();activeSign=null;stopTime=0;
            GetComponent<TrafficVehicleAppearance>()?.Randomize();
            SetPooled(false);pendingSpawn=false;return;
        }
		if (wait > 0f)
		{
			wait -= Time.fixedDeltaTime;
			return;
		}
		Vector3 position = body.position;
		Vector3 vector = path[index];
		Vector3 vector2 = vector - position;
		vector2.y = 0f;
		if (vector2.magnitude < 0.25f)
		{
			index++;
			if (index >= path.Length)
			{
				CompletedTrips++;
				index = 1;
				served.Clear();
				if (repeatFromStart)
				{
                    QueueSpawn(UnityEngine.Random.Range(4,8));
                    return;
				}
			}
			vector = path[index];
			vector2 = vector - position;
			vector2.y = 0f;
		}
		Vector3 normalized = vector2.normalized;
		float num = npc.targetSpeedKph / 3.6f;
		float num2 = vector2.magnitude;
		Vector3 vector3 = normalized;
		for (int i = index; i + 1 < path.Length; i++)
		{
			if (!(num2 < 16f))
			{
				break;
			}
			Vector3 to = path[i + 1] - path[i];
			to.y = 0f;
			float num3 = Vector3.Angle(vector3, to);
			if (num3 > 2f)
			{
				float num4 = to.magnitude / (2f * Mathf.Sin(num3 * (MathF.PI / 180f) * 0.5f));
				num = Mathf.Min(num, Mathf.Sqrt(1.5f * num4));
			}
			vector3 = to.normalized;
			num2 += to.magnitude;
		}
		if (index + 1 < path.Length && Vector3.Angle(normalized, path[index + 1] - vector) > 25f && vector2.magnitude < 12f)
		{
			num = Mathf.Min(num, 3.3f);
		}
		float num5 = ((npc.profile == NPCCarController.DrivingProfile.Cautious) ? 6f : ((npc.profile == NPCCarController.DrivingProfile.Normal) ? 4f : 2.5f));
		float num6 = Mathf.Max(3f, (float)car.brakeForce / 80f);
		float num7 = Mathf.Max(25f, speed * speed / (2f * num6) + speed * 1.2f + num5 + length);
		float num8 = RoadTrafficDetection.Clearance(base.transform, position, body.rotation, path, index, length, width, num7);
		WaitingForObstacle = num8 < num7;
		if (WaitingForObstacle)
		{
			num = Mathf.Min(num, Mathf.Min(Mathf.Sqrt(2f * num6 * Mathf.Max(0f, num8 - num5)), Mathf.Max(0f, (num8 - num5) / 1.2f)));
		}
		WaitingForSignal = false;
		WaitingAtStopSign = false;
		IntersectionStopPoint[] array = lights;
		foreach (IntersectionStopPoint intersectionStopPoint in array)
		{
			if (!intersectionStopPoint || !intersectionStopPoint.gameObject.activeInHierarchy || Vector3.Dot(normalized, intersectionStopPoint.transform.forward) < 0.65f)
			{
				continue;
			}
			Vector3 vector4 = intersectionStopPoint.transform.InverseTransformPoint(position);
			BoxCollider component = intersectionStopPoint.GetComponent<BoxCollider>();
			if (Mathf.Abs(vector4.x - component.center.x) > component.size.x * 0.5f + width * 0.4f)
			{
				continue;
			}
			float num9 = intersectionStopPoint.DistanceToStopLine(position) - length * 0.5f;
			if (!(num9 < -0.1f) && !(num9 > 30f + speed * speed / 6f) && intersectionStopPoint.ShouldStop(position, normalized * speed))
			{
				num = Mathf.Min(num, Mathf.Sqrt(6f * Mathf.Max(0f, num9 - 0.6f)));
				if (num9 < 0.8f)
				{
					num = 0f;
				}
				WaitingForSignal = true;
			}
		}
		StopSignZone[] array2 = signs;
		foreach (StopSignZone stopSignZone in array2)
		{
			if (!stopSignZone || !stopSignZone.isActiveAndEnabled || served.Contains(stopSignZone) || Vector3.Dot(normalized,stopSignZone.approachDirection.normalized)<.65f)
			{
				continue;
			}
			BoxCollider component2 = stopSignZone.GetComponent<BoxCollider>();
			if (!component2)
			{
				continue;
			}
			Bounds bounds = WorldBounds(component2);
			Vector3 lhs = stopSignZone.LinePosition - position;
			lhs.y = 0f;
			float num10 = Mathf.Abs(Vector3.Dot(lhs, Vector3.Cross(Vector3.up, normalized)));
			float num11 = Mathf.Abs(normalized.z) * bounds.extents.x + Mathf.Abs(normalized.x) * bounds.extents.z;
			if (num10 > num11 + width * 0.35f)
			{
				continue;
			}
			float num12 = Mathf.Abs(normalized.x) * bounds.extents.x + Mathf.Abs(normalized.z) * bounds.extents.z;
			float num13 = Vector3.Dot(lhs, stopSignZone.approachDirection.normalized) - length * 0.5f;
			if (num13 < -0.5f || num13 > 25f)
			{
				continue;
			}
			num = Mathf.Min(num, Mathf.Sqrt(6f * Mathf.Max(0f, num13 - 0.3f)));
			WaitingAtStopSign = true;
			if (num13 < 0.6f)
			{
				num = 0f;
				if (activeSign != stopSignZone)
				{
					activeSign = stopSignZone;
					stopTime = 0f;
				}
				if (speed < 0.14f)
				{
					stopTime += Time.fixedDeltaTime;
				}
				else
				{
					stopTime = 0f;
				}
				if (stopTime >= Mathf.Max(2f, stopSignZone.requiredStopTime))
				{
					served.Add(stopSignZone);
					CompletedStops++;
					activeSign = null;
				}
			}
		}
		float throttle = FuzzyLogic.GetThrottle(num8, speed / Mathf.Max(num, 0.1f), Vector3.Angle(base.transform.forward, normalized));
		float num14 = Mathf.Max(0.6f, (float)car.accelerationMultiplier * 0.7f);
		speed = Mathf.MoveTowards(speed, num, Time.fixedDeltaTime * ((num < speed) ? Mathf.Max(3f, (float)car.brakeForce / 80f) : (num14 * Mathf.Max(0.25f, throttle))));
		car.carSpeed = SpeedKph;
		float num15 = Mathf.Min(speed * Time.fixedDeltaTime, vector2.magnitude);
		if (WaitingForObstacle)
		{
			num15 = Mathf.Min(num15, Mathf.Max(0f, num8 - 0.3f));
		}
		Vector3 vector5 = Vector3.MoveTowards(position, new Vector3(vector.x, position.y, vector.z), num15);
		if (PedestrianGrounding.TryGround(vector5, out var ground))
		{
			vector5.y = ground.point.y + 0.015f;
		}
		Quaternion quaternion = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(normalized), Time.fixedDeltaTime * (35f + car.steeringSpeed * 60f));
		RoadBoundaryBlocked = false;
		if (!RoadTrafficSurface.Contains(vector5, quaternion, length, width, roadSurfaces))
		{
			speed = 0f;
			car.carSpeed = 0f;
            RoadBoundaryBlocked = true;
            boundaryStallTime+=Time.fixedDeltaTime;
            if(boundaryStallTime>=10f)QueueSpawn(2f);
		}
		else if (!RoadTrafficDetection.CanMove(base.transform, position, body.rotation, vector5, quaternion, length, width))
		{
			speed = 0f;
			car.carSpeed = 0f;
			WaitingForObstacle = true;
		}
		else
		{
            boundaryStallTime=0;
			body.MovePosition(vector5);
			body.MoveRotation(quaternion);
			SpinWheelVisuals(Vector3.Distance(position, vector5));
		}
	}

    private void QueueSpawn(float delay){
        pendingSpawn=true;wait=Mathf.Max(0,delay);speed=0;boundaryStallTime=0;
        if(car)car.carSpeed=0;
        WaitingForObstacle=WaitingForSignal=WaitingAtStopSign=RoadBoundaryBlocked=false;
        SetPooled(true);
    }
    private void SetPooled(bool hidden){
        if(pooledRenderers!=null)for(int i=0;i<pooledRenderers.Length;i++)if(pooledRenderers[i])pooledRenderers[i].forceRenderingOff=hidden||renderingStates[i];
        if(pooledColliders!=null)for(int i=0;i<pooledColliders.Length;i++)if(pooledColliders[i])pooledColliders[i].enabled=!hidden&&collisionStates[i];
    }
    private void OnDisable(){SetPooled(false);}
    private bool SpawnClear(Vector3 p){
        var rotation=Quaternion.LookRotation(path[1]-path[0]);
        return RoadTrafficSurface.Contains(p,rotation,length,width,roadSurfaces)&&RoadTrafficDetection.CanMove(transform,p,rotation,p,rotation,length,width);
    }

	private static Bounds WorldBounds(BoxCollider box)
	{
		Bounds result = new Bounds(box.transform.TransformPoint(box.center), Vector3.zero);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					result.Encapsulate(box.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3(i, j, k))));
				}
			}
		}
		return result;
	}
}
