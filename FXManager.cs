using System;
using System.Collections;
using System.Collections.Generic;
using DarkMachine.Collections;
using UnityEngine;

[ExecuteInEditMode]
public class FXManager : MonoBehaviour
{
	[Serializable]
	public class ParticleAsset
	{
		public string id;

		public ParticleSystem particleAsset;

		private ParticleSystem particleSystem;

		public void PlayParticle(Vector3 pos, int amount)
		{
			if (particleSystem == null)
			{
				particleSystem = UnityEngine.Object.Instantiate(particleAsset, fxParticleParent);
			}
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				applyShapeToPosition = true,
				position = pos
			};
			particleSystem.Emit(emitParams, amount);
		}
	}

	[Serializable]
	public class AnimatedTexture
	{
		public enum AnimatedTextureType
		{
			main,
			emission,
			custom
		}

		public enum AnimatedTextureOrder
		{
			forward,
			random
		}

		public string id;

		public AnimatedTextureType type;

		public AnimatedTextureOrder order;

		public string customTextureName;

		public Material material;

		public List<Texture2D> textures;

		public float speed = 1f;

		public bool useRandomVariation;

		public float randomVariationAmount = 0.3f;

		private float countdown;

		private int currentFrame;

		public void Update()
		{
			if (material == null)
			{
				return;
			}
			if (countdown <= 0f)
			{
				countdown = speed;
				if (useRandomVariation)
				{
					countdown += (UnityEngine.Random.value - 0.5f) * randomVariationAmount * 2f;
				}
				if (order == AnimatedTextureOrder.forward)
				{
					currentFrame++;
					if (currentFrame >= textures.Count)
					{
						currentFrame = 0;
					}
				}
				else
				{
					currentFrame = UnityEngine.Random.Range(0, textures.Count);
				}
				if (type == AnimatedTextureType.main)
				{
					material.SetTexture("_MainTex", textures[currentFrame]);
				}
				else if (type == AnimatedTextureType.emission)
				{
					material.SetTexture("_Emission", textures[currentFrame]);
				}
				else
				{
					material.SetTexture(customTextureName, textures[currentFrame]);
				}
			}
			countdown -= Time.deltaTime;
		}
	}

	[Serializable]
	public class FXData
	{
		public bool affectGeneral = true;

		[Header("Vertex Jitter")]
		public int roundVerts = 160;

		[Space]
		[Header("Dither")]
		public float ditherLevels = 32f;

		public int ditherMinimum = 4;

		[Space]
		[Header("Lighting")]
		public float worldLightDistance = 30f;

		[Space]
		[Header("Wiggle")]
		public Vector3 worldWiggle;

		public Vector4 worldWarp;

		public bool affectLighting = true;

		public float worldBright;

		public float entityBright;

		public Color brightCol = Color.white;

		public float lightmapMult;

		public bool affectFog = true;

		[Range(0f, 1f)]
		public float fogMultiplier;

		[Range(1f, 32f)]
		public int fogDitherLevels = 4;

		[Range(0f, 1f)]
		public float fogDitherAmount = 0.3f;

		public Color fog;

		public float fogTwoToneBlend;

		public float fogTwoToneDist = 1f;

		public float fogTwoToneOffset;

		public Color fogTop;

		public bool affectColor = true;

		public Color minCol;

		public Color worldTint = Color.white;

		public float gamma;

		public float offset;

		[Space]
		public bool affectHSV = true;

		public Vector3 hsv = new Vector3(0f, 1f, 1f);

		[Space]
		public bool affectNoise = true;

		public Vector2 noise = Vector2.zero;

		[Space]
		public bool affectScreenWarp = true;

		public Vector4 screenWarp;

		public bool affectDust;

		public float dustMult = 1f;

		public Color dustColor = Color.grey;

		public Vector3 dustWind = Vector3.zero;

		public float dustNoise = 1f;
	}

	public class FXZoneStore
	{
		public float blend;

		public byte priority;

		public FXData data;
	}

	public static Transform fxParticleParent;

	public List<ParticleAsset> particleAssets;

	private Dictionary<string, ParticleAsset> particleDict;

	public static FXManager fxMan;

	private CL_GameManager gMan;

	public FXData defaultLook;

	private static FXZoneStore regionFX;

	public static FXData defaultData;

	public static FXData fxData;

	public static PriorityQueue<FXZoneStore, byte> fxZones = new PriorityQueue<FXZoneStore, byte>();

	public static Action<Camera> OnPreRenderFX;

	private static List<Material> handholdMaterials;

	private static Dictionary<string, Material> handholdMaterialDict;

	private static Dictionary<string, Material> handholdOriginalMaterialDict;

	private static Texture2D whiteTex;

	public static bool showFog = true;

	public static bool fullBright = false;

	public Texture2D corruptionTexture;

	public float corruptionHeight;

	public Texture2D ditherTexture;

	private List<CL_Lamp> lights = new List<CL_Lamp>();

	private HashSet<CL_Lamp> lightHash = new HashSet<CL_Lamp>();

	private Vector4[] lampInfo = new Vector4[32];

	private Vector4[] lampColor = new Vector4[32];

	private Vector4[] lampDirections = new Vector4[32];

	private Vector4[] lampEffects = new Vector4[32];

	public List<AnimatedTexture> animatedTextures = new List<AnimatedTexture>();

	public static void PlayParticle(string id, Vector3 pos, int amount)
	{
		if (fxMan.particleDict.ContainsKey(id))
		{
			fxMan.particleDict[id].PlayParticle(pos, amount);
		}
	}

	public void SetMapVars(Color fC, Color sC, Color fmC, Texture2D mG, Color sT, Color sB, float fH, float fF, Color wT, Color cT)
	{
		Shader.SetGlobalVectorArray("_LIGHT", lampInfo);
		Shader.SetGlobalVectorArray("_LIGHTCOL", lampColor);
		defaultData.worldTint = wT;
	}

	private void Awake()
	{
		gMan = CL_GameManager.gMan;
		OnPreRenderFX = null;
		regionFX = new FXZoneStore();
		regionFX.data = new FXData();
		corruptionHeight = -50000f;
		fxMan = this;
		defaultData = defaultLook;
		fxData = new FXData();
		fxData = defaultData;
		if (lights == null)
		{
			lights = new List<CL_Lamp>();
		}
		else if (Application.isPlaying)
		{
			lights.Clear();
		}
		FXRender();
		FXLights(Camera.main);
		StopAllCoroutines();
		StartCoroutine(QuickSortLoop());
		fullBright = false;
		showFog = true;
		if (Application.isPlaying)
		{
			CommandConsole.AddCommand("fullbright", Fullbright);
		}
		particleDict = new Dictionary<string, ParticleAsset>();
		foreach (ParticleAsset particleAsset in particleAssets)
		{
			particleDict.Add(particleAsset.id, particleAsset);
		}
	}

	private void Update()
	{
		if (regionFX == null)
		{
			regionFX = new FXZoneStore();
			regionFX.data = new FXData();
		}
		if (WorldLoader.instance != null && WorldLoader.instance.GetCurrentLevel() != null && WorldLoader.instance.GetCurrentLevel().level != null && WorldLoader.instance.GetCurrentLevel().level.region != null)
		{
			if (WorldLoader.instance.GetCurrentLevel().level.region.useCustomFXSettings)
			{
				regionFX.data = BlendFXData(regionFX.data, WorldLoader.instance.GetCurrentLevel().level.region.fxData, Time.deltaTime);
			}
		}
		else
		{
			regionFX.data = BlendFXData(regionFX.data, defaultData, Time.deltaTime);
		}
		regionFX.blend = 1f;
		regionFX.priority = 0;
	}

	private void OnRenderObject()
	{
		if (Application.isPlaying)
		{
			FXLights(Camera.main);
		}
	}

	public static void CameraFX(Camera camera)
	{
		if (fxMan != null)
		{
			defaultData = fxMan.defaultLook;
		}
		fxZones.Enqueue(regionFX, regionFX.priority);
		if (OnPreRenderFX != null)
		{
			OnPreRenderFX(camera);
		}
		FXData d = new FXData();
		while (fxZones.Count > 0)
		{
			FXZoneStore fXZoneStore = fxZones.Dequeue();
			d = BlendFXData(d, fXZoneStore.data, fXZoneStore.blend);
		}
		fxData = d;
		FXRender();
	}

	[ExecuteAlways]
	private void LateUpdate()
	{
		defaultData = defaultLook;
		Shader.SetGlobalFloat("_UNSCALEDTIME", Time.unscaledTime);
		foreach (AnimatedTexture animatedTexture in animatedTextures)
		{
			animatedTexture.Update();
		}
	}

	private void FXLights(Camera camera)
	{
		int num = 32;
		CL_Lamp[] array = new CL_Lamp[num];
		int num2 = 0;
		foreach (CL_Lamp light in lights)
		{
			if (num2 >= num - 1)
			{
				break;
			}
			if (light == null)
			{
				lights.Remove(light);
			}
			if (light.lampActive && light.enabled && light.gameObject.activeInHierarchy && Application.isPlaying && Vector3.Distance(camera.transform.position, light.transform.position) < defaultLook.worldLightDistance)
			{
				array[num2] = light;
				num2++;
			}
		}
		for (int i = 0; i < num; i++)
		{
			if (array.Length > i && array[i] != null)
			{
				CL_Lamp cL_Lamp = array[i];
				if (cL_Lamp.lampActive && cL_Lamp.gameObject.activeInHierarchy && cL_Lamp.enabled)
				{
					lampInfo[i].x = cL_Lamp.transform.position.x;
					lampInfo[i].y = cL_Lamp.transform.position.y;
					lampInfo[i].z = cL_Lamp.transform.position.z;
					lampInfo[i].w = cL_Lamp.curRange;
					lampColor[i] = cL_Lamp.color;
					lampColor[i].w = cL_Lamp.GetCurrentIntensity() * cL_Lamp.GetFade();
					Vector3 forward = cL_Lamp.transform.forward;
					lampDirections[i].x = forward.x;
					lampDirections[i].y = forward.y;
					lampDirections[i].z = forward.z;
					lampDirections[i].w = cL_Lamp.angle;
					lampEffects[i].x = cL_Lamp.bypassLightmap;
					lampEffects[i].y = cL_Lamp.attentuation;
					lampEffects[i].z = cL_Lamp.emissiveMult;
					lampEffects[i].w = 0f;
				}
				else
				{
					lampInfo[i] = new Vector4(0f, 0f, 0f, 0f);
					lampColor[i] = new Vector4(0f, 0f, 0f, 0f);
					lampDirections[i] = new Vector4(0f, 0f, 0f, 0f);
					lampEffects[i] = new Vector4(0f, 0f, 0f, 0f);
				}
			}
			else
			{
				lampInfo[i] = new Vector4(0f, 0f, 0f, 0f);
				lampColor[i] = new Vector4(0f, 0f, 0f, 0f);
				lampDirections[i] = new Vector4(0f, 0f, 0f, 0f);
				lampEffects[i] = new Vector4(0f, 0f, 0f, 0f);
			}
		}
		Shader.SetGlobalVectorArray("_LIGHT", lampInfo);
		Shader.SetGlobalVectorArray("_LIGHTCOL", lampColor);
		Shader.SetGlobalVectorArray("_LIGHTDIR", lampDirections);
		Shader.SetGlobalVectorArray("_LIGHTFX", lampEffects);
	}

	public static void FXRender()
	{
		if (fxData == null)
		{
			fxData = new FXData();
			return;
		}
		Shader.SetGlobalInt("_ROUND", fxData.roundVerts);
		Shader.SetGlobalInt("_DITHERLEVELS", Mathf.RoundToInt(fxData.ditherLevels));
		Shader.SetGlobalFloat("_FOGDITHERAMOUNT", fxData.fogDitherAmount);
		Shader.SetGlobalInt("_FOGDITHERLEVELS", fxData.fogDitherLevels);
		Shader.SetGlobalFloat("_LIGHTMAPMULT", fxData.lightmapMult);
		if (fxMan != null)
		{
			Shader.SetGlobalFloat("_CORRUPTHEIGHT", fxMan.corruptionHeight);
			Shader.SetGlobalTexture("_DITHERTEXTURE", fxMan.ditherTexture);
		}
		Shader.SetGlobalVector("_WORLDWIGGLE", fxData.worldWiggle);
		Shader.SetGlobalVector("_WORLDWARP", fxData.worldWarp);
		Vector4 value = new Vector4(fxData.fog.r, fxData.fog.g, fxData.fog.b, fxData.fogMultiplier);
		if (showFog)
		{
			Shader.SetGlobalVector("_FOG", value);
			Shader.SetGlobalFloat("_FOGMULT", fxData.fogMultiplier);
			Shader.SetGlobalFloat("_FOGTONEDIST", fxData.fogTwoToneDist);
			Shader.SetGlobalFloat("_FOGTONEOFFSET", fxData.fogTwoToneOffset);
			Shader.SetGlobalColor("_FOGCOLORTOP", Color.Lerp(fxData.fog, fxData.fogTop, fxData.fogTwoToneBlend));
			Shader.SetGlobalColor("_FOGCOLORBOTTOM", fxData.fog);
		}
		else
		{
			Shader.SetGlobalVector("_FOG", Vector4.zero);
			Shader.SetGlobalFloat("_FOGMULT", 0f);
		}
		if (fullBright)
		{
			Shader.SetGlobalFloat("_WORLDBRIGHT", 2f);
			Shader.SetGlobalFloat("_ENTITYBRIGHT", 1f);
			Shader.SetGlobalInt("_DITHERMINIMUM", 100);
			Shader.SetGlobalFloat("_FULLBRIGHT", 1f);
		}
		else
		{
			Shader.SetGlobalFloat("_WORLDBRIGHT", fxData.worldBright);
			Shader.SetGlobalFloat("_ENTITYBRIGHT", fxData.entityBright);
			Shader.SetGlobalInt("_DITHERMINIMUM", fxData.ditherMinimum);
			Shader.SetGlobalFloat("_FULLBRIGHT", 0f);
		}
		Shader.SetGlobalVector("_BRIGHTCOL", fxData.brightCol);
		Shader.SetGlobalVector("_HSV", fxData.hsv);
		Shader.SetGlobalVector("_NOISE", fxData.noise);
		Shader.SetGlobalVector("_SCREENWARP", fxData.screenWarp);
		Shader.SetGlobalFloat("_OFFSET", fxData.offset);
		Shader.SetGlobalVector("_WORLDMIN", fxData.minCol);
		Shader.SetGlobalVector("_WORLDTINT", fxData.worldTint);
		if (Application.isPlaying)
		{
			if (SettingsManager.settings != null)
			{
				Shader.SetGlobalFloat("_GAMMA", (float)SettingsManager.settings.brightness + fxData.gamma);
			}
		}
		else
		{
			Shader.SetGlobalFloat("_GAMMA", 1f + fxData.gamma);
		}
		FX_PlayerDust.SetDustAmount(fxData.dustMult);
		FX_PlayerDust.SetDustColor(fxData.dustColor);
		FX_PlayerDust.SetDustWind(fxData.dustWind, fxData.dustNoise);
	}

	public void UpdateLamp(CL_Lamp z)
	{
		if (!lightHash.Contains(z))
		{
			AddLamp(z);
		}
	}

	public void AddLamp(CL_Lamp z)
	{
		if (!lights.Contains(z))
		{
			lights.Add(z);
			lightHash.Add(z);
		}
	}

	public void DeleteLamp(CL_Lamp z)
	{
		if (lights.Contains(z))
		{
			lights.Remove(z);
			lightHash.Remove(z);
		}
	}

	public void MoveLampToFrontOfQueue(CL_Lamp z)
	{
		if (lights.Contains(z) && lights.IndexOf(z) != 0)
		{
			lights.Remove(z);
			lights.Insert(0, z);
		}
	}

	private int partition(List<CL_Lamp> arr, int low, int high)
	{
		if (high >= arr.Count)
		{
			return high;
		}
		CL_Lamp cL_Lamp = arr[high];
		int num = low - 1;
		for (int i = low; i < high; i++)
		{
			if (Application.isPlaying && gMan != null && gMan.PlayerDistance(arr[i].transform.position) < gMan.PlayerDistance(cL_Lamp.transform.position))
			{
				num++;
				CL_Lamp value = arr[num];
				arr[num] = arr[i];
				arr[i] = value;
			}
		}
		CL_Lamp value2 = arr[num + 1];
		arr[num + 1] = arr[high];
		arr[high] = value2;
		return num + 1;
	}

	private IEnumerator QuickSortLoop()
	{
		while (true)
		{
			if (lights.Count > 1000)
			{
				yield return new WaitForEndOfFrame();
			}
			else
			{
				yield return QuickSortByDistance(lights, 0, lights.Count - 1);
			}
		}
	}

	private IEnumerator QuickSortByDistance(List<CL_Lamp> arr, int low, int high)
	{
		if (low < high)
		{
			int pi = partition(arr, low, high);
			yield return new WaitForEndOfFrame();
			yield return QuickSortByDistance(arr, low, pi - 1);
			yield return QuickSortByDistance(arr, pi + 1, high);
		}
	}

	public static FXData BlendFXData(FXData d1, FXData d2, float blend)
	{
		if (d1 == null || d2 == null)
		{
			return null;
		}
		FXData fXData = new FXData();
		if (d2.affectGeneral)
		{
			fXData.ditherLevels = Mathf.Lerp(d1.ditherLevels, d2.ditherLevels, blend);
			fXData.ditherMinimum = (int)Mathf.Lerp(d1.ditherMinimum, d2.ditherMinimum, blend);
			fXData.roundVerts = (int)Mathf.Lerp(d1.roundVerts, d2.roundVerts, blend);
			fXData.worldWiggle = Vector3.Lerp(d1.worldWiggle, d2.worldWiggle, blend);
			fXData.worldWarp = Vector4.Lerp(d1.worldWarp, d2.worldWarp, blend);
			fXData.affectGeneral = true;
		}
		else if (d1.affectGeneral)
		{
			fXData.ditherLevels = d1.ditherLevels;
			fXData.ditherMinimum = d1.ditherMinimum;
			fXData.roundVerts = d1.roundVerts;
			fXData.worldWiggle = d1.worldWiggle;
			fXData.worldWarp = d1.worldWarp;
			fXData.affectGeneral = true;
		}
		if (d2.affectLighting)
		{
			fXData.worldBright = Mathf.Lerp(d1.worldBright, d2.worldBright, blend);
			fXData.brightCol = Color.Lerp(d1.brightCol, d2.brightCol, blend);
			fXData.entityBright = Mathf.Lerp(d1.entityBright, d2.entityBright, blend);
			fXData.lightmapMult = Mathf.Lerp(d1.lightmapMult, d2.lightmapMult, blend);
			fXData.affectLighting = true;
		}
		else if (d1.affectLighting)
		{
			fXData.worldBright = d1.worldBright;
			fXData.brightCol = d1.brightCol;
			fXData.entityBright = d1.entityBright;
			fXData.lightmapMult = d1.lightmapMult;
			fXData.affectLighting = true;
		}
		if (d2.affectColor)
		{
			fXData.minCol = Color.Lerp(d1.minCol, d2.minCol, blend);
			fXData.worldTint = Color.Lerp(d1.worldTint, d2.worldTint, blend);
			fXData.gamma = Mathf.Lerp(d1.gamma, d2.gamma, blend);
			fXData.offset = Mathf.Lerp(d1.offset, d2.offset, blend);
			fXData.affectColor = true;
		}
		else if (d1.affectColor)
		{
			fXData.minCol = d1.minCol;
			fXData.worldTint = d1.worldTint;
			fXData.gamma = d1.gamma;
			fXData.offset = d1.offset;
			fXData.affectColor = true;
		}
		if (d2.affectFog)
		{
			fXData.fog = Color.Lerp(d1.fog, d2.fog, blend);
			fXData.fogTop = Color.Lerp(d1.fogTop, d2.fogTop, blend);
			fXData.fogTwoToneBlend = Mathf.Lerp(d1.fogTwoToneBlend, d2.fogTwoToneBlend, blend);
			fXData.fogTwoToneDist = Mathf.Lerp(d1.fogTwoToneDist, d2.fogTwoToneDist, blend);
			fXData.fogTwoToneOffset = Mathf.Lerp(d1.fogTwoToneOffset, d2.fogTwoToneOffset, blend);
			fXData.fogMultiplier = Mathf.Lerp(d1.fogMultiplier, d2.fogMultiplier, blend);
			fXData.fogDitherAmount = Mathf.Lerp(d1.fogDitherAmount, d2.fogDitherAmount, blend);
			fXData.fogDitherLevels = (int)Mathf.Lerp(d1.fogDitherLevels, d2.fogDitherLevels, blend);
			fXData.affectFog = true;
		}
		else if (d1.affectFog)
		{
			fXData.fog = d1.fog;
			fXData.fogTop = d1.fogTop;
			fXData.fogTwoToneBlend = d1.fogTwoToneBlend;
			fXData.fogTwoToneDist = d1.fogTwoToneDist;
			fXData.fogTwoToneOffset = d1.fogTwoToneOffset;
			fXData.fogMultiplier = d1.fogMultiplier;
			fXData.fogDitherAmount = d1.fogDitherAmount;
			fXData.fogDitherLevels = d1.fogDitherLevels;
			fXData.affectFog = true;
		}
		if (d2.affectHSV)
		{
			fXData.hsv = Vector3.Lerp(d1.hsv, d2.hsv, blend);
			fXData.affectHSV = true;
		}
		else if (d1.affectHSV)
		{
			fXData.hsv = d1.hsv;
			fXData.affectHSV = true;
		}
		if (d2.affectNoise)
		{
			fXData.noise = Vector2.Lerp(d1.noise, d2.noise, blend);
			fXData.affectNoise = true;
		}
		else if (d1.affectNoise)
		{
			fXData.noise = d1.noise;
			fXData.affectNoise = true;
		}
		if (d2.affectScreenWarp)
		{
			fXData.screenWarp = Vector4.Lerp(d1.screenWarp, d2.screenWarp, blend);
			fXData.affectScreenWarp = true;
		}
		else if (d1.affectScreenWarp)
		{
			fXData.screenWarp = d1.screenWarp;
			fXData.affectScreenWarp = true;
		}
		if (d2.affectDust)
		{
			fXData.dustMult = Mathf.Lerp(d1.dustMult, d2.dustMult, blend);
			fXData.dustColor = Color.Lerp(d1.dustColor, d2.dustColor, blend);
			fXData.dustWind = Vector3.Lerp(d1.dustWind, d2.dustWind, blend);
			fXData.dustNoise = Mathf.Lerp(d1.dustNoise, d2.dustNoise, blend);
			fXData.affectDust = true;
		}
		else if (d1.affectDust)
		{
			fXData.dustMult = d1.dustMult;
			fXData.dustColor = d1.dustColor;
			fXData.dustWind = d1.dustWind;
			fXData.dustNoise = d1.dustNoise;
			fXData.affectDust = true;
		}
		return fXData;
	}

	public static void Fullbright(string[] args)
	{
		if (args.Length == 0)
		{
			fullBright = !fullBright;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false/0/1).");
				return;
			}
			fullBright = Convert.ToBoolean(args[0]);
		}
		CommandConsole.Log("Fullbright set to " + fullBright);
		showFog = !fullBright;
	}

	public static Material GetSharedHandholdMaterial(Material m)
	{
		if (handholdMaterialDict == null)
		{
			handholdMaterialDict = new Dictionary<string, Material>();
			handholdOriginalMaterialDict = new Dictionary<string, Material>();
			handholdMaterials = new List<Material>();
		}
		if (handholdMaterialDict.ContainsKey(m.name))
		{
			return handholdMaterialDict[m.name];
		}
		Material material = new Material(m);
		handholdMaterialDict.Add(m.name, material);
		handholdOriginalMaterialDict.Add(m.name, m);
		handholdMaterials.Add(material);
		UpdateHandholdMaterialSettings();
		Debug.Log("Added new Handhold Material - " + m.name + " -- " + m.shader.name);
		return handholdMaterialDict[m.name];
	}

	public static void UpdateHandholdMaterialSettings()
	{
		if (handholdMaterials == null || handholdOriginalMaterialDict == null)
		{
			return;
		}
		foreach (Material handholdMaterial in handholdMaterials)
		{
			if (!handholdOriginalMaterialDict.ContainsKey(handholdMaterial.name) || handholdMaterial.shader.name != "Dark Machine/SHDR_Base")
			{
				continue;
			}
			Material material = handholdOriginalMaterialDict[handholdMaterial.name];
			float num = material.GetFloat("_EmissionMultiplier");
			float num2 = material.GetFloat("_Shimmer");
			float value = material.GetFloat("_ShimmerOver");
			float value2 = material.GetFloat("_ShimmerOffset");
			Color color = material.GetColor("_ShimmerColor");
			if (SettingsManager.settings.handholdHighVis)
			{
				if (num > 0f)
				{
					float value3 = Mathf.Clamp(num * 4f, 1f, 8f);
					handholdMaterial.SetFloat("_EmissionMultiplier", value3);
				}
				else
				{
					handholdMaterial.SetFloat("_EmissionMultiplier", 0.25f);
				}
			}
			else
			{
				handholdMaterial.SetFloat("_EmissionMultiplier", num);
			}
			if (SettingsManager.settings.extraHandholdShimmer)
			{
				handholdMaterial.SetFloat("_ShimmerOver", 3f);
				handholdMaterial.SetFloat("_Shimmer", Mathf.Min(num2 + 0.2f, 1f));
				handholdMaterial.SetColor("_ShimmerColor", Color.Lerp(color, new Color(1f, 0.7f, 0.4f), 0.9f));
				handholdMaterial.SetFloat("_ShimmerOffset", 0f);
				handholdMaterial.SetFloat("_ShimmerTextureMix", 0.95f);
			}
			else
			{
				handholdMaterial.SetFloat("_ShimmerOver", value);
				handholdMaterial.SetFloat("_Shimmer", num2);
				handholdMaterial.SetColor("_ShimmerColor", color);
				handholdMaterial.SetFloat("_ShimmerOffset", value2);
				handholdMaterial.SetFloat("_ShimmerTextureMix", 1f);
			}
		}
	}
}
