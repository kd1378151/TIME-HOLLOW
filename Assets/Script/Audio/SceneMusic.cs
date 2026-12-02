using UnityEngine;

namespace TimeHollow.Audio
{
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] private GameAudio audioPrefab;
        [SerializeField, Tooltip("The playlist ID for ordered playback, or a track ID for single-track playback.")]
        private string trackId;
        [SerializeField, HideInInspector] private MusicTrack track;
        [SerializeField] private bool playLibraryInOrder;

        private void Awake()
        {
            var audio = GameAudio.Instance;
            if (audio == null && audioPrefab != null)
                audio = Instantiate(audioPrefab);

            if (audio == null)
            {
                Debug.LogError("SceneMusic requires a GameAudio prefab.", this);
                return;
            }

            // Keep the direct track reference working in previously saved scenes.
            if (track != null)
            {
                audio.PlayMusic(track);
                return;
            }

            if (playLibraryInOrder)
            {
                if (!audio.TryPlayMusicPlaylist(trackId))
                    Debug.LogWarning($"No playable music tracks found for playlist '{trackId}'.", this);
                return;
            }

            if (!string.IsNullOrWhiteSpace(trackId) && !audio.TryPlayMusic(trackId))
                Debug.LogWarning($"No playable music track found for '{trackId}'.", this);
        }
    }
}
