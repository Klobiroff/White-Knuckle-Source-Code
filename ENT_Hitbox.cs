using UnityEngine;

public class ENT_Hitbox : MonoBehaviour, Damageable
{
	public GameEntity entity;

	public virtual bool Damage(float amount, string type)
	{
		Debug.Log("Damaging! " + entity);
		return entity.Damage(amount, type);
	}

	public GameObject GetGameObject()
	{
		return entity.gameObject;
	}

	public GameEntity GetEntity()
	{
		return entity;
	}
}
