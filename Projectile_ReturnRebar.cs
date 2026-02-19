using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Projectile_ReturnRebar : Projectile
{
	public bool returning;

	private bool hasHitSurface;

	public float returnSpeed = 10f;

	public float returnRotate = 2f;

	public float returnHitForce = 1f;

	public float returnHitUpForce = 1f;

	public Item_Object returnItem;

	public GameObject recoveryRootObject;

	public GameObject recoveryPrimeRootObject;

	public GameObject hitRootObject;

	public UnityEvent eventOnHit;

	public UnityEvent eventOnReturn;

	public Sprite interactSprite;

	public List<AudioClip> recallSound;

	public List<AudioClip> recoverySound;

	public AudioSource loopAudio;

	private int returningToHand;

	private UT_SoftParent softParent;

	private static bool hasBeenGrabbedThisFrame;

	private void Awake()
	{
		softParent = GetComponent<UT_SoftParent>();
	}

	public override void Update()
	{
		ProjectilePhysics();
		ReturnUpdate();
		loopAudio.volume = Mathf.Lerp(loopAudio.volume, Mathf.Clamp01(velocity.magnitude), Time.deltaTime * 5f);
	}

	private void LateUpdate()
	{
		hasBeenGrabbedThisFrame = false;
	}

	public override void ProjectilePhysics()
	{
		if (!hasHitSurface)
		{
			base.ProjectilePhysics();
		}
	}

	private void ReturnUpdate()
	{
		ENT_Player playerObject = ENT_Player.playerObject;
		float num = Vector3.Distance(playerObject.transform.position, base.transform.position);
		float num2 = Vector3.Dot((playerObject.transform.position - base.transform.position).normalized, Vector3.up);
		if (!returning && (hasHitSurface || timer > 2f) && (num > 8f || playerObject.IsCrouching() || ((double)num2 > 0.8 && num > 4f)))
		{
			if (Vector3.Dot(ENT_Player.playerObject.camTransform.forward, (base.transform.position - ENT_Player.playerObject.camTransform.position).normalized) > 0.95f)
			{
				bool flag = false;
				ENT_Player.Hand[] hands = ENT_Player.playerObject.hands;
				foreach (ENT_Player.Hand hand in hands)
				{
					if (!hand.IsFree() || hasBeenGrabbedThisFrame)
					{
						continue;
					}
					flag = true;
					hand.ShowCustomInteractionSprite(interactSprite, 0.05f);
					if (InputManager.GetButton(hand.fireButton).Up)
					{
						hasBeenGrabbedThisFrame = true;
						StartReturn();
						returningToHand = hand.id;
						recoveryRootObject.gameObject.SetActive(value: false);
						recoveryPrimeRootObject.gameObject.SetActive(value: false);
						return;
					}
					if (InputManager.GetButton(hand.fireButton).Pressed)
					{
						if (!recoveryPrimeRootObject.gameObject.activeSelf)
						{
							recoveryPrimeRootObject.gameObject.SetActive(value: true);
						}
						CL_CameraControl.Shake(0.03f * Time.deltaTime);
					}
				}
				if (flag && !recoveryRootObject.gameObject.activeSelf)
				{
					recoveryRootObject.gameObject.SetActive(value: true);
				}
			}
			else if (recoveryRootObject.gameObject.activeSelf)
			{
				recoveryRootObject.gameObject.SetActive(value: false);
				recoveryPrimeRootObject.gameObject.SetActive(value: false);
			}
		}
		else if (recoveryRootObject.gameObject.activeSelf)
		{
			recoveryRootObject.gameObject.SetActive(value: false);
			recoveryPrimeRootObject.gameObject.SetActive(value: false);
		}
		if (!returning && num > 100f)
		{
			StartReturn();
			returningToHand = 0;
			recoveryRootObject.gameObject.SetActive(value: false);
			recoveryPrimeRootObject.gameObject.SetActive(value: false);
		}
		else
		{
			if (!returning)
			{
				return;
			}
			velocity = Vector3.Lerp(velocity.normalized, (ENT_Player.playerObject.transform.position - base.transform.position).normalized, Time.deltaTime * returnRotate).normalized * returnSpeed;
			if (returning && num < 1.5f)
			{
				AudioManager.PlaySound(recoverySound[Random.Range(0, recoverySound.Count)], base.transform.position);
				if (playerObject.IsGrounded() || playerObject.IsCrouching())
				{
					playerObject.AddForce((velocity.normalized * returnHitForce + Vector3.up * returnHitUpForce) * 0.3f, "returnrebar");
				}
				else
				{
					playerObject.AddForce(velocity.normalized * returnHitForce + Vector3.up * returnHitUpForce, "returnrebar");
				}
				Item clone = returnItem.itemData.GetClone();
				clone.bagPosition = new Vector3(0f, 0f, 1f) + Random.insideUnitSphere * 0.01f;
				clone.bagRotation = Quaternion.LookRotation(clone.upDirection);
				if (playerObject.hands[returningToHand].interactState == ENT_Player.InteractType.hanging)
				{
					Inventory.instance.AddItemToInventoryCenter(clone);
				}
				else
				{
					playerObject.hands[returningToHand].DropHand();
					Inventory.instance.AddItemToHand(clone, returningToHand);
				}
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void StartReturn()
	{
		velocity = -base.transform.forward * returnSpeed;
		hasHitSurface = false;
		returning = true;
		recoveryRootObject.gameObject.SetActive(value: false);
		recoveryPrimeRootObject.gameObject.SetActive(value: false);
		AudioManager.PlaySound(recallSound[Random.Range(0, recallSound.Count)], base.transform.position, 0.5f, 1f, 0.5f);
		hitRootObject.SetActive(value: false);
		softParent.ClearParent();
	}

	internal override void OnCollisionHit(RaycastHit hit, ObjectTagger tagger, bool hasHitThis, bool hasKilled = false)
	{
		if (!hasHitSurface)
		{
			base.OnCollisionHit(hit, tagger, hasHitThis, hasKilled);
		}
	}

	internal override bool RicochetCheck(RaycastHit hit)
	{
		if (Vector3.Angle(velocity, -hit.normal) > bounceAngle || returning)
		{
			velocity = Vector3.Reflect(velocity, -hit.normal) * 0.8f * bounceDampen;
			if (reflectSound != null && reflectSound.Count > 0)
			{
				AudioSource.PlayClipAtPoint(reflectSound[Random.Range(0, reflectSound.Count)], hit.point, 1f);
			}
			bounces++;
			if (maxBounces != 0 && maxBounces <= bounces && !useHitEffects && !destroyOnHit)
			{
				velocity = Vector3.zero;
				stopped = true;
			}
			OnRichochet();
			return true;
		}
		return false;
	}

	internal override void CreateHitEffect(RaycastHit hit, HitEffect effect)
	{
		if (!returning && !hasHitSurface)
		{
			if (hitSound != null && hitSound.Count > 0)
			{
				AudioManager.PlaySound(hitSound[Random.Range(0, hitSound.Count)], base.transform.position);
			}
			base.transform.localScale = Vector3.one;
			hasHitSurface = true;
			velocity = Vector3.zero;
			hitRootObject.SetActive(value: true);
			softParent.Initialize(hit.collider.transform);
		}
	}
}
