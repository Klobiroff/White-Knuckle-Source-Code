using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(5)]
public class Hand_Base : MonoBehaviour
{
	private bool climbing;

	[HideInInspector]
	public ENT_Player.Hand hand;

	public virtual bool CanClimb()
	{
		return true;
	}

	public virtual void SetClimbing(bool b)
	{
		climbing = b;
	}

	public virtual void LateUpdate()
	{
		ProcessCosmetics();
	}

	public virtual void ProcessCosmetics()
	{
		if (hand == null || hand.currentCosmetics == null || hand.currentCosmetics.Count <= 0)
		{
			return;
		}
		foreach (Cosmetic_HandItem currentCosmetic in hand.currentCosmetics)
		{
			Cosmetic_HandItem cosmetic = currentCosmetic;
			cosmetic.SpriteSwap(base.gameObject, hand);
			StartCoroutine(ReturnSprite());
			IEnumerator ReturnSprite()
			{
				yield return new WaitForEndOfFrame();
				cosmetic.ReturnSprites();
			}
		}
	}
}
