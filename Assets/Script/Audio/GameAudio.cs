using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

namespace TimeHollow.Audio
{
    public sealed class GameAudio : MonoBehaviour
    {
        private static GameAudio instance;

        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioSource sourceA;
        [SerializeField] private AudioSource sourceB;
        [SerializeField, Min(0f)] private float crossfadeSeconds = 1f;
        [SerializeField] private MusicLibrary musicLibrary;
        [SerializeField] private AudioSource soundEffectSource;
        [SerializeField] private SoundEffectLibrary soundEffectLibrary;

        private const string MasterParameter = "MasterVolumeDb";
        private const string MusicParameter = "MusicVolumeDb";
        private const string SoundEffectsParameter = "SoundEffectsVolumeDb";
        private bool masterErrorLogged;
        private bool musicErrorLogged;
        private bool soundEffectsErrorLogged;
        private bool started;
        private bool musicReady;
        private bool soundEffectsReady;
        private MusicTrack pendingTrack;
        private MusicTrack currentTrack;
        private MusicTrack outgoingTrack;
        private AudioSource incoming;
        private AudioSource outgoing;
        private float incomingStart;
        private float outgoingStart;
        private float fadeElapsed;
        private double lastFadeDspTime;
        private bool fading;
        private bool musicPausedForFocus;

        private readonly Dictionary<string, int> nextPlaylistIndices = new();
        private string activePlaylistId;
        private MusicTrack[] playlist;
        private int playlistIndex;
        public static GameAudio Instance
        {
            get
            {
                if (instance == null)
                    instance = FindAnyObjectByType<GameAudio>();

                return instance;
            }
        }

        public float MasterVolume { get; private set; }
        public float MusicVolume { get; private set; }
        public float SoundEffectsVolume { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            incoming = sourceA;
            outgoing = sourceB;
            DontDestroyOnLoad(gameObject);
            gameObject.name = "GameAudio";
            MasterVolume = AudioVolume.ReadMaster();
            MusicVolume = AudioVolume.ReadMusic();
            SoundEffectsVolume = AudioVolume.ReadSoundEffects();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void Start()
        {
            if (instance != this)
                return;

            started = true;
            ApplyVolumes();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || instance != this || musicPausedForFocus)
                return;

            musicPausedForFocus = true;
            incoming.Pause();
            outgoing.Pause();
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = AudioVolume.Normalize(value, AudioVolume.DefaultMaster);
            PlayerPrefs.SetFloat(AudioVolume.MasterKey, MasterVolume);
            if (started)
                ApplyVolumes();
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = AudioVolume.Normalize(value, AudioVolume.DefaultMusic);
            PlayerPrefs.SetFloat(AudioVolume.MusicKey, MusicVolume);
            if (started)
                ApplyVolumes();
        }

        public void SetSoundEffectsVolume(float value)
        {
            SoundEffectsVolume = AudioVolume.Normalize(value, AudioVolume.DefaultSoundEffects);
            PlayerPrefs.SetFloat(AudioVolume.SoundEffectsKey, SoundEffectsVolume);
            if (started)
                ApplyVolumes();
        }

        public void SaveVolumes() => PlayerPrefs.Save();

        private void ApplyVolumes()
        {
            var masterApplied = ApplyVolume(MasterParameter, MasterVolume, ref masterErrorLogged);
            var musicApplied = ApplyVolume(MusicParameter, MusicVolume, ref musicErrorLogged);
            var soundEffectsApplied = ApplyVolume(SoundEffectsParameter, SoundEffectsVolume, ref soundEffectsErrorLogged);
            musicReady = masterApplied && musicApplied;
            soundEffectsReady = masterApplied && soundEffectsApplied;
            if (musicReady && pendingTrack != null)
            {
                var track = pendingTrack;
                pendingTrack = null;
                SwitchTrack(track);
            }
        }

        private bool ApplyVolume(string parameter, float value, ref bool errorLogged)
        {
            if (mixer != null && mixer.SetFloat(parameter, AudioVolume.LinearToDecibels(value)))
                return true;

            if (!errorLogged)
            {
                Debug.LogError($"Unable to set audio mixer parameter '{parameter}'.", this);
                errorLogged = true;
            }

            return false;
        }

        public bool TryPlayMusic(string trackId)
        {
            if (musicLibrary == null || !musicLibrary.TryGetTrack(trackId, out var track))
                return false;

            PlayMusic(track);
            return true;
        }

