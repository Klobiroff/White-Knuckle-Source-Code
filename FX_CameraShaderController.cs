using System;
using UnityEngine;

[ExecuteInEditMode]
public class FX_CameraShaderController : MonoBehaviour
{
	private Camera cam;

	public bool useCameraFX;

	public bool useDepthTexture;

	private void Start()
	{
		if (cam == null)
		{
			cam = base.gameObject.GetComponent<Camera>();
		}
		RefreshDepthTexture();
		if (Application.isPlaying)
		{
			SettingsManager._OnRefreshAllSettings = (Action)Delegate.Combine(SettingsManager._OnRefreshAllSettings, new Action(RefreshDepthTexture));
		}
	}

	private void OnDestroy()
	{
		if (Application.isPlaying)
		{
			SettingsManager._OnRefreshAllSettings = (Action)Delegate.Remove(SettingsManager._OnRefreshAllSettings, new Action(RefreshDepthTexture));
		}
	}

	private void OnValidate()
	{
		if (cam == null)
		{
			cam = base.gameObject.GetComponent<Camera>();
		}
		RefreshDepthTexture();
	}

	private void RefreshDepthTexture()
	{
		if (Application.isPlaying && SettingsManager.settings != null && SettingsManager.settings.debugCamDepthDisable)
		{
			cam.depthTextureMode = DepthTextureMode.None;
		}
		else if (useDepthTexture)
		{
			cam.depthTextureMode = DepthTextureMode.Depth;
		}
		else
		{
			cam.depthTextureMode = DepthTextureMode.None;
		}
	}

	private bool IsUsingDepthTexture()
	{
		if (cam == null)
		{
			cam = base.gameObject.GetComponent<Camera>();
		}
		return cam.depthTextureMode == DepthTextureMode.Depth;
	}

	private void OnPreRender()
	{
		if (useCameraFX)
		{
			FXManager.CameraFX(cam);
		}
	}
}
