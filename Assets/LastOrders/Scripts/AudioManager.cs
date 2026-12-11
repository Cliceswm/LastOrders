using UnityEngine;

namespace LastOrders
{
    /// <summary>Plays the music loop and sound effects. Missing clips are simply skipped.</summary>
    public class AudioManager : MonoBehaviour
    {
        AudioSource music;
        AudioSource sfx;
        GameAssets assets;

        public void Init(GameAssets a)
        {
            assets = a;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = 0.35f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            ApplyMute();
        }

        public void PlayMusic()
        {
            if (assets.Music == null || music.isPlaying) return;
            music.clip = assets.Music;
            music.Play();
        }

        public void Play(AudioClip clip, float volume = 1f, float pitchVariation = 0f)
        {
            if (clip == null) return;
            sfx.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            sfx.PlayOneShot(clip, volume);
        }

        public void Click() { Play(assets.Click, 0.7f); }

        public void ToggleMute()
        {
            SaveData.Muted = !SaveData.Muted;
            ApplyMute();
        }

        void ApplyMute()
        {
            AudioListener.volume = SaveData.Muted ? 0f : 1f;
        }
    }
}
