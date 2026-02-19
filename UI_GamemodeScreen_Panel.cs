using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UI_GamemodeScreen_Panel : MonoBehaviour, GamemodeHolder
{
	public string id;

	public Leaderboard_Panel leaderboard;

	public Image background;

	public UI_LerpOpen lerpOpen;

	public Selectable firstSelect;

	public UnityEvent openEvent;

	public UnityEvent closeEvent;

	public TMP_Text descriptionField;

	public TMP_Text continueButtonText;

	public List<GameObject> hasSaveObjects;

	public List<GameObject> noSaveObjects;

	private UT_StatText[] stats;

	public void Initialize()
	{
		stats = GetComponentsInChildren<UT_StatText>();
	}

	public UT_StatText[] GetStats()
	{
		return stats;
	}

	public void LoadGamemode()
	{
		UI_GamemodeScreen.instance.LoadGamemode();
	}

	public void LoadGamemodeSave()
	{
		UI_GamemodeScreen.instance.LoadGamemodeSave();
	}

	public void DeleteGamemodeSave()
	{
		UI_GamemodeScreen.instance.DeleteGamemodeSave();
	}

	public void CloseWindow()
	{
		UI_GamemodeScreen.instance.CloseWindow();
	}

	public M_Gamemode GetGamemode()
	{
		return UI_GamemodeScreen.instance.GetGamemode();
	}
}
