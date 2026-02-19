using Drawing;
using UnityEngine;

public class UT_ChildArray : MonoBehaviourGizmos
{
	public Vector3 localArrayDirection;

	public float offset = 1f;

	public bool centered = true;

	private void Update()
	{
		if (base.transform.childCount != 0)
		{
			float num = (float)base.transform.childCount / 2f;
			for (int i = 0; i < base.transform.childCount; i++)
			{
				float num2 = (float)i + 0.5f;
				base.transform.GetChild(i).localPosition = localArrayDirection * num2 * offset - localArrayDirection * num * offset;
			}
		}
	}

	public override void DrawGizmos()
	{
		if (centered)
		{
			Draw.Arrow(base.transform.position, base.transform.position + base.transform.TransformDirection(localArrayDirection));
		}
		else
		{
			Draw.Arrow(base.transform.position - base.transform.TransformDirection(localArrayDirection), base.transform.position + base.transform.TransformDirection(localArrayDirection));
		}
	}
}
