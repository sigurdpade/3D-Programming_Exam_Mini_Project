using System;
using UnityEngine;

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

        AudioSource[] tracks = Array.FindAll(
            musicSource.GetComponentsInChildren<AudioSource>(),
            source => source.isActiveAndEnabled && source.clip != null);

        if (tracks.Length == 0)
        {
            Debug.LogWarning("Background Music has no enabled audio sources with clips.", this);
            return;
        }

        AudioSource track = tracks[UnityEngine.Random.Range(0, tracks.Length)];
        track.Play();
        Debug.Log($"Playing music: {track.clip.name}", this);
    }
}
