using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip playerShoot;
    [SerializeField] private AudioClip enemyShoot;
    [SerializeField] private AudioClip enemyExplosion;
    [SerializeField] private AudioClip playerExplosion;
    [SerializeField] private AudioClip playerDamage;
    [SerializeField] private AudioClip playerDash;
    [SerializeField] private AudioClip buttonClick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayPlayerShoot() => PlaySound(playerShoot);

    public void PlayEnemyShoot() => PlaySound(enemyShoot);

    public void PlayEnemyExplosion() => PlaySound(enemyExplosion);

    public void PlayPlayerExplosion() => PlaySound(playerExplosion);

    public void PlayPlayerDamage() => PlaySound(playerDamage);

    public void PlayPlayerDash() => PlaySound(playerDash);

    public void PlayButtonClick() => PlaySound(buttonClick);

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        if (musicSource.clip == clip && musicSource.isPlaying)
            return;

        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}