using UnityEngine;

public class UT_Skybox : MonoBehaviour
{
	private void Start()
	{
		base.transform.parent = null;
		WorldLoader.SkyboxManager.AddSkybox(base.gameObject);
	}
}
