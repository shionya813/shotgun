// Sound effects and music, ported from playSound()/playMusic() in the web game.
// Every track keeps its own AudioSource, so "keep place" resumes a track where it left off.
// Switching is instant: no fades.
using System.Collections.Generic;
using UnityEngine;

namespace Shotgun
{
    public class Sfx : MonoBehaviour
    {
        public bool soundOn = true, musicOn = true;
        public System.Func<Vector2> listener;     // the hunter's centre, for distance falloff

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, AudioSource> music = new Dictionary<string, AudioSource>();
        AudioSource musicNow;
        string musicWant;
        bool musicKeep = true, playing;

        void Awake()
        {
            soundOn = PlayerPrefs.GetInt("shotgun.sound", 1) == 1;
            musicOn = PlayerPrefs.GetInt("shotgun.music", 1) == 1;
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            PreloadAll();
        }

        // Load every sound and track at startup. In a browser, audio is decoded in the background, so
        // starting this early (while the menu is up) means nothing has to wait when a level or a shot starts.
        void PreloadAll()
        {
            foreach (var n in new[] { "death", "sword", "parry", "monsterDeath", "shotgun", "beamCharge", "beamFire", "enemyShot",
                                      "mineExplode", "birdDive", "enrage", "birdIntro", "charge", "batRah", "summon", "acidThrow",
                                      "poisonStep", "smack", "deflect", "trapped" })
            {
                var c = Clip(n);
                if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            }
            foreach (var k in new[] { "menu", "tutorial", "level1", "stalker", "level2", "evilBird", "level3", "necro" })
            {
                var a = Track(k);
                if (a != null && a.clip.loadState == AudioDataLoadState.Unloaded) a.clip.LoadAudioData();
            }
        }

        AudioClip Clip(string n)
        {
            AudioClip c;
            if (!clips.TryGetValue(n, out c)) { c = Resources.Load<AudioClip>("Audio/Sfx/" + n); clips[n] = c; }
            return c;
        }

        // Play(name) for the hunter's own sounds; Play(name, x, y) for things in the world (game px),
        // which get quieter the farther they are from the hunter. Returns a handle for Stop().
        public AudioSource Play(string n, float x = float.NaN, float y = float.NaN)
        {
            if (!soundOn) return null;
            float now = Time.unscaledTime, gap = Cfg.SoundGap(n), l;
            if (gap > 0 && last.TryGetValue(n, out l) && now - l < gap) return null;
            last[n] = now;
            var clip = Clip(n);
            if (clip == null) return null;
            float vol = Cfg.SoundVol(n);
            if (!float.IsNaN(x) && listener != null)
            {
                var p = listener();
                float d = Vector2.Distance(new Vector2(x, y), p);
                vol *= Mathf.Max(0.25f, Mathf.Min(1f, 1f - (d - 250f) / 700f));
            }
            var src = FreeSource();
            src.clip = clip; src.volume = vol; src.Play();
            return src;
        }
        public void Stop(AudioSource h) { if (h != null) h.Stop(); }   // cuts a sound off instantly

        AudioSource FreeSource()
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 0f;
            pool.Add(a);
            return a;
        }

        AudioSource Track(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            AudioSource a;
            if (music.TryGetValue(key, out a)) return a;
            var file = Cfg.MusicFile(key);
            var clip = file != null ? Resources.Load<AudioClip>("Audio/Music/" + file) : null;
            if (clip == null) { music[key] = null; return null; }
            a = gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f;
            a.volume = Cfg.MusicVol(key);
            music[key] = a;
            return a;
        }

        public void Preload(string key) { Track(key); }

        // Switch to a track straight away. keepPlace resumes it where it left off instead of from the start.
        public void PlayMusic(string key, bool keepPlace)
        {
            musicWant = key; musicKeep = keepPlace;
            var a = Track(key);
            if (musicNow != null && musicNow != a) { musicNow.Pause(); musicNow = null; }
            if (a == null || !musicOn || !playing) return;   // started for real when play begins (Resume)
            if (!musicKeep) { a.Stop(); a.time = 0; }
            musicKeep = true;
            a.volume = Cfg.MusicVol(key);
            StartTrack(a);
            musicNow = a;
        }
        public void StopMusic()
        {
            musicWant = null;
            if (musicNow != null) { musicNow.Pause(); musicNow = null; }
        }
        static void StartTrack(AudioSource a)
        {
            if (a.isPlaying) return;
            if (a.time > 0f) a.UnPause(); else a.Play();
        }

        // Menu music runs separately, so pausing the game keeps your place in the level music
        public void MenuMode()
        {
            playing = false;
            foreach (var kv in music) if (kv.Value != null) kv.Value.Pause();
            var m = Track("menu");
            if (m != null && musicOn) StartTrack(m);
        }
        public void PlayMode()
        {
            playing = true;
            var m = Track("menu"); if (m != null) m.Pause();
            if (!musicOn) return;
            if (musicNow != null) StartTrack(musicNow);
            else if (musicWant != null) PlayMusic(musicWant, musicKeep);
        }

        public void SetSound(bool on) { soundOn = on; PlayerPrefs.SetInt("shotgun.sound", on ? 1 : 0); }
        public void SetMusic(bool on)
        {
            musicOn = on; PlayerPrefs.SetInt("shotgun.music", on ? 1 : 0);
            if (!on) foreach (var kv in music) { if (kv.Value != null) kv.Value.Pause(); }
            else if (playing) PlayMode(); else MenuMode();
        }
    }
}
