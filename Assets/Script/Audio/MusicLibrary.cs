using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimeHollow.Audio
{
    [CreateAssetMenu(menuName = "TimeHollow/Music Library")]
    public sealed class MusicLibrary : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string id;
            public string playlistId;
            public MusicTrack track;
        }

        [SerializeField] private Entry[] tracks = Array.Empty<Entry>();

        public bool TryGetTrack(string id, out MusicTrack track)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                foreach (var entry in tracks)
                {
                    if (entry.id == id && entry.track != null && entry.track.Clip != null)
                    {
                        track = entry.track;
                        return true;
                    }
                }
            }

            track = null;
            return false;
        }

        public IEnumerable<MusicTrack> GetPlayableTracks(string playlistId = null)
        {
            foreach (var entry in tracks)
            {
                var group = string.IsNullOrWhiteSpace(entry.playlistId) ? entry.id : entry.playlistId;
                if ((string.IsNullOrEmpty(playlistId) || group == playlistId) &&
                    entry.track != null && entry.track.Clip != null)
                    yield return entry.track;
            }
        }
    }
}
