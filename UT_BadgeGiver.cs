using UnityEngine;

public class UT_BadgeGiver : MonoBehaviour
{
	public Sprite badgeSprite;

	[TextArea]
	public string badgeText;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void ShowBadge()
	{
		UI_Badge.GetBadge(badgeSprite, badgeText);
	}
}
