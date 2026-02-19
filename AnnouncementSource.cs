using UnityEngine;

public class AnnouncementSource : MonoBehaviour
{
	private AudioSource aud;

	public bool blockAnnouncements;

	public float reverbAdjust;

	private void OnEnable()
	{
		if (AnnouncementController.instance != null)
		{
			AnnouncementController.instance.AddAnnouncer(this);
		}
	}

	private void OnDisable()
	{
		if (AnnouncementController.instance != null)
		{
			AnnouncementController.instance.RemoveAnnouncer(this);
		}
	}

	private void Start()
	{
		aud = GetComponent<AudioSource>();
	}

	public void PlayAnnouncement(AudioClip clip, float volume = 1f, bool showSubtitle = true, bool force = false)
	{
		if ((!blockAnnouncements || force) && (!aud.isPlaying || force))
		{
			if (AnnouncementController.currentAnnouncerSource != null && AnnouncementController.currentAnnouncerSource != this)
			{
				AnnouncementController.currentAnnouncerSource.StopAnnouncement();
			}
			AnnouncementController.currentAnnouncerSource = this;
			aud.clip = clip;
			aud.Play();
			AudioManager.instance?.mixer?.SetFloat("AnnouncerReverb", reverbAdjust);
			if (showSubtitle)
			{
				CL_UIManager.ShowSubtitle(CL_LocalizationManager.currentLocalization.GetAnnouncementLine(clip.name));
			}
		}
	}

	public void ForceAnnouncementIfNotPlaying(AudioClip clip)
	{
		if (!aud.isPlaying)
		{
			ForceAnnouncement(clip);
		}
	}

	public void StopAnnouncement()
	{
		aud.Stop();
	}

	public void ForceAnnouncement(AudioClip clip)
	{
		aud.clip = clip;
		aud.Play();
		CL_UIManager.ShowSubtitle(CL_LocalizationManager.currentLocalization.GetAnnouncementLine(clip.name));
		AudioManager.instance?.mixer?.SetFloat("AnnouncerReverb", reverbAdjust);
	}

	public void StopAnnouncementSystem()
	{
		AnnouncementController.instance.active = false;
	}

	public void ResumeAnnouncementSystem()
	{
		AnnouncementController.instance.active = true;
	}
}
