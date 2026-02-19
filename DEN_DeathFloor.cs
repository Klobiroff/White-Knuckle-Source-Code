using System;
using System.Collections;
using System.Collections.Generic;
using Drawing;
using UnityEngine;

public class DEN_DeathFloor : GameEntity
{
	[Serializable]
	public class SaveData
	{
		public float relativeHeight;

		public bool active;

		public float speed;

		public float speedMult;
	}

	[Serializable]
	public class DistanceAudio
	{
		public string name = "spooky sound";

		public AudioClip clip;

		public float maxDistance = 10f;

		public AnimationCurve volumeCurve;

		public float volume = 1f;

		public float spatialBlend = 1f;

		public bool lerpVolume;

		public float lerpRate = 1f;

		[HideInInspector]
		public AudioSource audioSource;
	}

	private ENT_Player player;

	public bool usePlayerStartHeight = true;

	public float playerStartHeight = 16f;

	public float speed = 1f;

	public float maxSpeed = 2f;

	public float speedIncreaseRate = 0.001f;

	private float speedIncreaseRateMultiplier = 1f;

	public float rubberbandMult = 1f;

	public float playerEaseHeight = 150f;

	public AnimationCurve playerEaseCurve;

	private float playerDistance;

	public MeshRenderer deathFloorRenderer;

	public float offsetScale = 10f;

	private float speedMult = 1f;

	private float speedMultFrame = 1f;

	public float roarShake = 0.06f;

	public List<DistanceAudio> audiosets;

	public UT_AudioClipHandler clipHandler;

	public float globalVolume = 1f;

	private float currentVolume;

	private float volumeTarget = 1f;

	public float maxDistanceMultiplier = 1f;

	private AudioSource[] localAuds;

	private bool killedPlayer;

	private bool active = true;

	private bool canKill = true;

	private bool hasStarted;

	public static DEN_DeathFloor instance;

	public Texture2D corruptionTexture;

	public bool setCorruptionHeight = true;

	public float closeScreenShake;

	public float closeShakeDistance = 10f;

	public AnimationCurve closeShakeCurve;

	private float resetTime;

