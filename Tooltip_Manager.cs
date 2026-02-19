using System;
using TMPro;
using UnityEngine;

public class Tooltip_Manager : MonoBehaviour
{
	public TMP_Text tipText;

	public RectTransform tipWindow;

	public static Action<string, Vector2> OnMouseHover;

	public static Action OnMouseLoseFocus;

	private void OnEnable()
	{
		OnMouseHover = (Action<string, Vector2>)Delegate.Combine(OnMouseHover, new Action<string, Vector2>(ShowTip));
		OnMouseLoseFocus = (Action)Delegate.Combine(OnMouseLoseFocus, new Action(HideTip));
	}

	private void OnDisable()
	{
		OnMouseHover = (Action<string, Vector2>)Delegate.Remove(OnMouseHover, new Action<string, Vector2>(ShowTip));
		OnMouseLoseFocus = (Action)Delegate.Remove(OnMouseLoseFocus, new Action(HideTip));
	}

	private void Start()
	{
		tipText.text = null;
		tipWindow.gameObject.SetActive(value: false);
	}

	private void ShowTip(string tip, Vector2 mousePos)
	{
		tipText.text = tip;
		tipWindow.sizeDelta = new Vector2((tipText.preferredWidth > 200f) ? 200f : (tipText.preferredWidth + 6f), tipText.preferredHeight + 5f);
		tipWindow.gameObject.SetActive(value: true);
		Vector3 position = new Vector2(mousePos.x, mousePos.y);
		if (OS_Manager.mousePosition.x < tipWindow.sizeDelta.x / 2f)
		{
			position.x += tipWindow.sizeDelta.x / 2f;
		}
		if (OS_Manager.mousePosition.x > 512f - tipWindow.sizeDelta.x / 2f)
		{
			position.x -= tipWindow.sizeDelta.x / 2f;
		}
		if (OS_Manager.mousePosition.y < tipWindow.sizeDelta.y / 2f)
		{
			position.y += tipWindow.sizeDelta.y / 2f;
		}
		if (OS_Manager.mousePosition.y > 344f - tipWindow.sizeDelta.y / 2f)
		{
			position.y -= tipWindow.sizeDelta.y / 2f;
		}
		tipWindow.transform.position = position;
	}

	private void HideTip()
	{
		tipText.text = null;
		tipWindow.gameObject.SetActive(value: false);
	}
}
