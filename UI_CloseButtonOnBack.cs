using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UI_CloseButtonOnBack : MonoBehaviour
{
	private Button button;

	private bool active;

	private void Start()
	{
		button = GetComponent<Button>();
	}

	private void OnEnable()
	{
		StartCoroutine(FrameWait());
		IEnumerator FrameWait()
		{
			yield return new WaitForSecondsRealtime(0.1f);
			active = true;
		}
	}

	private void OnDisable()
	{
		active = false;
	}

	private void Update()
	{
		if (active && button.IsInteractable() && InputManager.GetButton("UIBackButton").Down)
		{
			button.onClick.Invoke();
		}
	}
}
