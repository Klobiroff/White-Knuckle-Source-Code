using TMPro;
using UnityEngine;

public class UT_RoachTextCounter : MonoBehaviour
{
	private TMP_Text text;

	private int lastRoaches;

	public string append = "";

	private void Start()
	{
		text = GetComponent<TMP_Text>();
		text.text = append + CL_GameManager.roaches;
	}

	private void Update()
	{
		if (CL_GameManager.roaches != lastRoaches)
		{
			text.text = append + CL_GameManager.roaches;
			lastRoaches = CL_GameManager.roaches;
		}
	}
}
