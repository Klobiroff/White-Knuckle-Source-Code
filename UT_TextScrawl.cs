using System.Collections;
using Febucci.UI.Core;
using UnityEngine;

public class UT_TextScrawl : MonoBehaviour
{
	public TypewriterCore typewriter;

	public AudioClip typeSound;

	private AudioSource aud;

	private bool typing;

	private UI_DMTextAnim dMTextAnim;

	private void Start()
	{
		aud = GetComponent<AudioSource>();
		typewriter = GetComponent<TypewriterCore>();
		if (typewriter != null)
		{
			typewriter.onCharacterVisible.AddListener(PlayTypeSound);
			typewriter.ShowText("");
		}
		dMTextAnim = GetComponent<UI_DMTextAnim>();
	}

	private void OnEnable()
	{
		if (typewriter != null)
		{
			typewriter.ShowText("");
		}
	}

	public void ShowText(string s)
	{
		if (!(base.gameObject == null) && !(this == null) && s != null)
		{
			s = UI_TextHints.GetHintText(s);
			dMTextAnim?.ParseAndApply();
			if (typewriter != null)
			{
				typewriter.StopDisappearingText();
				typewriter.ShowText(s);
				typewriter.StartShowingText();
			}
			typing = true;
			StopAllCoroutines();
		}
	}

	public void HideText()
	{
		typewriter.StartDisappearingText();
	}

	private void Update()
	{
		if (typewriter != null && !typewriter.isShowingText && typing)
		{
			typing = false;
			StartCoroutine(DisappearWait());
		}
	}

	private IEnumerator DisappearWait()
	{
		yield return new WaitForSeconds(3f);
		typewriter.StartDisappearingText();
	}

	public void PlayTypeSound(char c)
	{
		if (!(aud == null) && !(typeSound == null))
		{
			aud.clip = typeSound;
			aud.Play();
		}
	}
}
