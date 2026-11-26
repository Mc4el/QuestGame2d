using UnityEngine;

namespace QuestMenu.Services
{
    /// <summary>Звуки главного меню из Assets/Resources/Sound.</summary>
    public sealed class MenuAudio : MonoBehaviour
    {
        static MenuAudio _instance;

        AudioSource _musicSource;
        AudioSource _uiSource;
        AudioClip _buttonClip;

        public static void EnsureAudioListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            AudioListener activeListener = null;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i].enabled && activeListener == null)
                {
                    activeListener = listeners[i];
                }
            }

            if (activeListener != null)
            {
                for (int i = 0; i < listeners.Length; i++)
                {
                    if (listeners[i] != activeListener)
                    {
                        listeners[i].enabled = false;
                    }
                }
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                camera = FindAnyObjectByType<Camera>();
            }

            if (camera != null)
            {
                var listener = camera.GetComponent<AudioListener>();
                if (listener == null)
                {
                    listener = camera.gameObject.AddComponent<AudioListener>();
                }
                listener.enabled = true;
            }
            else
            {
                Debug.LogWarning("[QuestMenu] Не найдена активная камера для AudioListener.");
            }
        }

        public static void Install(GameObject host)
        {
            Install(host, true);
        }

        public static void Install(GameObject host, bool playMusic)
        {
            EnsureAudioListener();
            if (_instance != null || host == null)
            {
                return;
            }

            _instance = host.AddComponent<MenuAudio>();
            _instance.Initialize(playMusic);
        }

        void Initialize(bool playMusic)
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = GameSettings.MusicVolume;

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.loop = false;
            _uiSource.spatialBlend = 0f;
            _uiSource.volume = GameSettings.UiVolume;

            if (playMusic)
            {
                var music = Resources.Load<AudioClip>("Sound/MainMenuMusic");
                if (music != null)
                {
                    _musicSource.clip = music;
                    _musicSource.Play();
                }
                else
                {
                    Debug.LogWarning("[QuestMenu] Не найден Resources/Sound/MainMenuMusic.mp3");
                }
            }

            _buttonClip = Resources.Load<AudioClip>("Sound/ButtonSound");
            if (_buttonClip == null)
            {
                Debug.LogWarning("[QuestMenu] Не найден Resources/Sound/ButtonSound.mp3");
            }
        }

        public static void PlayButtonSound()
        {
            if (_instance != null && _instance._uiSource != null && _instance._buttonClip != null)
            {
                _instance._uiSource.PlayOneShot(_instance._buttonClip);
            }
        }

        public static void SetMusicVolume(float volume)
        {
            if (_instance != null && _instance._musicSource != null)
            {
                _instance._musicSource.volume = Mathf.Clamp01(volume);
            }
        }

        public static void SetUiVolume(float volume)
        {
            if (_instance != null && _instance._uiSource != null)
            {
                _instance._uiSource.volume = Mathf.Clamp01(volume);
            }
        }

        void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}
