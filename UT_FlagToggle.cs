using UnityEngine;

public class UT_FlagToggle : MonoBehaviour
{
	public string flag;

	public bool hideIfTrue;

	private void OnEnable()
	{
		if (hideIfTrue)
		{
			base.gameObject.SetActive(!CL_GameManager.HasActiveFlag(flag));
		}
		else
		{
			base.gameObject.SetActive(CL_GameManager.HasActiveFlag(flag));
		}
	}
}
