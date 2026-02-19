using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_PressButtonOnInput : MonoBehaviour
{
	public string input;

	private Button button;

	public bool disableButtonIfGamepad;

	public Selectable requiredParentSelected;

	private bool wasInteractable;

	public bool assumeInteractable;

	private void Start()
	{
		button = GetComponent<Button>();
		wasInteractable = button.interactable;
	}

	private void Update()
	{
		bool flag = true;
		if (button.interactable)
		{
			flag = true;
		}
		if (disableButtonIfGamepad && InputManager.IsGamepad() && !button.interactable)
		{
			button.interactable = wasInteractable;
		}
		if (assumeInteractable)
		{
			button.interactable = true;
			flag = true;
		}
		bool flag2 = true;
		if (requiredParentSelected != null && EventSystem.current.currentSelectedGameObject != requiredParentSelected.gameObject)
		{
			flag2 = false;
		}
		if (button.IsInteractable() && InputManager.GetButton(input).Down && flag2)
		{
			button.onClick.Invoke();
		}
		if (disableButtonIfGamepad && InputManager.IsGamepad())
		{
			wasInteractable = button.interactable;
			button.interactable = false;
		}
		else if (wasInteractable && button.interactable && flag)
		{
			button.interactable = true;
		}
	}
}
