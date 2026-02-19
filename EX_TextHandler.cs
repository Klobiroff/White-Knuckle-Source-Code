using TMPro;
using UnityEngine;

public class EX_TextHandler : MonoBehaviour
{
	public TextMeshProUGUI text;

	private void Start()
	{
	}

	private void Update()
	{
		Debug.Log(TMP_TextUtilities.FindIntersectingWord(text, Input.mousePosition, Camera.main));
	}
}