	public override void Start()
	{
		base.transform.parent = null;
		if (!usePlayerStartHeight)
		{
			hasStarted = true;
		}
		if (instance != null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		volumeTarget = 1f;
		instance = this;
		clipHandler = GetComponent<UT_AudioClipHandler>();
		localAuds = GetComponentsInChildren<AudioSource>();
		player = ENT_Player.playerObject;
		for (int i = 0; i < audiosets.Count; i++)
		{
			DistanceAudio distanceAudio = audiosets[i];
			distanceAudio.audioSource = base.gameObject.AddComponent<AudioSource>();
			distanceAudio.audioSource.volume = 0f;
			distanceAudio.audioSource.Stop();
			distanceAudio.audioSource.clip = audiosets[i].clip;
			distanceAudio.audioSource.loop = true;
			distanceAudio.audioSource.outputAudioMixerGroup = SettingsManager.instance.effectMixer.outputAudioMixerGroup;
		}
		playerDistance = float.PositiveInfinity;
		CommandConsole.AddCommand("deathgoo-stop", DeathGooToggle);
		CommandConsole.AddCommand("deathgoo-cankill", SetCanKill);
		CommandConsole.AddCommand("deathgoo-speed", SetSpeed);
		CommandConsole.AddCommand("deathgoo-height", SetHeight);
		Shader.SetGlobalTexture("_CORRUPTTEXTURE", corruptionTexture);
		if (CL_GameManager.IsHardmode())
		{
			speed *= 2f;
		}
		base.Start();
	}

	private new void Update()
	{
		DistanceSounds();
		if (player == null)
		{
			player = ENT_Player.playerObject;
			return;
		}
		playerDistance = Mathf.Abs(base.transform.position.y - player.transform.position.y);
		if (resetTime > 0f)
		{
			resetTime -= Time.deltaTime;
			return;
		}
		currentVolume = Mathf.Lerp(currentVolume, volumeTarget, Time.deltaTime);
		if (setCorruptionHeight)
		{
			FXManager.fxMan.corruptionHeight = base.transform.position.y;
		}
		if (!active || CL_GameManager.gMan.isPaused)
		{
			return;
		}
		if (canKill && player.transform.position.y < base.transform.position.y - 1f)
		{
			CL_GameManager.gMan.localPlayer.Kill(objectType);
			killedPlayer = true;
		}
		if (speedMult <= 0.01f)
		{
			return;
		}
		_ = Vector3.up;
		Vector3 position = base.transform.position;
		if (!hasStarted && CL_GameManager.gMan.GetPlayerCorrectedHeight() > playerStartHeight)
		{
			hasStarted = true;
			clipHandler.PlaySound("goo:roar");
			CL_CameraControl.Shake(roarShake);
		}
		if (playerDistance < closeShakeDistance)
		{
			CL_CameraControl.Shake(closeScreenShake * (1f - playerDistance / closeShakeDistance) * Time.deltaTime);
		}
		float num = 1f;
		float num2 = 1f;
		if (CL_GameManager.gamemode != null)
		{
			num = CL_GameManager.gamemode.gooSpeedIncreaseMult;
			num2 = CL_GameManager.gamemode.gooSpeedMult;
		}
		if (CL_GameManager.IsHardmode())
		{
			num2 *= 2f;
		}
		float num3 = speedMult * num2 * speedMultFrame;
		if (WorldLoader.initialized && WorldLoader.isLoaded && WorldLoader.instance.GetCurrentLevel() != null)
		{
			num3 *= WorldLoader.instance.GetCurrentLevel().level.massSpeedMult;
			if (WorldLoader.instance.GetCurrentLevel().level.subRegion != null)
			{
				num3 *= WorldLoader.instance.GetCurrentLevel().level.subRegion.massSpeedMult;
			}
		}
		float num4 = Mathf.Max(speed * (playerDistance * 0.07f * rubberbandMult), speed) * num3;
		if (playerDistance > 300f)
		{
			num4 *= 4f;
		}
		if (hasStarted)
		{
			position.x = player.transform.position.x;
			position.z = player.transform.position.z;
			position.y += Time.deltaTime * num4;
		}
		base.transform.position = position;
		float num5 = 1f;
		if (CL_GameManager.gMan.GetPlayerCorrectedHeight() > playerEaseHeight)
		{
			float num6 = maxSpeed;
			float num7 = 1f;
			if (CL_GameManager.GetBaseGamemode().HasTag("endless"))
			{
				if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 10000f)
				{
					num6 = maxSpeed * 100f;
					num7 = 5f;
				}
				else if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 5000f)
				{
					num6 = (maxSpeed *= 1.5f);
					num7 = 1.3f;
				}
			}
			if (speed < num6)
			{
				if (num3 < 0.5f)
				{
					num5 *= num3;
				}
				speed += Time.deltaTime * speedIncreaseRate * speedIncreaseRateMultiplier * num * num5 * num7;
			}
		}
		if (CL_UIManager.debug)
		{
			CL_DebugView.draw.Label2D(base.transform.position, $"Speed Mult: {num3} - {speedMult} {num2} {speedMultFrame} || Adjust: {num5} \n Natural Speed: {speed}\nCurrent Speed: {num4}\nDistance: {playerDistance}", 8f, LabelAlignment.Center, Color.red);
		}
		deathFloorRenderer.material.SetTextureOffset("_MainTex", new Vector2(position.z, position.x) / offsetScale);
	}

	private void LateUpdate()
	{
		speedMultFrame = 1f;
	}

	private void DistanceSounds()
	{
		for (int i = 0; i < audiosets.Count; i++)
		{
			DistanceAudio distanceAudio = audiosets[i];
			float num = distanceAudio.maxDistance * maxDistanceMultiplier;
			if (playerDistance > num * 2f)
			{
				distanceAudio.audioSource.volume = 0f;
				distanceAudio.audioSource.Stop();
				continue;
			}
			if (ENT_Player.playerObject.IsDead())
			{
				distanceAudio.audioSource.volume = Mathf.Lerp(distanceAudio.audioSource.volume, 0f, Time.deltaTime * 8f);
				continue;
			}
			distanceAudio.audioSource.spatialBlend = distanceAudio.spatialBlend;
			if (!distanceAudio.audioSource.isPlaying)
			{
				distanceAudio.audioSource.Play();
			}
			float time = playerDistance / num;
			float num2 = distanceAudio.volumeCurve.Evaluate(time) * distanceAudio.volume;
			if (distanceAudio.lerpVolume)
			{
				distanceAudio.audioSource.volume = Mathf.Lerp(distanceAudio.audioSource.volume, num2 * currentVolume * globalVolume, Time.deltaTime * distanceAudio.lerpRate);
			}
			else
			{
				distanceAudio.audioSource.volume = num2 * currentVolume * globalVolume;
			}
		}
	}

	public void DeathGooToggle(string[] args)
	{
		if (args.Length == 0)
		{
			active = !active;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false).");
				return;
			}
			active = Convert.ToBoolean(args[0]);
		}
		CommandConsole.Log("Death Goo Activity set to " + active);
	}

	public void SetHeight(string[] args)
	{
		if (args.Length == 0)
		{
			base.transform.position = player.transform.position - Vector3.up * 10f;
			CommandConsole.Log("Relative Goo Height set to -10");
		}
		else
		{
			base.transform.position = player.transform.position + Vector3.up * float.Parse(args[0]);
			CommandConsole.Log("Relative Goo Height set to " + args[0]);
		}
	}

	public void SetHeight(float h)
	{
		Vector3 position = player.transform.position;
		position.y = h;
		base.transform.position = position;
		FXManager.fxMan.corruptionHeight = base.transform.position.y;
	}

	public void MoveToHeightOfTransform(Transform t)
	{
		StartCoroutine(MoveToHeightSequence(t.position.y));
	}

	public void RaiseOverTime(float amount)
	{
		StartCoroutine(RaiseOverTimeRoutine(amount));
	}

	private IEnumerator RaiseOverTimeRoutine(float amount)
	{
		float time = 1f;
		while (time > 0f)
		{
			time -= Time.deltaTime;
			base.transform.position += Vector3.up * Time.deltaTime * amount;
			yield return null;
		}
	}

	private IEnumerator MoveToHeightSequence(float h)
	{
		while (Mathf.Abs(base.transform.position.y - h) > 0.1f)
		{
			base.transform.position = Vector3.Lerp(base.transform.position, new Vector3(base.transform.position.x, h, base.transform.position.z), Time.deltaTime * 1f);
			yield return null;
		}
	}

	public void SetHeightRelativeToTransform(float h, Transform t)
	{
		Vector3 position = t.position;
		position.y = t.position.y + h;
		base.transform.position = position;
	}

	public void AdjustSpeed(float amount)
	{
		speed = Mathf.Max(speed + amount, 0f);
	}

	public void SetSpeedIncreaseMultiplier(float amount)
	{
		speedIncreaseRateMultiplier = amount;
	}

	public void SetSpeed(string[] args)
	{
		if (args.Length == 0)
		{
			speed = 0f;
			CommandConsole.Log("Goo Speed set to 0");
		}
		else
		{
			SetSpeed(float.Parse(args[0]));
			CommandConsole.Log("Goo Speed set to " + args[0]);
		}
	}

	public void SetSpeed(float s)
	{
		speed = s;
	}

	public void SetCanKill(string[] args)
	{
		if (args.Length == 0)
		{
			canKill = !canKill;
			CommandConsole.Log("Goo Kill set to " + canKill);
		}
		else
		{
			canKill = Convert.ToBoolean(args[0]);
			CommandConsole.Log("Goo Kill set to " + canKill);
		}
	}

	public override void DrawGizmos()
	{
		if (!GizmoContext.InSelection(this))
		{
			return;
		}
		foreach (DistanceAudio audioset in audiosets)
		{
			if (audioset != null)
			{
				Draw.Cross(base.transform.position + Vector3.up * audioset.maxDistance * maxDistanceMultiplier, Color.white);
				Draw.Label2D(base.transform.position + Vector3.up * audioset.maxDistance * maxDistanceMultiplier + Vector3.up * 0.1f, audioset.name, Color.white);
			}
		}
	}

	public void SetUpdateSpeedMultiplier(float s)
	{
		speedMultFrame *= s;
	}

	public void SetSpeedMultiplier(float s)
	{
		speedMult = s;
	}

	public void SetTargetVolume(float v)
	{
		volumeTarget = v;
	}

	public void SetActive(bool b)
	{
		active = b;
	}

	public SaveData GetSaveData()
	{
		return new SaveData
		{
			relativeHeight = base.transform.position.y - ENT_Player.playerObject.transform.position.y,
			speed = speed,
			speedMult = speedMult,
			active = active
		};
	}

	public void LoadDataFromSave(SaveData gooData)
	{
		base.transform.position = ENT_Player.playerObject.transform.position + Vector3.up * gooData.relativeHeight;
		speed = gooData.speed;
		speedMult = gooData.speedMult;
		active = gooData.active;
	}

	public float GetCurrentSpeed()
	{
		return speed;
	}

	public float GetCurrentSpeedMult()
	{
		return speedMult * speedMultFrame;
	}

	public bool IsActive()
	{
		return active;
	}

	public override void OffsetEntity(float amount)
	{
		base.OffsetEntity(amount);
		StartCoroutine(WaitToHarm());
		if (setCorruptionHeight)
		{
			FXManager.fxMan.corruptionHeight = -10000f;
		}
		IEnumerator WaitToHarm()
		{
			bool wasActive = active;
			active = false;
			yield return new WaitForSeconds(1f);
			active = wasActive;
		}
	}
}
