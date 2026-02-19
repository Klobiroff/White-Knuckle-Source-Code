using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Febucci.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CL_UIManager : MonoBehaviour
{
	[Serializable]
	public class Vignette
	{
		public string name;

		public Image image;

		public Color color;

		private float lerpTarget;

		private float lerpAmount;

		public float fadeSpeed = 1f;

		public IEnumerator currentCoroutine;

		public void SetColor(Color c)
		{
			color = c;
		}

		public Color GetColorTarget()
		{
			return color;
		}

		internal void SetLerpAmount(float value)
		{
			lerpAmount = value;
			image.color = Color.Lerp(Color.clear, color, value);
		}

		public void SetLerpTarget(float t)
		{
			lerpTarget = t;
		}

		internal void Update()
		{
			SetLerpAmount(Mathf.Lerp(lerpAmount, lerpTarget, fadeSpeed * Time.unscaledDeltaTime));
		}
	}

	public bool inGame = true;

	public Transform canvas;

	public Image crosshair;

	public GameObject loadingPopup;

	public GameObject standardInputModule;

	public DebugMenu debugMenu;

	public static bool debug;

	public static int debugState;

	public Transform uiMeterLayoutRoot;

	public CanvasGroup reviveGroup;

	public GameObject vignetteParent;

	public List<Vignette> vignettes;

	private Dictionary<string, Vignette> vignetteDict = new Dictionary<string, Vignette>();

	public UT_TextScrawl header;

	public UT_TextScrawl ascentHeader;

	public UT_TextScrawl highscoreHeader;

	public UT_TextScrawl tipHeader;

	public TMP_Text descriptorText;

	public TMP_Text subtitles;

	public Image subtitleBacking;

	public UI_LerpOpen safeAreaText;

	public TMP_Text scoreTitle;

	public TMP_Text timer;

	public TMP_Text ascentTracker;

	public TMP_Text ascentRateTracker;

	public TMP_Text scoreTracker;

	public TMP_Text highScoreTracker;

	public GameObject runInfoRoot;

	public GameObject cheatTracker;

	public TMP_Text achievementText;

	public TypewriterCore achievementTypewriter;

	public static CL_UIManager instance;

	public static bool ascentTrackerActive;

	private void Awake()
	{
		foreach (Vignette vignette in vignettes)
		{
			vignetteDict.Add(vignette.name, vignette);
			vignette.SetLerpTarget(0f);
		}
		instance = this;
		subtitles.text = "";
		subtitleBacking.color = Color.clear;
	}

	private void OnEnable()
	{
		SettingsManager._OnRefreshSetting = (Action<string>)Delegate.Combine(SettingsManager._OnRefreshSetting, new Action<string>(RefreshSetting));
	}

	private void OnDisable()
	{
		SettingsManager._OnRefreshSetting = (Action<string>)Delegate.Remove(SettingsManager._OnRefreshSetting, new Action<string>(RefreshSetting));
	}

	private void RefreshSetting(string setting)
	{
		if (setting == "g_timer")
		{
			timer.gameObject.SetActive(SettingsManager.settings.g_timer);
		}
		else if (setting == "g_runInfo")
		{
			ascentTrackerActive = SettingsManager.settings.g_runInfo;
		}
	}

	private void Start()
	{
		timer.gameObject.SetActive(SettingsManager.settings.g_timer);
		ascentTrackerActive = SettingsManager.settings.g_runInfo;
		if (debugState == 0)
		{
			DebugMenu.visible = false;
			debugMenu.gameObject.SetActive(value: false);
			debugState = 0;
			debug = false;
		}
		else if (debugState == 2)
		{
			DebugMenu.visible = true;
			debugMenu.gameObject.SetActive(value: true);
			debug = true;
		}
		else
		{
			DebugMenu.visible = true;
			debugMenu.gameObject.SetActive(value: true);
			debug = false;
		}
	}

	private void Update()
	{
		if (!inGame)
		{
			return;
		}
		foreach (Vignette vignette in vignettes)
		{
			vignette.Update();
		}
		if (Input.GetKeyDown(KeyCode.F5))
		{
			debugState++;
			if (debugState > 2)
			{
				DebugMenu.visible = false;
				debugMenu.gameObject.SetActive(value: false);
				debugState = 0;
				debug = false;
			}
			else if (debugState == 2)
			{
				DebugMenu.visible = true;
				debug = true;
			}
			else
			{
				DebugMenu.visible = true;
				debugMenu.gameObject.SetActive(value: true);
			}
		}
		if (Input.GetKeyDown(KeyCode.F1))
		{
			timer.gameObject.SetActive(!timer.gameObject.activeSelf);
		}
		if (ascentTrackerActive != ascentTracker.transform.parent.gameObject.activeSelf)
		{
			ascentTracker.transform.parent.gameObject.SetActive(ascentTrackerActive);
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(CL_GameManager.gMan.GetGameTime());
		if (timeSpan.TotalHours >= 1.0)
		{
			string text = timeSpan.ToString("hh\\:mm\\:ss\\:ff");
			timer.text = text;
		}
		else
		{
			string text2 = timeSpan.ToString("mm\\:ss\\:ff");
			timer.text = text2;
		}
	}

	public void SetDescription(string t)
	{
		descriptorText.text = t;
	}

	public void Hurt()
	{
		SetVignette("hurt", 0.6f);
	}

	public void SetVignetteTarget(string name, float value)
	{
		vignetteDict[name].SetLerpTarget(value);
	}

	public void SetVignette(string name, float value)
	{
		vignetteDict[name].SetLerpAmount(value);
		vignetteDict[name].SetLerpTarget(value);
	}

	public void SetVignetteImage(string name, Sprite s)
	{
		vignetteDict[name].image.sprite = s;
	}

	public void FadeOut()
	{
		SetVignetteTarget("fade", 1f);
	}

	public void FadeIn()
	{
		SetVignetteTarget("fade", 0f);
	}

	public void SetFadeAmount(float a)
	{
		SetVignette("fade", a);
	}

	public void SetFadeTarget(float a)
	{
		SetVignetteTarget("fade", a);
	}

	public void SetVignetteColor(string n, Color c)
	{
		if (vignetteDict.ContainsKey(n))
		{
			vignetteDict[n].SetColor(c);
		}
	}

	public void FlashVignette(string n)
	{
		if (vignetteDict[n].currentCoroutine != null)
		{
			StopCoroutine(vignetteDict[n].currentCoroutine);
		}
		vignetteDict[n].currentCoroutine = Flash();
		StartCoroutine(vignetteDict[n].currentCoroutine);
		IEnumerator Flash(float flashWait = 1f)
		{
			SetVignette(n, 1f);
			yield return new WaitForSeconds(flashWait);
			SetVignetteTarget(n, 0f);
		}
	}

	public void QuickFlashVignette(string n)
	{
		if (vignetteDict[n].currentCoroutine != null)
		{
			StopCoroutine(vignetteDict[n].currentCoroutine);
		}
		vignetteDict[n].currentCoroutine = Flash();
		StartCoroutine(vignetteDict[n].currentCoroutine);
		IEnumerator Flash()
		{
			SetVignette(n, 1f);
			yield return new WaitForSeconds(0.1f);
			SetVignetteTarget(n, 0f);
		}
	}

	public void FlashVignetteImage(string n, Sprite s)
	{
		StartCoroutine(Flash());
		IEnumerator Flash()
		{
			SetVignette(n, 1f);
			yield return new WaitForSeconds(0.1f);
			SetVignetteTarget(n, 0f);
		}
	}

	public void SetCrosshairVisibility(bool b)
	{
		crosshair.gameObject.SetActive(b);
	}

	public static void SetLoading(bool b)
	{
		if (!(instance == null))
		{
			instance.loadingPopup.SetActive(b);
		}
	}

	internal void ResetVignettes()
	{
		foreach (Vignette vignette in vignettes)
		{
			vignette.SetLerpTarget(0f);
		}
	}

	public static void ShowSubtitle(string text)
	{
		List<string> subtitleStrings;
		if (SettingsManager.settings.showSubtitles && !(text == ""))
		{
			subtitleStrings = new List<string>();
			subtitleStrings.AddRange(text.Split("<br>"));
			instance.StopCoroutine("SubtitleDisplay");
			instance.StartCoroutine(SubtitleDisplay());
		}
		static float GetDelay(ref string reference)
		{
			float result = 0f;
			Match match = Regex.Match(reference, "<delay\\s*=\\s*([+-]?\\d*(?:\\.\\d+)?|\\d+)>", RegexOptions.IgnoreCase);
			if (match.Success)
			{
				if (float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
				{
					result = result2;
				}
				reference = reference.Remove(match.Index, match.Length);
			}
			return result;
		}
		IEnumerator SubtitleDisplay()
		{
			if (SettingsManager.settings.showSubtitlesBacking)
			{
				float fadeIn = 0f;
				while (fadeIn <= 1f)
				{
					instance.subtitleBacking.color = Color.Lerp(instance.subtitleBacking.color, new Color(0f, 0f, 0f, 0.8f), fadeIn);
					fadeIn += Time.deltaTime * 2f;
					yield return null;
				}
			}
			for (int i = 0; i < subtitleStrings.Count; i++)
			{
				string text2 = subtitleStrings[i].TrimStart();
				float num = GetDelay(ref text2);
				Debug.Log(subtitleStrings[i].TrimStart());
				instance.subtitles.text = text2;
				yield return new WaitForSeconds((float)subtitleStrings[i].Length * 0.1f + 0.8f + num);
			}
			instance.subtitles.text = "";
			if (SettingsManager.settings.showSubtitlesBacking)
			{
				float fadeIn = 0f;
				while (fadeIn <= 1f)
				{
					instance.subtitleBacking.color = Color.Lerp(instance.subtitleBacking.color, Color.clear, fadeIn);
					fadeIn += Time.deltaTime * 2f;
					yield return null;
				}
			}
		}
	}

	public static UI_Popup_Alert CreatePopup(string id, UI_Popup_Alert.PopupData popupData, Transform parent)
	{
		UI_Popup_Alert uI_Popup_Alert = Resources.Load<UI_Popup_Alert>("UI/Popups/" + id);
		if (uI_Popup_Alert == null)
		{
			Debug.LogError("No Popup ID Found: " + id + " :: Cancelling Request.");
			return null;
		}
		UI_Popup_Alert uI_Popup_Alert2 = UnityEngine.Object.Instantiate(uI_Popup_Alert, parent);
		uI_Popup_Alert2.SetData(popupData);
		return uI_Popup_Alert2;
	}
}
