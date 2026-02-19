using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Steamworks;
using Steamworks.Data;
using TMPro;
using UnityEngine;

public class Leaderboard_Panel : MonoBehaviour
{
	public enum LeaderboardType
	{
		top,
		friendsOnly,
		surrounding
	}

	public enum ScoreType
	{
		score,
		time
	}

	public bool refreshOnEnable = true;

	public Transform scoreRoot;

	public Leaderboard_Score scorePrefab;

	public TMP_Text title;

	public TMP_Text scoreTypeText;

	public LeaderboardType defaultType;

	public ScoreType scoreType;

	public int scoresToPull = 10;

	private List<Leaderboard_Score> scoreObjects;

	public UnityEngine.Color isMeColor = UnityEngine.Color.red;

	private void Awake()
	{
		CreateScoreObjects();
	}

	private void OnEnable()
	{
		if (refreshOnEnable)
		{
			Refresh();
		}
	}

	public void Refresh()
	{
		for (int i = 0; i < scoreObjects.Count; i++)
		{
			scoreObjects[i].gameObject.SetActive(value: false);
		}
		if (CL_GameManager.gamemode.scoreLeaderboardScore)
		{
			scoreType = ScoreType.score;
		}
		else
		{
			if (!CL_GameManager.gamemode.scoreLeaderboardTime)
			{
				base.gameObject.SetActive(value: false);
				return;
			}
			scoreType = ScoreType.time;
		}
		switch (scoreType)
		{
		case ScoreType.time:
			scoreTypeText.text = "Time";
			break;
		case ScoreType.score:
			scoreTypeText.text = "Score";
			break;
		}
		UpdateScore();
	}

	public void SwitchScore()
	{
		scoreType = (ScoreType)((int)(++scoreType) % 2);
		if (!CL_GameManager.gamemode.scoreLeaderboardTime)
		{
			scoreType = ScoreType.score;
		}
		else if (!CL_GameManager.gamemode.scoreLeaderboardScore)
		{
			scoreType = ScoreType.time;
		}
		switch (scoreType)
		{
		case ScoreType.time:
			scoreTypeText.text = "Time";
			break;
		case ScoreType.score:
			scoreTypeText.text = "Score";
			break;
		}
		UpdateScore();
	}

	public void SwitchType()
	{
		defaultType = (LeaderboardType)((int)(++defaultType) % 3);
		Debug.Log(defaultType);
		switch (defaultType)
		{
		case LeaderboardType.top:
			title.text = "Leaderboard - Top";
			break;
		case LeaderboardType.friendsOnly:
			title.text = "Leaderboard - Friends";
			break;
		case LeaderboardType.surrounding:
			title.text = "Leaderboard - Global";
			break;
		}
		UpdateScore();
	}

	private void CreateScoreObjects()
	{
		scoreObjects = new List<Leaderboard_Score>();
		for (int i = 0; i < scoresToPull; i++)
		{
			Leaderboard_Score item = UnityEngine.Object.Instantiate(scorePrefab, scoreRoot);
			scoreObjects.Add(item);
		}
	}

