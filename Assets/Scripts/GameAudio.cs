using UnityEngine;

// Shares one master volume and mute state between the menu slider and the gameplay R shortcut.
internal static class GameAudio
{
    private const string VolumePreference = "MasterVolume";

    public static float Volume { get; private set; } = 1f;
    public static bool IsMuted { get; private set; }

    // Load the saved slider value before the first scene. Mute is temporary for the current play session.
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
        // Moving the slider unmutes audio and stores the new preference.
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
        // Apply volume globally so music and sound effects respond to the same controls.
        AudioListener.volume = IsMuted ? 0f : Volume;
    }
}
