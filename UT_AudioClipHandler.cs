using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class UT_AudioClipHandler : MonoBehaviour
{
	[Serializable]
	public class AudioGroup
	{
		public string name;

		public List<AudioSet> audioSets;

		internal Dictionary<string, AudioSet> audioDictionary;

		private UT_AudioClipHandler handler;

		public void Initialize(UT_AudioClipHandler h)
		{
			audioDictionary = new Dictionary<string, AudioSet>();
			handler = h;
			foreach (AudioSet audioSet in audioSets)
			{
				audioDictionary.Add(audioSet.name, audioSet);
				audioSet.transform = handler.transform;
			}
		}

		public void PlayAudioSet(string n)
		{
			if (audioDictionary == null)
			{
				Initialize(handler);
			}
			if (!audioDictionary.ContainsKey(n))
			{
				Debug.LogWarning("Missing Audio Clip Set " + n);
			}
			else
			{
				audioDictionary[n].Play(1f);
			}
		}

		public void StopAudioSet(string n)
		{
			if (audioDictionary == null)
			{
				Initialize(handler);
			}
			if (!audioDictionary.ContainsKey(n))
			{
				Debug.LogWarning("Missing Audio Clip Set " + n);
			}
			else
			{
				audioDictionary[n].StopSound();
			}
		}

		public void PlayAudioSetAtPoint(string n, Vector3 pos)
		{
			if (audioDictionary == null)
			{
				Initialize(handler);
			}
			audioDictionary[n].PlayAtPoint(1f, pos);
		}

		public AudioSet GetSet(string n)
		{
			if (audioDictionary == null)
			{
				audioDictionary = new Dictionary<string, AudioSet>();
			}
			if (!audioDictionary.ContainsKey(n))
			{
				return null;
			}
			return audioDictionary[n];
		}
	}

	[Serializable]
	public class AudioSet
	{
		public enum AudioOrdering
		{
			random,
			sequential,
			reverse
		}

		public string name;

		public AudioOrdering orderStyle;

		private int sequenceCounter;

		public List<AudioClip> clips;

		[Range(0f, 2f)]
		public float minVolume = 1f;

		[Range(0f, 2f)]
		public float maxVolume = 1f;

		[Range(0f, 2f)]
		public float minPitch = 1f;

		[Range(0f, 2f)]
		public float maxPitch = 1f;

		public bool loop;

		public bool preventInterrupt;

		[Range(0f, 1f)]
		public float spatialBlend = 1f;

		[Range(0f, 1f)]
		public float reverbZoneMix = 1f;

		public AudioSource aud;

		[HideInInspector]
		public Transform transform;

		public bool useSubtitles;

		public bool useCustomMixerGroup;

		public AudioMixerGroup customMixerGroup;

		public bool broadcastToListeners;

		public string broadcastTag = "";

		public float broadcastRadius = 5f;

		public float broadcastVolumeMult = 1f;

		public AudioClip GetClip()
		{
			if (orderStyle == AudioOrdering.random)
			{
				return clips[UnityEngine.Random.Range(0, clips.Count)];
			}
			if (orderStyle == AudioOrdering.sequential)
			{
				sequenceCounter++;
				if (sequenceCounter >= clips.Count)
				{
					sequenceCounter = 0;
				}
				return clips[sequenceCounter];
			}
			if (orderStyle == AudioOrdering.reverse)
			{
				sequenceCounter--;
				if (sequenceCounter < 0)
				{
					sequenceCounter = clips.Count - 1;
				}
				return clips[sequenceCounter];
			}
			return clips[0];
		}

		public float GetPitch()
		{
			return UnityEngine.Random.Range(minPitch, maxPitch);
		}

		public float GetVolume()
		{
			return maxVolume;
		}

		public AudioClip GetClip(int i)
		{
			return clips[i];
		}

		public List<AudioClip> GetClips()
		{
			return clips;
		}

		public void Play(float globalVolume, AudioSource src = null)
		{
			if (src == null && aud == null)
			{
				if (!(transform == null))
				{
					if (broadcastToListeners)
					{
						AudioManager.PlayListenedSound(broadcastTag, transform.position, broadcastRadius);
					}
					AudioManager.PlaySound(GetClip(), transform.position, UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume, UnityEngine.Random.Range(minPitch, maxPitch), spatialBlend, bypass: false, reverbZoneMix, useCustomMixerGroup ? customMixerGroup : null);
				}
				return;
			}
			AudioSource audioSource = aud;
			if (src != null)
			{
				audioSource = src;
			}
			if (!preventInterrupt || !audioSource.isPlaying)
			{
				audioSource.clip = clips[UnityEngine.Random.Range(0, clips.Count)];
				audioSource.volume = UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume;
				audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
				audioSource.loop = loop;
				audioSource.Play();
				if (broadcastToListeners)
				{
					AudioManager.PlayListenedSound(broadcastTag, audioSource.transform.position, broadcastRadius);
				}
				if (useSubtitles)
				{
					CL_UIManager.ShowSubtitle(CL_LocalizationManager.currentLocalization.GetAnnouncementLine(audioSource.clip.name));
				}
			}
		}

		public void Play(float globalVolume, Vector3 pos)
		{
			AudioManager.PlaySound(GetClip(), pos, UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume, UnityEngine.Random.Range(minPitch, maxPitch), spatialBlend, bypass: false, reverbZoneMix, useCustomMixerGroup ? customMixerGroup : null);
			if (broadcastToListeners)
			{
				AudioManager.PlayListenedSound(broadcastTag, transform.position, broadcastRadius);
			}
		}

		public void PlaySound(float globalVolume, AudioClip clip)
		{
			if (clip == null)
			{
				aud.Stop();
				return;
			}
			if (aud != null)
			{
				AudioSource audioSource = aud;
				audioSource.clip = clip;
				audioSource.volume = UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume;
				audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
				audioSource.spatialBlend = spatialBlend;
				audioSource.loop = loop;
				audioSource.Play();
				if (broadcastToListeners)
				{
					AudioManager.PlayListenedSound(broadcastTag, audioSource.transform.position, broadcastRadius);
				}
			}
			else
			{
				AudioManager.PlaySound(clip, transform.position, UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume, UnityEngine.Random.Range(minPitch, maxPitch), spatialBlend, bypass: false, reverbZoneMix, useCustomMixerGroup ? customMixerGroup : null);
				if (broadcastToListeners)
				{
					AudioManager.PlayListenedSound(broadcastTag, transform.position, broadcastRadius);
				}
			}
			if (useSubtitles)
			{
				CL_UIManager.ShowSubtitle(CL_LocalizationManager.currentLocalization.GetAnnouncementLine(clip.name));
			}
		}

		public void PlayAtPoint(float globalVolume, Vector3 pos, AudioSource src = null)
		{
			AudioManager.PlaySound(GetClip(), pos, UnityEngine.Random.Range(minVolume, maxVolume) * globalVolume, UnityEngine.Random.Range(minPitch, maxPitch), 1f, bypass: false, reverbZoneMix);
			if (broadcastToListeners)
			{
				AudioManager.PlayListenedSound(broadcastTag, pos, broadcastRadius);
			}
		}

		public void StopSound()
		{
			aud.Stop();
		}

		public void SetAudiosource(AudioSource a)
		{
			aud = a;
		}

		public void SetVolume(float v)
		{
			aud.volume = v;
		}

		public float GetCurrentVolume()
		{
			return aud.volume;
		}

		public void FadeSound(float target, float delta, bool autoStop = true)
		{
			if (aud == null)
			{
				Debug.LogError("Audio Clip " + name + " Is missing an audio source, for fading.");
				return;
			}
			aud.clip = clips[0];
			if (autoStop)
			{
				if (aud.volume == 0f && target == 0f)
				{
					aud.Stop();
				}
				else if (!aud.isPlaying)
				{
					aud.Play();
				}
			}
			aud.volume = Mathf.Lerp(aud.volume, target, delta);
		}

		public void FadeIn(float delta, bool autoStop = true)
		{
			if (aud == null)
			{
				Debug.LogError("Audio Clip " + name + " Is missing an audio source, for fading.");
				return;
			}
			aud.clip = clips[0];
			if (autoStop && !aud.isPlaying)
			{
				aud.Play();
			}
			aud.volume = Mathf.Lerp(aud.volume, maxVolume, delta);
		}
	}

	public float globalVolume = 1f;

	private AudioSource aud;

	public List<AudioGroup> groups;

	private Dictionary<string, AudioGroup> groupDictionary;

	private bool initialized;

	public void Initialize()
	{
		if (initialized)
		{
			return;
		}
		groupDictionary = new Dictionary<string, AudioGroup>();
		foreach (AudioGroup group in groups)
		{
			groupDictionary.Add(group.name, group);
			group.Initialize(this);
		}
		aud = GetComponent<AudioSource>();
		initialized = true;
	}

	private void Start()
	{
		Initialize();
	}

	public AudioGroup GetGroup(string s)
	{
		if (groupDictionary == null || !groupDictionary.ContainsKey(s))
		{
			return null;
		}
		return groupDictionary[s];
	}

	public void StopSound()
	{
		aud.Stop();
	}

	public void StopSound(string sound)
	{
		string[] array = sound.Split(':');
		GetGroup(array[0]).StopAudioSet(array[1]);
	}

	public void PlaySound(string sound)
	{
		if (HasSound(sound) && sound.Contains(':'))
		{
			string[] array = sound.Split(':');
			if (groupDictionary.ContainsKey(array[0]))
			{
				GetGroup(array[0]).PlayAudioSet(array[1]);
			}
		}
	}

	public void PlaySound(string sound, Vector3 pos)
	{
		if (HasSound(sound))
		{
			string[] array = sound.Split(':');
			GetGroup(array[0]).PlayAudioSetAtPoint(array[1], pos);
		}
	}

	public void FadeSound(string sound, float volume, float delta, bool autoStop = true)
	{
		if (HasSound(sound))
		{
			string[] array = sound.Split(':');
			GetGroup(array[0]).GetSet(array[1]).FadeSound(volume, delta, autoStop);
		}
	}

	public void FadeIn(string sound, float delta, bool autoStop = true)
	{
		if (HasSound(sound))
		{
			string[] array = sound.Split(':');
			GetGroup(array[0]).GetSet(array[1]).FadeIn(delta, autoStop);
		}
	}

	public bool HasSound(string sound)
	{
		if (groupDictionary == null)
		{
			return false;
		}
		if (!sound.Contains(':'))
		{
			return false;
		}
		string[] array = sound.Split(':');
		if (GetGroup(array[0]) == null)
		{
			return false;
		}
		if (GetGroup(array[0]).GetSet(array[1]) == null)
		{
			return false;
		}
		return true;
	}

	public AudioSet AddOrGetAudioSet(string group, string set, bool createAudioEmitter = false)
	{
		AudioGroup audioGroup2;
		if (!groupDictionary.ContainsKey(group))
		{
			AudioGroup audioGroup = new AudioGroup();
			audioGroup.name = group;
			groupDictionary.Add(group, audioGroup);
			groups.Add(audioGroup);
			audioGroup2 = audioGroup;
			audioGroup2.audioDictionary = new Dictionary<string, AudioSet>();
			audioGroup2.audioSets = new List<AudioSet>();
		}
		else
		{
			audioGroup2 = GetGroup(group);
		}
		AudioSet audioSet = audioGroup2.GetSet(set);
		if (audioSet == null)
		{
			audioSet = new AudioSet();
			audioSet.name = set;
			audioGroup2.audioSets.Add(audioSet);
			audioGroup2.audioDictionary.Add(set, audioSet);
			audioSet.clips = new List<AudioClip>();
			if (createAudioEmitter)
			{
				audioSet.aud = base.gameObject.AddComponent<AudioSource>();
			}
		}
		return audioSet;
	}
}
