using UnityEngine;

public class UT_Highlight : MonoBehaviour
{
	public MeshRenderer meshRenderer;

	public bool active = true;

	private float highlightAmount;

	private void Update()
	{
		if (meshRenderer != null)
		{
			meshRenderer.material.SetFloat("_Shimmer", highlightAmount);
		}
		highlightAmount = Mathf.Lerp(highlightAmount, 0f, Time.deltaTime * 3f);
	}

	public void Highlight()
	{
		if (active)
		{
			highlightAmount = 10f;
		}
	}
}
