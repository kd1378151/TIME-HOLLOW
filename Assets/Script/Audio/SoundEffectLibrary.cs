using System;
using UnityEngine;

namespace TimeHollow.Audio
{
    [CreateAssetMenu(menuName = "TimeHollow/Sound Effect Library")]
    public sealed class SoundEffectLibrary : ScriptableObject
    {
        [Serializable]
        private struct Effect
        {
            public string id;
            public AudioClip clip;
        }

        [SerializeField] private SoundEffectLibrary[] subLibraries = Array.Empty<SoundEffectLibrary>();
        [SerializeField] private Effect[] effects = Array.Empty<Effect>();

        public bool TryGetClip(string path, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrWhiteSpace(path))
                return false;

            var parts = path.Split('/');
            var library = this;
            for (var i = 0; i < parts.Length - 1; i++)
            {
                library = library.FindSubLibrary(parts[i]);
                if (library == null)
                    return false;
            }

            var id = parts[parts.Length - 1];
            foreach (var effect in library.effects)
            {
                if (effect.id == id && effect.clip != null)
                {
                    clip = effect.clip;
                    return true;
                }
            }

            return false;
        }

        private SoundEffectLibrary FindSubLibrary(string name)
        {
            foreach (var library in subLibraries)
            {
                if (library != null && library.name == name)
                    return library;
            }

            return null;
        }
    }
}