	public async Task UpdateScore()
	{
		for (int i = 0; i < scoreObjects.Count; i++)
		{
			scoreObjects[i].gameObject.SetActive(value: false);
		}
		M_Gamemode gamemode = CL_GameManager.gamemode;
		string text = "-score";
		if (scoreType == ScoreType.time)
		{
			text = "-time";
		}
		string text2 = "";
		if (SettingsManager.settings.g_hard && gamemode.scoreLeaderboardHard)
		{
			text2 += "-hard";
		}
		if (SettingsManager.settings.g_iron && gamemode.scoreLeaderboardIronKnuckle)
		{
			text2 += "-ik";
		}
		if (gamemode.IsCompetitive())
		{
			text2 += "-competitive";
		}
		string text3 = (gamemode.useGlobalSteamLeaderboardVersion ? "ea-v05-" : "") + gamemode.steamLeaderboardName + text2 + text;
		Debug.Log("Pulling Leaderboard: " + text3);
		Steamworks.Data.Leaderboard? leaderboard = await SteamUserStats.FindLeaderboardAsync(text3);
		Steamworks.Data.Leaderboard? leaderboard2 = leaderboard;
		Debug.Log("Pulling Leaderboard: " + leaderboard2.ToString());
		LeaderboardEntry[] scores = null;
		if (defaultType == LeaderboardType.top)
		{
			scores = await leaderboard.Value.GetScoresAsync(scoresToPull);
		}
		else if (defaultType == LeaderboardType.friendsOnly)
		{
			scores = await leaderboard.Value.GetScoresFromFriendsAsync();
		}
		else if (defaultType == LeaderboardType.surrounding)
		{
			scores = await leaderboard.Value.GetScoresAroundUserAsync(-scoresToPull / 2, scoresToPull / 2);
			if (scores == null)
			{
				scores = await leaderboard.Value.GetScoresAsync(scoresToPull);
			}
		}
		for (int j = 0; j < scoreObjects.Count; j++)
		{
			if (j >= scores.Length)
			{
				scoreObjects[j].gameObject.SetActive(value: false);
				continue;
			}
			scoreObjects[j].gameObject.SetActive(value: true);
			scoreObjects[j].positionText.text = $"<mspace=''>{scores[j].GlobalRank}</mspace>";
			scoreObjects[j].nameText.text = scores[j].User.Name ?? "";
			bool active = false;
			bool active2 = false;
			if (scores[j].Details != null && scores[j].Details.Length != 0)
			{
				bool[] array = DarkMachineFunctions.UnpackBools(scores[j].Details[0], 4);
				active = array[0];
				active2 = array[1];
			}
			scoreObjects[j].ikIcon.gameObject.SetActive(active);
			scoreObjects[j].hmIcon.gameObject.SetActive(active2);
			scoreObjects[j].nameText.text = scores[j].User.Name ?? "";
			if (scoreType == ScoreType.time)
			{
				TimeSpan timeSpan = TimeSpan.FromSeconds(scores[j].Score);
				if (gamemode.timeMeasure == M_Gamemode.TimeScoreMeasure.milliseconds)
				{
					timeSpan = TimeSpan.FromSeconds((float)scores[j].Score / 100f);
					scoreObjects[j].scoreText.text = $"{timeSpan:mm\\:ss\\:ff}";
				}
				else
				{
					scoreObjects[j].scoreText.text = $"{timeSpan:hh\\:mm\\:ss}";
				}
			}
			else
			{
				scoreObjects[j].scoreText.text = $"{scores[j].Score}";
			}
			Texture2D texture = SteamManager.ConvertSteamIcon((await new Friend(scores[j].User.Id).GetMediumAvatarAsync()).Value);
			scoreObjects[j].profile.texture = texture;
			if (scores[j].User.IsMe)
			{
				scoreObjects[j].positionText.color = isMeColor;
				scoreObjects[j].nameText.color = isMeColor;
				scoreObjects[j].scoreText.color = isMeColor;
			}
			else
			{
				scoreObjects[j].positionText.color = UnityEngine.Color.white;
				scoreObjects[j].nameText.color = UnityEngine.Color.white;
				scoreObjects[j].scoreText.color = UnityEngine.Color.white;
			}
		}
	}

	public void UpdateScoreOffline()
	{
		for (int i = 0; i < scoreObjects.Count; i++)
		{
			scoreObjects[i].gameObject.SetActive(value: false);
		}
		string text = "-score";
		if (scoreType == ScoreType.time)
		{
			text = "-time";
		}
		string text2 = "";
		if (SettingsManager.settings.g_hard)
		{
			text2 += "-hard";
		}
		if (SettingsManager.settings.g_iron)
		{
			text2 += "-ik";
		}
		if (CL_GameManager.gamemode.IsCompetitive())
		{
			text2 += "-competitive";
		}
		Leaderboard leaderboard = Leaderboard.GetLeaderboard(CL_GameManager.gamemode.steamLeaderboardName + text2 + text);
		Leaderboard.LeaderboardEntry[] array = null;
		array = leaderboard.GetScores(scoresToPull);
		for (int j = 0; j < scoreObjects.Count; j++)
		{
			if (j >= array.Length)
			{
				scoreObjects[j].gameObject.SetActive(value: false);
				continue;
			}
			scoreObjects[j].gameObject.SetActive(value: true);
			scoreObjects[j].positionText.text = $"<mspace=''>{array[j].rank}</mspace>";
			scoreObjects[j].nameText.text = array[j].name ?? "";
			if (scoreType == ScoreType.time)
			{
				TimeSpan timeSpan = TimeSpan.FromSeconds(array[j].score);
				scoreObjects[j].scoreText.text = $"{timeSpan:hh\\:mm\\:ss}";
			}
			else
			{
				scoreObjects[j].scoreText.text = $"{array[j].score}";
			}
			if (array[j].id == Leaderboard.curPlayerID)
			{
				scoreObjects[j].positionText.color = isMeColor;
				scoreObjects[j].nameText.color = isMeColor;
				scoreObjects[j].scoreText.color = isMeColor;
			}
			else
			{
				scoreObjects[j].positionText.color = UnityEngine.Color.white;
				scoreObjects[j].nameText.color = UnityEngine.Color.white;
				scoreObjects[j].scoreText.color = UnityEngine.Color.white;
			}
		}
	}

	public void UpdateLeaderboardName(string n)
	{
		string text = "-score";
		if (scoreType == ScoreType.time)
		{
			text = "-time";
		}
		string text2 = "";
		if (SettingsManager.settings.g_hard)
		{
			text2 += "-hard";
		}
		if (SettingsManager.settings.g_iron)
		{
			text2 += "-ik";
		}
		Leaderboard.GetLeaderboard(CL_GameManager.gamemode.steamLeaderboardName + text2 + text).UpdatePlayerName(n);
	}
}
