using UnityEngine;

internal static class GameAudio
{
    private const string VolumePreference = "MasterVolume";

    public static float Volume { get; private set; } = 1f;
    public static bool IsMuted { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadVolume()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 1f));
        IsMuted = false;
        ApplyVolume();
    }

    public static void SetVolume(float volume)
    {
        Volume = Mathf.Clamp01(volume);
        IsMuted = false;
        PlayerPrefs.SetFloat(VolumePreference, Volume);
        ApplyVolume();
    }

    public static void ToggleMute()
    {
        IsMuted = !IsMuted;
        ApplyVolume();
    }

    private static void ApplyVolume()
    {
        AudioListener.volume = IsMuted ? 0f : Volume;
    }
}
