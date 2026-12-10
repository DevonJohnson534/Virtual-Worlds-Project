using UnityEngine;
using VirtualWorlds.FSM;

public class EyeStats : MonoBehaviour
{
    private AudioSource audioSource;
    private Eyeball eyeball;
    public AudioClip[] hurtSounds;
    public AudioClip deathSound;
    public Health health;

    public ParticleSystem damageParticles;
	 public ParticleSystem explodeParticles;


	private void Start()
   {
        health.OnTakeDamage += TakeDamage;
        health.OnDeath += Die;
        audioSource = GetComponent<AudioSource>();
		  eyeball = GetComponentInParent<Eyeball>();

	}


    private void TakeDamage(int damage)
    {
		  damageParticles.Play();
		  if (!audioSource.isPlaying)
        {
            //audioSource.PlayOneShot(hurtSound);
            audioSource.PlayOneShot(hurtSounds[Random.Range(0, hurtSounds.Length)], 0.5f);
        }
        eyeball.forcePlayerDetection();

	 }

    private void Die(Vector3 position)
    {
        audioSource.PlayOneShot(deathSound);

        transform.parent.GetComponent<Eyeball>().enabled = false;
        transform.Find("eyeball").gameObject.SetActive(false);
		  explodeParticles.Play();
		  Destroy(transform.parent.gameObject,2);
    }
}

