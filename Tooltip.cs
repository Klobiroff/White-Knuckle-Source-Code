using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class Tooltip : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[TextArea]
	public string tip;

	private float timeToWait = 0.5f;

	private bool isShowing;

	public Vector2 offset;

	public void OnPointerEnter(PointerEventData eventData)
	{
		StopAllCoroutines();
		StartCoroutine(StartTimer());
		isShowing = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		StopAllCoroutines();
		Tooltip_Manager.OnMouseLoseFocus();
		isShowing = false;
	}

	private void OnDisable()
	{
		if (isShowing)
		{
			StopAllCoroutines();
			Tooltip_Manager.OnMouseLoseFocus();
		}
	}

	private void ShowMessage()
	{
		Tooltip_Manager.OnMouseHover(tip, OS_Manager.mouseRealPosition + offset);
	}

	private IEnumerator StartTimer()
	{
		yield return new WaitForSeconds(timeToWait);
		ShowMessage();
	}
}
