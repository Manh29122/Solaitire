using UnityEngine;

/// Singleton phát SFX. Gán audio clips trong Inspector.
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Clips")]
    public AudioClip dealClip;       // Khi deal lá từ Stockpile
    public AudioClip dropClip;       // Khi thả lá thành công
    public AudioClip flipClip;       // Khi lật lá tableau
    public AudioClip invalidClip;    // Khi thả lá không hợp lệ (snap back)
    public AudioClip winClip;        // Khi thắng

    [Range(0f, 1f)] public float volume = 0.7f;

    private AudioSource _src;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _src = GetComponent<AudioSource>();
        if (_src == null) _src = gameObject.AddComponent<AudioSource>();
        _src.playOnAwake = false;
    }

    public void PlayDeal()    => Play(dealClip);
    public void PlayDrop()    => Play(dropClip);
    public void PlayFlip()    => Play(flipClip);
    public void PlayInvalid() => Play(invalidClip);
    public void PlayWin()     => Play(winClip);

    private void Play(AudioClip clip)
    {
        if (clip == null || _src == null) return;
        _src.PlayOneShot(clip, volume);
    }
}
