using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UT_ButtonAudio : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, ISelectHandler
{
	public bool onSubmit;

	public AudioClip clickSound;

	public AudioClip hoverSound;

	[Range(0f, 1f)]
	public float volume = 1f;

	private Button button;

	private void Awake()
	{
		button = GetComponent<Button>();
		if (onSubmit)
		{
			button.onClick.AddListener(OnSubmit);
		}
	}

	public void OnSubmit()
	{
		if (!(button == null) && button.IsInteractable())
		{
			AudioManager.PlayUISound(clickSound, volume);
		}
	}

	public void OnPointerClick(PointerEventData pointerEventData)
	{
		if (!onSubmit && !(button == null) && button.IsInteractable())
		{
			AudioManager.PlayUISound(clickSound, volume);
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (!(button == null) && button.IsInteractable())
		{
			AudioManager.PlayUISound(hoverSound, volume);
		}
	}

	public void OnSelect(BaseEventData eventData)
	{
		if (onSubmit && !(button == null) && button.IsInteractable())
		{
			AudioManager.PlayUISound(hoverSound, volume);
		}
	}
}
