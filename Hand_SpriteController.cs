using UnityEngine;

public class Hand_SpriteController : MonoBehaviour
{
	private SpriteRenderer sprite;

	public bool allowGlobalMaterialAssignments = true;

	public string spriteName;

	private void OnEnable()
	{
		sprite = base.gameObject.GetComponent<SpriteRenderer>();
	}

	private void Update()
	{
	}

	public void SetColor(Color c)
	{
		if (!(sprite == null))
		{
			c.a = sprite.color.a;
			sprite.color = c;
		}
	}
}
