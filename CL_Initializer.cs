using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-2000)]
public class CL_Initializer : MonoBehaviour
{
	private void Awake()
	{
		StartCoroutine(AwaitLoad());
	}

	private IEnumerator AwaitLoad()
	{
		ResourceRequest r = Resources.LoadAsync<WKAssetDatabase>("WK_AssetDatabase");
		while (!r.isDone)
		{
			yield return null;
			if ((double)r.progress > 0.9)
			{
				break;
			}
		}
		CL_AssetManager.InitializeAssetManager();
	}
}
