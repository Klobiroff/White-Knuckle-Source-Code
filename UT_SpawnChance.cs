using Drawing;
using UnityEngine;

[DisallowMultipleComponent]
public class UT_SpawnChance : MonoBehaviourGizmos
{
	public SpawnTable.SpawnSettings spawnSettings;

	private void Start()
	{
		if (!spawnSettings.RandomCheck())
		{
			base.gameObject.SetActive(value: false);
		}
	}

	public override void DrawGizmos()
	{
		if (GizmoContext.InSelection(this) || DebugCore.showSpawnChances)
		{
			bool num = GetComponent<Item_Object>();
			Color color = Color.green;
			if (!num)
			{
				ColorUtility.TryParseHtmlString("#87a132", out color);
			}
			Draw.Label2D(base.transform.position + -Camera.current.transform.up * 0.5f, $"{spawnSettings.spawnChance * 100f}%", 16f, LabelAlignment.TopCenter, color);
		}
	}
}
