using UnityEngine;

public class UT_MaterialController : MonoBehaviour
{
	private Material material;

	private void Start()
	{
		material = GetComponent<Renderer>().material;
	}

	private void Update()
	{
	}

	public void SetFloat(string f)
	{
		if (material == null)
		{
			material = GetComponent<Renderer>().material;
		}
		string[] array = f.Split(":");
		material.SetFloat(array[0], float.Parse(array[1]));
	}

	public void SetColor(string f)
	{
		if (material == null)
		{
			material = GetComponent<Renderer>().material;
		}
		string[] array = f.Split(":");
		if (array.Length <= 2)
		{
			Color color = Color.white;
			ColorUtility.TryParseHtmlString(array[1], out color);
			material.SetColor(array[0], color);
		}
		else
		{
			int num = int.Parse(array[0]);
			Material obj = GetComponent<Renderer>().materials[num];
			Color color2 = Color.white;
			ColorUtility.TryParseHtmlString(array[2], out color2);
			obj.SetColor(array[1], color2);
		}
	}
}
