using UnityEngine;

public interface Damageable
{
	bool Damage(float damage, string type);

	GameObject GetGameObject();
}
