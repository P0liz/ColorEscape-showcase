using UnityEngine;
using UnityEngine.Audio;

public class FootstepHandler : MonoBehaviour
{
    private AudioSource audioSource;
    private AudioClip[] footstepClips;
    public AudioMixer mixer;

    [Header("Settings")]
    public bool isPlayer = false;
    public float baseVolume = 0.4f;
    public float volumeVariance = 0.05f;
    public float basePitch = 1.0f;
    public float pitchVariance = 0.1f;

    [Header("Priority System (Ducking)")]
    private static float lastEnemyStepTime = -1f;
    private const float DUCKING_DURATION = 0.4f;
    private const float DUCKING_MULTIPLIER = 0.4f; // Reduces player volume to 40% when an enemy recently stepped

    /// <summary>
    /// Configures the AudioSource for footstep playback with spatial settings and mixer routing.
    /// </summary>
    /// <param name="source">The AudioSource component to use for playback</param>
    /// <param name="clips">Array of footstep sound clips to randomly select from</param>
    public void Initialize(AudioSource source, AudioClip[] clips)
    {
        audioSource = source;
        footstepClips = clips;

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = isPlayer ? 0f : 1f; // 2D for player, 3D for enemies

        if (mixer != null)
        {
            var groups = mixer.FindMatchingGroups("Effects");
            if (groups.Length > 0) audioSource.outputAudioMixerGroup = groups[0];
        }
    }

    /// <summary>
    /// Plays a random footstep sound with pitch/volume variance.
    /// Implements audio ducking: player footsteps are quieter when an enemy recently stepped.
    /// This helps players locate nearby enemies by sound priority.
    /// </summary>
    public void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0 || audioSource == null) return;

        float currentVolume = baseVolume;

        if (isPlayer)
        {
            // Duck player footsteps when an enemy recently stepped
            if (Time.time - lastEnemyStepTime < DUCKING_DURATION)
                currentVolume *= DUCKING_MULTIPLIER;
        }
        else
        {
            lastEnemyStepTime = Time.time;
        }

        int index = Random.Range(0, footstepClips.Length);
        audioSource.pitch = basePitch + Random.Range(-pitchVariance, pitchVariance);
        float finalVolume = Mathf.Max(0, currentVolume - Random.Range(0, volumeVariance));


        audioSource.PlayOneShot(footstepClips[index], finalVolume);
    }
}
