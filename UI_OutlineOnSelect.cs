using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_OutlineOnSelect : MonoBehaviour, ISelectHandler, IEventSystemHandler, ISubmitHandler, IDeselectHandler
{
	private Outline outline;

	private Color outlineColor;

	public Color selectColor;

	public Color submitColor;

	public Color deselectColor;

	private void Start()
	{
		outline = GetComponent<Outline>();
		outlineColor = outline.effectColor;
	}

	private void Update()
	{
	}

	public void OnSelect(BaseEventData eventData)
	{
		outline.effectColor = selectColor;
	}

	public void OnSubmit(BaseEventData eventData)
	{
		outline.effectColor = submitColor;
	}

	public void OnDeselect(BaseEventData eventData)
	{
		outline.effectColor = deselectColor;
	}

	private void SetOutlineAlpha(float alpha)
	{
		if (!(outline == null))
		{
			Color effectColor = outline.effectColor;
			effectColor.a = alpha;
			outline.effectColor = effectColor;
		}
	}
}
