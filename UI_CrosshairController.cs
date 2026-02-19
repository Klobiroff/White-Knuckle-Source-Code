using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_CrosshairController : MonoBehaviour
{
	public Transform crosshair;

	public Transform handsRoot;

	public Image crosshairRenderer;

	public List<Sprite> crosshairSprites;

	private void OnEnable()
	{
		SettingsManager._OnRefreshAllSettings = (Action)Delegate.Combine(SettingsManager._OnRefreshAllSettings, new Action(Refresh));
		Refresh();
	}

	private void OnDisable()
	{
		SettingsManager._OnRefreshAllSettings = (Action)Delegate.Remove(SettingsManager._OnRefreshAllSettings, new Action(Refresh));
	}

	private void Refresh()
	{
		handsRoot.localScale = Vector3.one * (float)SettingsManager.settings.handIconScale;
		crosshair.localScale = Vector3.one * (float)SettingsManager.settings.crosshairScale;
		crosshairRenderer.sprite = crosshairSprites[SettingsManager.settings.crosshair];
	}
}
