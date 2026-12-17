
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class RandomDeathSound : MonoBehaviour
{
    [Header("Death Sounds")]
    [SerializeField] private AudioClip[] deathSounds = new AudioClip[6];

    [Header("Audio Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = volume;
    }

    private void Start()
    {
        PlayRandomDeathSound();
    }

    private void PlayRandomDeathSound()
    {
        if (deathSounds == null || deathSounds.Length != 8)
        {
            Debug.LogError(
                "RandomDeathSound: Assign exactly 6 death sounds!",
                this
            );
            return;
        }

        int randomIndex = Random.Range(0, deathSounds.Length);

        AudioClip selectedSound = deathSounds[randomIndex];

        if (selectedSound == null)
        {
            Debug.LogError(
                "RandomDeathSound: Selected audio clip is missing!",
                this
            );
            return;
        }

        audioSource.PlayOneShot(selectedSound, volume);

        Debug.Log(
            "Selected death sound: " + selectedSound.name
        );
    }
}
