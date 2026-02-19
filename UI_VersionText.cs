using TMPro;
using UnityEngine;

public class UI_VersionText : MonoBehaviour
{
	public string append;

	private void Awake()
	{
		string text = "[" + Application.productName.ToLower() + "-" + Application.version + "] " + append;
		text += " [steam]";
		GetComponent<TMP_Text>().text = text;
	}
}
