using UnityEngine;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

public class EyeStats : MonoBehaviour
{
    private AudioSource audioSource;
    public AudioClip[] hurtSounds;
    public AudioClip deathSound;
    public Health health;
    public Rigidbody rb;

    private void Start()
    {
        health.OnTakeDamage += TakeDamage;
        health.OnDeath += Die;
        audioSource = GetComponent<AudioSource>();
    }


    private void TakeDamage(int damage)
    {
        if (!audioSource.isPlaying)
        {
            //audioSource.PlayOneShot(hurtSound);
            audioSource.PlayOneShot(hurtSounds[Random.Range(0, hurtSounds.Length)], 0.5f);
        }
    }

    private void Die(Vector3 position)
    {
        audioSource.PlayOneShot(deathSound);
        Vector3 backwardDirection = -transform.forward;
        
        backwardDirection.y += 0.2f;
        backwardDirection.Normalize();
        rb.AddForce(backwardDirection * 200, ForceMode.VelocityChange);
        Destroy(gameObject, 2.5f);
    }
}

