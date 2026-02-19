using System;
using System.Collections.Generic;
using UnityEngine;

public class UT_Explosion : MonoBehaviour
{
	[Serializable]
	public class ExplosionEffect
	{
		public List<string> hitTags;

		public float distance;

		public float damage;

		public float force = 1f;

		public AnimationCurve forceCurve;
	}

	public LayerMask hitMask;

	public float damageMult = 1f;

	public float maxDistance = 5f;

	public List<ExplosionEffect> effects;

	public string damageType = "explosion";

	private void Start()
	{
		Collider[] array = Physics.OverlapSphere(base.transform.position, maxDistance, hitMask);
		if (array.Length == 0)
		{
			return;
		}
		for (int i = 0; i < array.Length; i++)
		{
			ObjectTagger component = array[i].GetComponent<ObjectTagger>();
			GameEntity gameEntity = GameEntity.GetGameEntity(array[i].gameObject);
			float num = Vector3.Distance(base.transform.position, array[i].transform.position);
			if (!(component != null))
			{
				continue;
			}
			foreach (ExplosionEffect effect in effects)
			{
				if (component.HasTagInList(effect.hitTags.ToArray()))
				{
					if (num > effect.distance)
					{
						break;
					}
					if (gameEntity != null)
					{
						gameEntity.Damage(effect.damage * damageMult, damageType);
						float num2 = effect.forceCurve.Evaluate(num / effect.distance);
						gameEntity.AddForce((gameEntity.transform.position - base.transform.position).normalized * (effect.force * num2));
						break;
					}
					array[i].gameObject.GetComponent<Damageable>()?.Damage(effect.damage * damageMult, damageType);
				}
			}
		}
	}
}
