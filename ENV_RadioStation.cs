using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Radio Station", menuName = "White Knuckle/Radio/Radio Station", order = 0)]
public class ENV_RadioStation : ScriptableObject
{
	[Serializable]
	public class RadioTrack
	{
		public string trackName;

		public AudioClip trackClip;

		public SpawnTable.SpawnSettings spawnSettings;
	}

	public string stationName = "jackFM";

	public float stationFrequency = 93.7f;

	public List<RadioTrack> tracks;

	public RadioTrack GetRandomTrack()
	{
		if (tracks == null || tracks.Count == 0)
		{
			Debug.LogWarning("Radio List is empty!");
			return null;
		}
		float num = 0f;
		foreach (RadioTrack track in tracks)
		{
			num += track.spawnSettings.GetEffectiveSpawnChance();
		}
		float num2 = UnityEngine.Random.Range(0f, num);
		float num3 = 0f;
		foreach (RadioTrack track2 in tracks)
		{
			num3 += track2.spawnSettings.GetEffectiveSpawnChance();
			if (num2 <= num3)
			{
				return track2;
			}
		}
		return null;
	}
}
