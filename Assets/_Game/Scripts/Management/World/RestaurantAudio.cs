using System.Collections;
using UnityEngine;

namespace FastFoodPrototype
{
    /// <summary>Shared audio routing for the restaurant scene.</summary>
    [DisallowMultipleComponent]
    public sealed class RestaurantAudio : MonoBehaviour
    {
        public static RestaurantAudio Current { get; private set; }

        public AudioClip carHorn;
        public AudioClip door;
        public AudioClip doorbell;
        public AudioClip footstep;
        public AudioClip pouring;
        public AudioClip frying;
        public AudioClip chopping;
        public AudioClip music;

        [Range(0f, 1f)] public float defaultMusicVolume = .14f;
        [Tooltip("World-space center of the restaurant interior music zone.")]
        public Vector3 musicZoneCenter = new Vector3(-3.5f, 2f, 8f);
        [Tooltip("World-space dimensions of the restaurant interior music zone.")]
        public Vector3 musicZoneSize = new Vector3(12f, 5f, 17f);
        const string VolumeKey = "RestaurantAudio.MusicVolume";
        const string MuteKey = "RestaurantAudio.MusicMuted";
        const int SfxPoolSize = 10;
        readonly AudioSource[] sfx = new AudioSource[SfxPoolSize];
        int nextSource;
        AudioSource musicSource;
        AudioSource footstepSource;
        Transform musicListener;
        float musicVolume;
        bool musicMuted;
        float nextDoorSoundTime;
        float nextFootstepTime;
        bool musicHasStarted;
        public float MusicVolume => musicVolume;
        public bool MusicMuted => musicMuted;
        public float FootstepInterval => footstep ? Mathf.Clamp(footstep.length + .06f, .38f, .9f) : .44f;

        void Awake()
        {
            if (Current && Current != this) { Destroy(this); return; }
            Current = this;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, defaultMusicVolume));
            musicMuted = PlayerPrefs.GetInt(MuteKey, 0) != 0;
            var footstepObject = new GameObject("Player footsteps");
            footstepObject.transform.SetParent(transform, false);
            footstepSource = footstepObject.AddComponent<AudioSource>();
            Configure3D(footstepSource, 1.2f, 10f);
            for (int i = 0; i < sfx.Length; i++)
            {
                var sourceObject = new GameObject("SFX voice " + i);
                sourceObject.transform.SetParent(transform, false);
                sfx[i] = sourceObject.AddComponent<AudioSource>();
                Configure3D(sfx[i], 1.5f, 18f);
            }
        }

        void Start()
        {
            if (!music) return;
            var player = FindFirstObjectByType<FPSController>();
            musicListener = player ? player.transform : null;
            var speaker = new GameObject("In-restaurant background music").transform;
            speaker.SetParent(transform, false);
            speaker.position = musicZoneCenter;
            musicSource = speaker.gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 1f;
            musicSource.rolloffMode = AudioRolloffMode.Logarithmic;
            musicSource.minDistance = 3f;
            musicSource.maxDistance = 16f;
            musicSource.volume = 0f;
        }

        void Update()
        {
            if (!musicSource) return;
            bool insideZone = musicListener && new Bounds(musicZoneCenter, musicZoneSize).Contains(musicListener.position);
            if (insideZone && !musicSource.isPlaying)
            {
                if (musicHasStarted) musicSource.UnPause();
                else { musicSource.Play(); musicHasStarted = true; }
            }
            float target = insideZone && !musicMuted ? musicVolume : 0f;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * .4f);
            if (!insideZone && musicSource.isPlaying && musicSource.volume <= .001f) musicSource.Pause();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, musicVolume);
            PlayerPrefs.Save();
        }

        public void ToggleMusicMute()
        {
            musicMuted = !musicMuted;
            PlayerPrefs.SetInt(MuteKey, musicMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void PlayDoor(Vector3 position)
        {
            if (Time.unscaledTime < nextDoorSoundTime) return;
            nextDoorSoundTime = Time.unscaledTime + .18f;
            PlayAt(door, position, .42f);
        }
        public void PlayDoorbell(Vector3 position) => PlayAt(doorbell, position, .45f);
        public void UpdateFootsteps(bool moving, Vector3 position)
        {
            if (!footstepSource) return;
            if (!footstep)
            {
                footstepSource.Stop();
                nextFootstepTime = 0f;
                return;
            }
            if (!moving)
            {
                footstepSource.Stop();
                nextFootstepTime = 0f;
                return;
            }

            footstepSource.transform.position = position;
            if (Time.time < nextFootstepTime) return;
            footstepSource.PlayOneShot(footstep, .22f);
            nextFootstepTime = Time.time + FootstepInterval;
        }
        public void PlayPouring(Vector3 position) => PlayAt(pouring, position, .28f);
        public void PlayChopping(Vector3 position) => PlayAt(chopping, position, .3f);

        public float PlayCarHornBurst(Vector3 position)
        {
            if (!carHorn) return 0f;
            int honks = Random.Range(2, 4);
            float interval = Mathf.Max(.42f, carHorn.length + .08f);
            StartCoroutine(HonkBurst(position, honks, interval));
            return honks * interval;
        }

        IEnumerator HonkBurst(Vector3 position, int honks, float interval)
        {
            for (int i = 0; i < honks; i++)
            {
                PlayAt(carHorn, position, .38f);
                if (i + 1 < honks) yield return new WaitForSeconds(interval);
            }
        }

        public void PlayAt(AudioClip clip, Vector3 position, float volume)
        {
            if (!clip) return;
            var source = sfx[nextSource++ % sfx.Length];
            source.transform.position = position;
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void SetLoop(Component owner, AudioClip clip, float volume, ref AudioSource source)
        {
            if (!owner || !clip) { StopLoop(ref source); return; }
            if (!source)
            {
                var holder = new GameObject("Audio loop / " + owner.name);
                holder.transform.SetParent(owner.transform, false);
                holder.transform.localPosition = Vector3.up * .8f;
                source = holder.AddComponent<AudioSource>();
                Configure3D(source, 1.2f, 12f);
                source.loop = true;
            }
            if (source.clip != clip)
            {
                source.Stop();
                source.clip = clip;
            }
            source.volume = Mathf.Clamp01(volume);
            if (!source.isPlaying) source.Play();
        }

        public void StopLoop(ref AudioSource source)
        {
            if (source && source.isPlaying) source.Stop();
        }

        static void Configure3D(AudioSource source, float minDistance, float maxDistance)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }
}
