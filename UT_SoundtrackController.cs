using UnityEngine;

public class UT_SoundtrackController : MonoBehaviour
{
	public void PlaySong(string songName)
	{
		AudioManager.PlayTrack(songName);
	}

	public void StopMusic()
	{
		AudioManager.StopMusic();
	}

	public void FadeOut()
	{
		AudioManager.FadeOutMusic();
	}

	public void PlaySongAsset(AudioClip song)
	{
		AudioManager.PlayTrack(song, loop: false, 0.9f);
	}
}
