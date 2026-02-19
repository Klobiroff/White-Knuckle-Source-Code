using UnityEngine;
using UnityEngine.Events;

public class ENV_Radio : MonoBehaviour
{
	public bool playOnStart = true;

	public bool useRadioStation;

	public AudioClip radioClip;

	public ENV_RadioStation radioStation;

	public bool randomTrackEachPlay;

	public UnityEvent toggleOnEvent;

	public UnityEvent toggleOffEvent;

	public UnityEvent toggleEvent;

	public AudioSource aud;

	private ENV_RadioStation.RadioTrack currentTrack;

	public bool loop = true;

	private void Start()
	{
		aud.loop = loop;
		if (playOnStart)
		{
			Play();
		}
	}

	public void Play()
	{
		if (useRadioStation)
		{
			if (currentTrack == null || randomTrackEachPlay)
			{
				currentTrack = radioStation.GetRandomTrack();
			}
			aud.clip = currentTrack.trackClip;
		}
		else
		{
			aud.clip = radioClip;
		}
		aud.Play();
		toggleOnEvent.Invoke();
	}

	public void Stop()
	{
		aud.Stop();
		toggleOffEvent.Invoke();
	}

	public void Toggle()
	{
		toggleEvent.Invoke();
		if (aud.isPlaying)
		{
			Stop();
		}
		else
		{
			Play();
		}
	}
}
