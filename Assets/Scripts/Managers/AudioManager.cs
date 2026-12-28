using UnityEngine;
using UnityEngine.Assertions;

[RequireComponent(typeof(SpriteRenderer))]
public class AudioManager : PersistentSingleton<AudioManager>
{
    [SerializeField]
    private AudioSource audioSource;
    [SerializeField]
    private AudioSource effectsSource;

    #region amibientClips
    [SerializeField]
    private AudioClip levelStartedSound;
    [SerializeField]
    private AudioClip playerForceedEngineSound;
    [SerializeField]
    private AudioClip playerStoppedEngineSound;
    #endregion

    #region fxClips
    [SerializeField]
    private AudioClip scoreUpSound;
    [SerializeField]
    private AudioClip tankHitSound;
    [SerializeField]
    private AudioClip environmentHitSound;
    [SerializeField]
    private AudioClip targetSound;
    [SerializeField]
    private AudioClip iceSound;
    [SerializeField]
    private AudioClip shootSound;
    [SerializeField]
    private AudioClip enemyExplosionSound;
    [SerializeField]
    private AudioClip liveTakenSound;
    [SerializeField]
    private AudioClip playerExplosionSound;
    [SerializeField]
    private AudioClip bonusAppearanceSound;
    [SerializeField]
    private AudioClip bonusTakenSound;
    [SerializeField]
    private AudioClip pauseSound;
    #endregion

    public enum AudioClipType
    {
        None,
        LevelStarted,
        PlayerForceedEngine,
        PlayerStoppedEngine,
        ScoreUp,
        TankHit,
        EnvironmentHit,
        TargetHit,
        Ice,
        Shoot,
        EnemyExplosion,
        LiveTaken,
        PlayerExplosion,
        BonusAppearance,
        BonusTaken,
        Pause,
    };

    public void PlayAmibientClip(AudioClipType type, bool loop)
    {
        if (type == AudioClipType.None)
        {
            if (audioSource.clip != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }
            audioSource.loop = false;
            return;
        }

        AudioClip newClip = GetClipByType(type);
        if (newClip == null)
            return;

        if (newClip == audioSource.clip && audioSource.isPlaying && audioSource.loop == loop)
            return;

        audioSource.clip = newClip;
        audioSource.loop = loop;
        audioSource.Play();
    }

    public void PlayFxClip(AudioClipType type)
    {
        if (type == AudioClipType.None)
            return;

        AudioClip newClip = GetClipByType(type);
        if (newClip == null)
            return;

        effectsSource.PlayOneShot(newClip);
    }

    protected override void Awake()
    {
        Assert.IsNotNull(audioSource);
        Assert.IsNotNull(effectsSource);

        Assert.IsNotNull(levelStartedSound);
        Assert.IsNotNull(playerForceedEngineSound);
        Assert.IsNotNull(playerStoppedEngineSound);

        Assert.IsNotNull(scoreUpSound);
        Assert.IsNotNull(tankHitSound);
        Assert.IsNotNull(environmentHitSound);
        Assert.IsNotNull(targetSound);
        Assert.IsNotNull(iceSound);
        Assert.IsNotNull(shootSound);
        Assert.IsNotNull(enemyExplosionSound);
        Assert.IsNotNull(liveTakenSound);
        Assert.IsNotNull(playerExplosionSound);
        Assert.IsNotNull(bonusAppearanceSound);
        Assert.IsNotNull(bonusTakenSound);
        Assert.IsNotNull(pauseSound);

        base.Awake();
    }

    private void PlayerClip(AudioSource audioSource, AudioClipType type)
    {
        if (audioSource == null)
            return;

        AudioClip newClip = GetClipByType(type);
        if (newClip == audioSource.clip)
            return;

        audioSource.loop = false;
        audioSource.clip = newClip;
        audioSource.Play();
    }

    private AudioClip GetClipByType(AudioClipType type)
    {
        switch (type)
        {
            case AudioClipType.None:
                return null;
            case AudioClipType.LevelStarted:
                return levelStartedSound;
            case AudioClipType.PlayerForceedEngine:
                return playerForceedEngineSound;
            case AudioClipType.PlayerStoppedEngine:
                return playerStoppedEngineSound;
            case AudioClipType.ScoreUp:
                return scoreUpSound;
            case AudioClipType.TankHit:
                return tankHitSound;
            case AudioClipType.EnvironmentHit:
                return environmentHitSound;
            case AudioClipType.TargetHit:
                return targetSound;
            case AudioClipType.Ice:
                return iceSound;
            case AudioClipType.Shoot:
                return shootSound;
            case AudioClipType.EnemyExplosion:
                return enemyExplosionSound;
            case AudioClipType.LiveTaken:
                return liveTakenSound;
            case AudioClipType.PlayerExplosion:
                return playerExplosionSound;
            case AudioClipType.BonusAppearance:
                return bonusAppearanceSound;
            case AudioClipType.BonusTaken:
                return bonusTakenSound;
            case AudioClipType.Pause:
                return pauseSound;
        }

        Assert.IsTrue(false, "Empty audio clip");
        return null;
    }
}
