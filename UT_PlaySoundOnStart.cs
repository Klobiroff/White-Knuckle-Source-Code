using UnityEngine;

public class UT_PlaySoundOnStart : MonoBehaviour
{
	public AudioClip clip;

	[Range(0f, 1f)]
	public float volume = 1f;

	[Range(0f, 1f)]
	public float spacialBlend = 1f;

	[Range(-3f, 3f)]
	public float pitch = 1f;

	public bool runOnce = true;

	private bool hasRun;

	private void Start()
	{
		PlaySound();
	}

	private void PlaySound()
	{
		if (!hasRun || !runOnce)
		{
			hasRun = true;
			AudioManager.PlaySound(clip, base.transform.position, volume, pitch, spacialBlend);
		}
	}
}
