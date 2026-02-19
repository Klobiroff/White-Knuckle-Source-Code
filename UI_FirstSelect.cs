using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_FirstSelect : MonoBehaviour
{
	private Selectable button;

	public bool gamepadOnly;

	private void OnEnable()
	{
		button = GetComponent<Selectable>();
		if (gamepadOnly)
		{
			InputManager.IsGamepad();
		}
	}

	private void Update()
	{
		if (button.IsInteractable() && (!gamepadOnly || InputManager.IsGamepad()) && InputManager.GetVector("Navigate").Down)
		{
			if (EventSystem.current.currentSelectedGameObject == null)
			{
				button.Select();
			}
			else if (!EventSystem.current.currentSelectedGameObject.activeInHierarchy || !EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>().IsInteractable())
			{
				button.Select();
			}
		}
	}
}
