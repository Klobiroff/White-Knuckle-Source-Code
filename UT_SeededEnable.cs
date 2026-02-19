using UnityEngine;

public class UT_SeededEnable : MonoBehaviour
{
	private void OnEnable()
	{
		CheckStatus();
	}

	public void CheckStatus()
	{
		if (!WorldLoader.customSeed)
		{
			base.gameObject.SetActive(value: false);
		}
	}
}
