using UnityEngine;

public static class PixelSettings
{
    const string SoundKey = "gui.sound";
    const string FastTallyKey = "gui.fast";

    public static bool Sound
    {
        get => PlayerPrefs.GetInt(SoundKey, 1) != 0;
        set
        {
            PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = value ? 1f : 0f;
        }
    }

    public static bool FastTally
    {
        get => PlayerPrefs.GetInt(FastTallyKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(FastTallyKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplySound()
    {
        AudioListener.volume = Sound ? 1f : 0f;
    }
}
