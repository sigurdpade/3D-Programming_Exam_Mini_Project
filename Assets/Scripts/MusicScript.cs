using System;
using UnityEngine;

// Picks one track at the start of the gameplay scene from the assigned Background Music hierarchy.
public class MusicScript : MonoBehaviour
{

    [SerializeField] private GameObject musicSource;

    private void Start()
    {
        if (musicSource == null)
        {
            Debug.LogWarning("Assign the Background Music object to Music Script.", this);
            return;
        }

        // Only include enabled sources with clips. The source's Inspector settings control looping and volume.
        AudioSource[] tracks = Array.FindAll(
            musicSource.GetComponentsInChildren<AudioSource>(),
            source => source.isActiveAndEnabled && source.clip != null);

        if (tracks.Length == 0)
        {
            Debug.LogWarning("Background Music has no enabled audio sources with clips.", this);
            return;
        }

        // The integer random range excludes its upper bound, so passing Length includes the last track.
        AudioSource track = tracks[UnityEngine.Random.Range(0, tracks.Length)];
        track.Play();
        Debug.Log($"Playing music: {track.clip.name}", this);
    }
}
