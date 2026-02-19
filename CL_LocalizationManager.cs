using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class CL_LocalizationManager : MonoBehaviour
{
	[Serializable]
	public class LocalizationLine
	{
		public string id;

		public string text;
	}

	[Serializable]
	public class Localization
	{
		public Dictionary<string, string> announcements;

		public string GetAnnouncementLine(string key)
		{
			if (!announcements.ContainsKey(key))
			{
				return "";
			}
			return announcements[key];
		}
	}

	public static Localization currentLocalization;

	public TextAsset languageFile;

	private void Awake()
	{
		currentLocalization = new Localization();
		currentLocalization = JsonConvert.DeserializeObject<Localization>(languageFile.text);
		Debug.Log(currentLocalization);
	}
}
