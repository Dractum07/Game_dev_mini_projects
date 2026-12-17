using System.Collections;
using UnityEngine;

// OBSERVER PATTERN - Observer (sound).
// Plays the player-hit sound when PlayerHealth announces OnPlayerDamaged,
// and gunshots when any Gun announces OnGunFired.
// Footsteps and enemy gunshots still call PlaySFX directly (simple one-to-one calls).
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Subject to observe")]
    public PlayerHealth playerHealth;

    [Header("Clips")]
    public AudioClip playerHitSFX;

    void Awake()
    {
        instance = this;
    }

    void OnEnable()
    {
        playerHealth.OnPlayerDamaged += HandlePlayerDamaged;
        Gun.OnGunFired += PlaySFX;
    }

    void OnDisable()
    {
        playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
        Gun.OnGunFired -= PlaySFX;
    }

    void HandlePlayerDamaged(int damage)
    {
        PlaySFX(playerHitSFX);
    }

    public void PlaySFX(AudioClip audioClip, float volume = 1f)
    {
        // A missing clip (not assigned in the Inspector) is skipped instead of throwing an error
        if (audioClip == null) return;

        StartCoroutine(PlaySFXCoroutine(audioClip, volume));
    }

    IEnumerator PlaySFXCoroutine(AudioClip audioClip, float volume)
    {
        // Add a temporary AudioSource, play the clip, then remove the source again
        AudioSource audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        audioSource.Play();

        yield return new WaitForSeconds(audioClip.length * 2);

        Destroy(audioSource);
    }
}
