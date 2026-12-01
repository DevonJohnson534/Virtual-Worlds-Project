using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Audio;

public class HpPickup : MonoBehaviour
{
	public int healAmount;
	public AudioClip healSound;

	private AudioSource audioSource;
	public void Start()
	{
		audioSource = GetComponent<AudioSource>();
	}
	public void OnTriggerEnter(Collider other)
	{
		Health health;
		PlayerHUD hud;
		if (other.gameObject.TryGetComponent<Health>(out health) && other.gameObject.TryGetComponent<PlayerHUD>(out hud))
		{
			if (health.CurrentHealth < health.MaxHealth)
			{
				health.heal(healAmount);
				hud.UpdateHealthBar(health.CurrentHealth, health.MaxHealth, true);
				audioSource.PlayOneShot(healSound);

				Destroy(gameObject,2f);
				this.GetComponent<MeshRenderer>().enabled = false;
				this.enabled = false;
			}
		}
	}
}
