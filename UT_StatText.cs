using System;
using TMPro;
using UnityEngine;

public class UT_StatText : MonoBehaviour
{
	public enum StatSource
	{
		gamemode,
		baseGamemode,
		session,
		global,
		custom,
		modeHolder
	}

	public StatSource source;

	public string gamemode;

	public GameObject modeHolder;

	public string statistic;

	public string defaultText = "";

	public string textPrefix;

	private TMP_Text text;

	public bool roundToInt;

	private void Awake()
	{
		if (text == null)
		{
			text = GetComponent<TMP_Text>();
		}
	}

	private void OnEnable()
	{
		RefreshText();
		StatManager.refreshStatText = (Action)Delegate.Combine(StatManager.refreshStatText, new Action(Refresh));
	}

	private void OnDisable()
	{
		StatManager.refreshStatText = (Action)Delegate.Remove(StatManager.refreshStatText, new Action(Refresh));
	}

	public void Refresh()
	{
		RefreshText(gamemode);
	}

	public void RefreshText(string customGameMode = "")
	{
		StatManager.GameStats gameStats = null;
		if (source == StatSource.global)
		{
			gameStats = StatManager.saveData.gameStats;
		}
		else if (source == StatSource.gamemode || source == StatSource.custom || source == StatSource.modeHolder)
		{
			if (source == StatSource.custom)
			{
				if (!(customGameMode != ""))
				{
					this.text.text = defaultText;
					return;
				}
				gamemode = customGameMode;
			}
			else if (source == StatSource.modeHolder && modeHolder != null)
			{
				gamemode = modeHolder.GetComponent<GamemodeHolder>().GetGamemode().gamemodeName;
			}
			if (StatManager.saveData.GetGameMode(gamemode) != null)
			{
				gameStats = StatManager.saveData.GetGameMode(gamemode).stats;
			}
		}
		else if (source == StatSource.baseGamemode)
		{
			if (StatManager.saveData.GetGameMode(CL_GameManager.GetGamemodeName()) != null)
			{
				gameStats = StatManager.saveData.GetGameMode(CL_GameManager.GetGamemodeName()).stats;
			}
		}
		else if (source == StatSource.session)
		{
			gameStats = StatManager.sessionStats;
		}
		else if (gameStats == null)
		{
			this.text.text = defaultText;
		}
		if (gameStats != null)
		{
			StatManager.Statistic statistic = gameStats.GetStatistic(this.statistic);
			string text = statistic.GetString();
			if (roundToInt && statistic.type == StatManager.Statistic.DataType.Float && statistic.displayType == StatManager.Statistic.DisplayType.Default)
			{
				text = Mathf.RoundToInt((float)gameStats.GetStatistic(this.statistic).GetValue()).ToString();
			}
			if (text == "")
			{
				this.text.text = defaultText;
			}
			else
			{
				this.text.text = textPrefix + text;
			}
		}
		else
		{
			this.text.text = defaultText;
		}
	}
}
