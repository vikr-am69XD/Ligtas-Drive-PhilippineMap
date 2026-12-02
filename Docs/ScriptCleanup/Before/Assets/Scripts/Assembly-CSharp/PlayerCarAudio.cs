using UnityEngine;

[DefaultExecutionOrder(1600)]
public class PlayerCarAudio : MonoBehaviour
{
	public AudioClip idleClip;

	public AudioClip revClip;

	public AudioClip crashClip;

	public AudioClip tireClip;

	public AudioSource idleSource;

	public AudioSource revSource;

	public AudioSource crashSource;

	public AudioSource tireSource;

	private PrometeoCarController car;

	private Rigidbody body;

	private LearningModuleManager learning;

	private float throttle;

	public int CrashSoundsPlayed { get; private set; }

	private void Start()
	{
		car = GetComponent<PrometeoCarController>();
		body = GetComponent<Rigidbody>();
		learning = Object.FindFirstObjectByType<LearningModuleManager>();
		Configure(idleSource, idleClip, loop: true);
		Configure(revSource, revClip, loop: true);
		Configure(crashSource, crashClip, loop: false);
		Configure(tireSource, tireClip, loop: true);
	}

	private static void Configure(AudioSource source, AudioClip clip, bool loop)
	{
		if ((bool)source)
		{
			source.clip = clip;
			source.loop = loop;
			source.playOnAwake = false;
			source.spatialBlend = 0f;
			source.Stop();
			GameSettings.Register(source, 1f);
		}
	}

	private void LateUpdate()
	{
		if ((bool)car && (bool)body)
		{
			bool flag = !learning || learning.EngineStarted;
			bool flag2 = Time.timeScale == 0f;
			float magnitude = body.linearVelocity.magnitude;
			throttle = Mathf.MoveTowards(target: (flag && car.enabled && !flag2 && Input.GetKey(KeyCode.W)) ? 1 : 0, current: throttle, maxDelta: Time.unscaledDeltaTime * 2f);
			float num = Mathf.Clamp01(magnitude / 30f + throttle * 0.35f);
			SetLoop(idleSource, flag && !flag2, 0.28f * (1f - num * 0.7f), 0.9f + num * 0.3f);
			SetLoop(revSource, flag && !flag2, (0.05f + num * 0.3f), 0.65f + num * 0.9f);
			SetLoop(tireSource, flag && !flag2 && (car.isDrifting || (car.isTractionLocked && Mathf.Abs(car.carSpeed) > 12f)), 0.15f, 1f);
		}
	}

	private static void SetLoop(AudioSource source, bool play, float volume, float pitch)
	{
		if ((bool)source && (bool)source.clip)
		{
			// Keep the settings scan in sync with this frame's engine/tire blend.
			GameSettings.Register(source, volume);
			source.pitch = pitch;
			if (play && !source.isPlaying)
			{
				source.Play();
			}
			else if (!play && source.isPlaying)
			{
				source.Stop();
			}
		}
	}

	public void PlayCrash()
	{
		if ((bool)crashSource && (bool)crashClip)
		{
			crashSource.volume = GameSettings.SfxVolume;
			crashSource.PlayOneShot(crashClip, 0.75f);
			CrashSoundsPlayed++;
		}
	}
}
