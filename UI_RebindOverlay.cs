using UnityEngine;

public class UI_RebindOverlay : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
		_ = InputManager.GetButton("Cancel").Up;
	}
}
