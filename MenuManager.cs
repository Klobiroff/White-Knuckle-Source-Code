using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
	[Serializable]
	public class BackgroundScene
	{
		public string name;

		public string unlockFlagID;

		public GameObject asset;

		public bool force;
	}

	public List<BackgroundScene> backgroundScenes;

	public UI_Menu menu;

	public GameObject seedWindow;

	public UI_MenuScreen saveUpgradeMenu;

	private void Awake()
	{
		CL_GameManager.gMan.isPaused = false;
		CL_GameManager.showCursor = true;
		CL_GameManager.SetTimescale(1f);
		CL_GameManager.SetTimescaleMult(1f);
		AudioListener.pause = false;
		SettingsManager.settings.g_competitive = false;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		SelectMenuBackground();
	}

	private void Start()
	{
		if (StatManager.showUpgradeDialogue)
		{
			saveUpgradeMenu.Initialize(null, menu);
			Debug.Log("Showing Upgrade Dialogue!");
			menu.DisableMenus(null);
			saveUpgradeMenu.Open();
			StatManager.showUpgradeDialogue = false;
		}
		ChallengeMode.CheckChallengeAchievements();
		SettingsManager.instance.UpdateSettings();
	}

	private void Update()
	{
		if (!seedWindow.activeSelf && Input.GetKey(KeyCode.LeftShift) && Input.GetKey(KeyCode.S) && Input.GetKey(KeyCode.LeftControl))
		{
			seedWindow.SetActive(value: true);
		}
	}

	public void SelectMenuBackground()
	{
		if (!StatManager.initialized)
		{
			return;
		}
		List<GameObject> list = new List<GameObject>();
		foreach (BackgroundScene backgroundScene in backgroundScenes)
		{
			if (backgroundScene.unlockFlagID == "" || StatManager.saveData.GetFlagState(backgroundScene.unlockFlagID))
			{
				list.Add(backgroundScene.asset);
			}
			if (backgroundScene.force)
			{
				UnityEngine.Object.Instantiate(backgroundScene.asset, base.transform);
				return;
			}
		}
		UnityEngine.Object.Instantiate(list[UnityEngine.Random.Range(0, list.Count)], base.transform);
	}

	public void LoadScene(string s)
	{
		SceneManager.LoadScene(s);
	}

	public void Quit()
	{
		CL_GameManager.safeExit = true;
		SteamManager.Shutdown();
		Application.Quit();
	}
}
