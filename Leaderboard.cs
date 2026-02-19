using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class Leaderboard
{
	public class WK_Leaderboard_Core
	{
		public const string leaderboardAppend = "ea-v05-";

		public static bool disableLeaderboards;
	}

	[Serializable]
	public class LeaderboardEntry
	{
		public string name;

		public string id;

		public int rank;

		public int score;

		public bool isMe;
	}

	public static string curPlayerName = "test";

	public static string curPlayerID = "";

	public string leaderboardName;

	public List<LeaderboardEntry> currentEntries;

	public static Leaderboard GetLeaderboard(string lName)
	{
		Leaderboard leaderboard = null;
		string path = Path.Combine(Application.persistentDataPath, "Leaderboards/" + lName + "-save.json");
		if (File.Exists(path))
		{
			leaderboard = JsonUtility.FromJson<Leaderboard>(File.ReadAllText(path));
		}
		else
		{
			leaderboard = new Leaderboard();
			leaderboard.leaderboardName = lName;
			leaderboard.currentEntries = new List<LeaderboardEntry>();
		}
		return leaderboard;
	}

	internal LeaderboardEntry[] GetScores(int scoresToPull)
	{
		List<LeaderboardEntry> list = new List<LeaderboardEntry>();
		for (int i = 0; i < scoresToPull && i < currentEntries.Count; i++)
		{
			list.Add(currentEntries[i]);
		}
		return list.ToArray();
	}

	internal void SubmitScore(int score, bool ascending = true)
	{
		if (currentEntries == null)
		{
			currentEntries = new List<LeaderboardEntry>();
		}
		LeaderboardEntry leaderboardEntry = new LeaderboardEntry();
		leaderboardEntry.score = score;
		leaderboardEntry.name = curPlayerName;
		leaderboardEntry.id = curPlayerID;
		currentEntries.Add(leaderboardEntry);
		if (ascending)
		{
			currentEntries = currentEntries.OrderBy((LeaderboardEntry o) => -o.score).ToList();
		}
		else
		{
			currentEntries = currentEntries.OrderBy((LeaderboardEntry o) => o.score).ToList();
		}
		for (int num = 0; num < currentEntries.Count; num++)
		{
			currentEntries[num].rank = num + 1;
		}
		UpdateJson();
	}

	public void UpdateJson()
	{
		Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Leaderboards/"));
		string path = Path.Combine(Application.persistentDataPath, "Leaderboards/" + leaderboardName + "-save.json");
		string contents = JsonUtility.ToJson(this, prettyPrint: true);
		File.WriteAllText(path, contents);
		Debug.Log("Writing Leaderboard");
	}

	public void UpdatePlayerName(string n)
	{
		curPlayerName = n;
		foreach (LeaderboardEntry currentEntry in currentEntries)
		{
			Debug.Log(currentEntry.id);
			if (currentEntry.id == curPlayerID)
			{
				currentEntry.name = curPlayerName;
				Debug.Log("Updating Name: " + n);
				break;
			}
		}
		Debug.Log("Updated Name!");
		UpdateJson();
	}
}