        public bool TryPlayMusicPlaylist(string playlistId = "")
        {
            playlistId ??= string.Empty;
            if (playlist != null && activePlaylistId == playlistId)
                return true;

            var tracks = musicLibrary?.GetPlayableTracks(playlistId).Distinct().ToArray();
            if (tracks == null || tracks.Length == 0)
                return false;

            activePlaylistId = playlistId;
            playlist = tracks;
            nextPlaylistIndices.TryGetValue(playlistId, out var nextIndex);
            playlistIndex = nextIndex % playlist.Length;
            SwitchTrack(playlist[playlistIndex]);
            return true;
        }

        public bool TryPlaySoundEffect(string path)
        {
            if (!soundEffectsReady || soundEffectSource == null || !soundEffectSource.isActiveAndEnabled ||
                soundEffectLibrary == null || !soundEffectLibrary.TryGetClip(path, out var clip))
                return false;

            soundEffectSource.PlayOneShot(clip);
            return true;
        }

        public void PlayTrack(MusicTrack track) => PlayMusic(track);

        public void PlayMusic(MusicTrack track)
        {
            if (track == null || track.Clip == null)
            {
                Debug.LogError("Cannot play music without a track and audio clip.", this);
                return;
            }

            playlist = null;
            activePlaylistId = null;
            SwitchTrack(track);
        }

        private void SwitchTrack(MusicTrack track)
        {
            if (!musicReady)
            {
                pendingTrack = track;
                return;
            }

            var singleTrack = playlist == null;
            var loopTrack = singleTrack || playlist.Length == 1;
            if (!singleTrack)
                nextPlaylistIndices[activePlaylistId] = (playlistIndex + 1) % playlist.Length;

            if (singleTrack && track == currentTrack && (musicPausedForFocus || incoming.isPlaying))
            {
                incoming.loop = true;
                return;
            }

            if (singleTrack && track == outgoingTrack && (musicPausedForFocus || outgoing.isPlaying))
            {
                SwapSources();
                incoming.loop = true;
            }
            else
            {
                // Reuse the quieter source if both are playing. Keep the louder one fading out.
                if (currentTrack != null && (outgoingTrack == null || incoming.volume >= outgoing.volume))
                    SwapSources();

                incoming.Stop();
                incoming.clip = track.Clip;
                incoming.volume = 0f;
                incoming.loop = loopTrack;
                incoming.Play();
                if (musicPausedForFocus)
                    incoming.Pause();
                currentTrack = track;
            }

            incomingStart = incoming.volume;
            outgoingStart = outgoing.volume;
            fadeElapsed = 0f;
            lastFadeDspTime = AudioSettings.dspTime;
            fading = true;
            if (crossfadeSeconds <= 0f)
                CompleteFade();
        }

        private void SwapSources()
        {
            (incoming, outgoing) = (outgoing, incoming);
            (currentTrack, outgoingTrack) = (outgoingTrack, currentTrack);
        }

        private void Update()
        {
            if (musicPausedForFocus)
            {
                if (Application.isFocused)
                {
                    incoming.UnPause();
                    outgoing.UnPause();
                    lastFadeDspTime = AudioSettings.dspTime;
                    musicPausedForFocus = false;
                }

                // Resume playback before checking track completion or advancing the crossfade.
                return;
            }

            UpdatePlaylist();

            if (!fading)
                return;

            var dspTime = AudioSettings.dspTime;
            fadeElapsed += Mathf.Max(0f, (float)(dspTime - lastFadeDspTime));
            lastFadeDspTime = dspTime;
            if (fadeElapsed >= crossfadeSeconds)
            {
                CompleteFade();
                return;
            }

            var fraction = fadeElapsed / crossfadeSeconds;
            incoming.volume = Mathf.Lerp(incomingStart, 1f, fraction);
            if (outgoingTrack != null)
                outgoing.volume = Mathf.Lerp(outgoingStart, 0f, fraction);
        }

        private void CompleteFade()
        {
            incoming.volume = 1f;
            outgoing.volume = 0f;
            outgoing.Stop();
            outgoing.clip = null;
            outgoingTrack = null;
            fading = false;
        }

        private void UpdatePlaylist()
        {
            if (!musicReady || playlist == null || playlist.Length < 2 || currentTrack == null || AudioListener.pause)
                return;

            if (incoming.isPlaying)
            {
                var clip = incoming.clip;
                var secondsLeft = (clip.samples - incoming.timeSamples) / (float)clip.frequency;
                if (fading || secondsLeft > crossfadeSeconds)
                    return;
            }

            playlistIndex = (playlistIndex + 1) % playlist.Length;
            SwitchTrack(playlist[playlistIndex]);
        }
    }
}
