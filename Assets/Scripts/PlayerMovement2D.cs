using System;
using System.Collections;
using QuestMenu.Services;
using QuestMenu.UI;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu
{
    /// <summary>Moves the Player Rigidbody2D and mirrors its position to a Canvas image.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        static PlayerMovement2D _instance;
        [SerializeField, Min(0f)] float moveSpeed = 4f;
        [SerializeField, Min(1f)] float framesPerSecond = 12f;
        [SerializeField, Min(1f)] float takeAnimationFramesPerSecond = 12f;
        [SerializeField] Image characterImage;
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform canvasRect;

        Rigidbody2D _body;
        AudioSource _runAudioSource;
        AudioClip _runAudioClip;
        RectTransform _visualRoot;
        RectTransform _imageRectTransform;
        Sprite _idleSprite;
        Sprite[] _runFrames;
        Sprite[] _takeFrames;
        float _imageScale;
        float _animationTimer;
        int _frameIndex;
        float _inputDirection;
        GameObject _lockObject;
        Graphic _lockGraphic;
        Outline _lockOutline;
        GameObject _carObject;
        Graphic _carGraphic;
        Outline _carOutline;
        GameObject _dialogueWindow;
        Text _dialogueText;
        bool _dialogueOpen;
        bool _carUnlocked;
        bool _keyCollected;
        bool _doorUnlocked;
        bool _playingTakeAnimation;
        Coroutine _takeAnimationRoutine;
        float _nextInteractiveSearchTime;

        const float InteractionDistancePixels = 220f;

        void Awake()
        {
            _instance = this;
            _body = GetComponent<Rigidbody2D>();
            _runAudioSource = gameObject.AddComponent<AudioSource>();
            _runAudioSource.playOnAwake = false;
            _runAudioSource.loop = true;
            _runAudioSource.spatialBlend = 0f;
            _runAudioSource.volume = GameSettings.SfxVolume;
            _runAudioClip = Resources.Load<AudioClip>("Sound/RunAnimforStreet");
            _takeFrames = Resources.LoadAll<Sprite>("Sprites/TakeAnim");
            Array.Sort(_takeFrames, CompareFrameNames);
            if (characterImage == null || worldCamera == null || canvasRect == null)
            {
                Debug.LogError("Assign Character Image, World Camera, and Canvas Rect on Player.", this);
                enabled = false;
                return;
            }

            _imageRectTransform = characterImage.rectTransform;
            _visualRoot = _imageRectTransform.parent as RectTransform;
            if (_visualRoot == null)
            {
                Debug.LogError("Character Image must be inside a Canvas visual root.", this);
                enabled = false;
                return;
            }

            _idleSprite = characterImage.sprite;
            if (_idleSprite == null)
            {
                Sprite[] idleSprites = Resources.LoadAll<Sprite>("Sprites/IdlePose");
                if (idleSprites.Length > 0)
                {
                    _idleSprite = idleSprites[0];
                    characterImage.sprite = _idleSprite;
                }
            }

            if (_idleSprite == null)
            {
                Debug.LogError("IdlePose was not found. Check that IdlePose.png is imported as a Sprite.", this);
                enabled = false;
                return;
            }

            _imageScale = _imageRectTransform.sizeDelta.y / _idleSprite.rect.height;
            _runFrames = Resources.LoadAll<Sprite>("Sprites/RunAnim");
            Array.Sort(_runFrames, CompareFrameNames);
            characterImage.preserveAspect = true;

            Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(null, _imageRectTransform.position);
            Vector3 startPosition = worldCamera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -worldCamera.transform.position.z));
            _body.position = startPosition;
            _body.linearVelocity = Vector2.zero;
            SetSprite(_idleSprite);
            FindDialogueWindow();
        }

        void Update()
        {
            PrepareDialogueWindow();
            FindInteractiveObjectsIfNeeded();

            if (IsIntroductionVisible())
            {
                _inputDirection = 0f;
                StopRunSound();
                SetInteractionHighlights(false);
                return;
            }

            if (_dialogueOpen)
            {
                _inputDirection = 0f;
                StopRunSound();
                if (Input.anyKeyDown)
                {
                    CloseLockDialogue();
                }
                return;
            }

            if (_playingTakeAnimation)
            {
                _inputDirection = 0f;
                StopRunSound();
                return;
            }

            _inputDirection = 0f;
            if (Input.GetKey(KeyCode.A)) _inputDirection -= 1f;
            if (Input.GetKey(KeyCode.D)) _inputDirection += 1f;

            UpdateInteractionHighlights();
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (_keyCollected && !_doorUnlocked && IsLockInRange())
                {
                    StartTakeAnimation();
                    PauseMenuController.OpenLockInteraction();
                    _inputDirection = 0f;
                    return;
                }

                if (_carUnlocked && !_keyCollected && IsCarInRange())
                {
                    if (_carObject != null && PauseMenuController.TryAddKeyFrom(_carObject.transform as RectTransform))
                    {
                        StartTakeAnimation();
                        _keyCollected = true;
                        UpdateInteractionHighlights();
                    }
                    _inputDirection = 0f;
                    return;
                }

                if (!_keyCollected && IsLockInRange())
                {
                    StartTakeAnimation();
                    OpenLockDialogue();
                    _inputDirection = 0f;
                    return;
                }
            }

            if (_inputDirection == 0f)
            {
                StopRunSound();
                _animationTimer = 0f;
                _frameIndex = 0;
                SetSprite(_idleSprite);
                return;
            }

            _imageRectTransform.localScale = new Vector3(_inputDirection < 0f ? -1f : 1f, 1f, 1f);
            UpdateRunSound(true);
            if (_runFrames.Length == 0) return;

            _animationTimer += Time.deltaTime;
            float frameDuration = 1f / framesPerSecond;
            while (_animationTimer >= frameDuration)
            {
                _animationTimer -= frameDuration;
                _frameIndex = (_frameIndex + 1) % _runFrames.Length;
            }
            SetSprite(_runFrames[_frameIndex]);
        }

        void FixedUpdate()
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.x = _inputDirection * moveSpeed;
            velocity.y = 0f;
            _body.linearVelocity = velocity;
        }

        static bool IsIntroductionVisible()
        {
            var introduction = GameObject.Find("Introduction");
            return introduction != null && introduction.activeInHierarchy;
        }

        void FindDialogueWindow()
        {
            if (_dialogueWindow == null)
            {
                _dialogueWindow = GameObject.Find("DialogueWindow");
                if (_dialogueWindow != null)
                {
                    _dialogueText = _dialogueWindow.GetComponentInChildren<Text>(true);
                }
            }
        }

        void PrepareDialogueWindow()
        {
            FindDialogueWindow();
            if (_dialogueWindow == null)
            {
                return;
            }

            var introduction = GameObject.Find("Introduction");
            if (introduction != null && introduction.activeInHierarchy &&
                _dialogueWindow.transform.IsChildOf(introduction.transform))
            {
                return;
            }

            var canvas = GameObject.Find("Canvas");
            if (canvas != null && _dialogueWindow.transform.parent != canvas.transform)
            {
                _dialogueWindow.transform.SetParent(canvas.transform, false);
                _dialogueWindow.transform.SetAsLastSibling();
                _dialogueWindow.SetActive(false);
            }
        }

        void FindInteractiveObjectsIfNeeded()
        {
            if (Time.unscaledTime < _nextInteractiveSearchTime)
            {
                return;
            }

            _nextInteractiveSearchTime = Time.unscaledTime + 0.5f;
            if (_lockObject == null)
            {
                _lockObject = GameObject.Find("Lock");
                _lockGraphic = FindGraphic(_lockObject);
                _lockOutline = ConfigureOutline(_lockGraphic);
            }
            if (_carObject == null)
            {
                _carObject = GameObject.Find("Car");
                _carGraphic = FindGraphic(_carObject);
                _carOutline = ConfigureOutline(_carGraphic);
            }
        }

        static Graphic FindGraphic(GameObject target)
        {
            if (target == null)
            {
                return null;
            }

            var graphic = target.GetComponent<Graphic>();
            return graphic != null ? graphic : target.GetComponentInChildren<Graphic>(true);
        }

        static Outline ConfigureOutline(Graphic graphic)
        {
            if (graphic == null)
            {
                return null;
            }

            var outline = graphic.GetComponent<Outline>();
            if (outline == null)
            {
                outline = graphic.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = new Color(1f, 0.82f, 0.25f, 1f);
            outline.effectDistance = new Vector2(8f, -8f);
            outline.useGraphicAlpha = true;
            outline.enabled = false;
            return outline;
        }

        bool IsLockInRange()
        {
            if (_lockObject == null || worldCamera == null)
            {
                return false;
            }

            Vector2 playerScreen = RectTransformUtility.WorldToScreenPoint(null, _imageRectTransform.position);
            var lockRect = _lockObject.transform as RectTransform;
            if (lockRect != null)
            {
                var corners = new Vector3[4];
                lockRect.GetWorldCorners(corners);
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                for (int i = 0; i < corners.Length; i++)
                {
                    float x = RectTransformUtility.WorldToScreenPoint(null, corners[i]).x;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                }

                return playerScreen.x >= minX - InteractionDistancePixels &&
                       playerScreen.x <= maxX + InteractionDistancePixels;
            }

            Vector3 lockScreen = worldCamera.WorldToScreenPoint(_lockObject.transform.position);
            return Mathf.Abs(playerScreen.x - lockScreen.x) <= InteractionDistancePixels;
        }

        bool IsCarInRange()
        {
            return IsObjectInRange(_carObject);
        }

        bool IsObjectInRange(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            Vector2 playerScreen = RectTransformUtility.WorldToScreenPoint(null, _imageRectTransform.position);
            var targetRect = target.transform as RectTransform;
            if (targetRect != null)
            {
                var corners = new Vector3[4];
                targetRect.GetWorldCorners(corners);
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                for (int i = 0; i < corners.Length; i++)
                {
                    float x = RectTransformUtility.WorldToScreenPoint(null, corners[i]).x;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                }

                return playerScreen.x >= minX - InteractionDistancePixels &&
                       playerScreen.x <= maxX + InteractionDistancePixels;
            }

            Vector3 targetScreen = worldCamera.WorldToScreenPoint(target.transform.position);
            return Mathf.Abs(playerScreen.x - targetScreen.x) <= InteractionDistancePixels;
        }

        void UpdateInteractionHighlights()
        {
            if (_lockOutline != null)
            {
                _lockOutline.enabled = !_doorUnlocked && IsLockInRange();
            }
            if (_carOutline != null)
            {
                _carOutline.enabled = _carUnlocked && !_keyCollected && IsCarInRange();
            }
        }

        void SetInteractionHighlights(bool visible)
        {
            if (_lockOutline != null)
            {
                _lockOutline.enabled = visible && !_doorUnlocked && IsLockInRange();
            }
            if (_carOutline != null)
            {
                _carOutline.enabled = visible && _carUnlocked && !_keyCollected && IsCarInRange();
            }
        }

        void OpenLockDialogue()
        {
            PrepareDialogueWindow();
            if (_dialogueWindow == null || _dialogueText == null)
            {
                Debug.LogWarning("DialogueWindow or DialogueTextPlaceholder was not found.", this);
                return;
            }

            var introduction = GameObject.Find("Introduction");
            if (introduction != null && _dialogueWindow.transform.IsChildOf(introduction.transform))
            {
                return;
            }

            _carUnlocked = true;
            _dialogueText.text = Localization.Get(LanguageLines.LockDescription);
            _dialogueWindow.SetActive(true);
            _dialogueOpen = true;
            PauseMenuController.SetDialogueVisible(true);
            if (_lockOutline != null)
            {
                _lockOutline.enabled = false;
            }
        }

        void CloseLockDialogue()
        {
            _dialogueOpen = false;
            PauseMenuController.SetDialogueVisible(false);
            if (_dialogueWindow != null)
            {
                _dialogueWindow.SetActive(false);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryStartDoorTransition(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            TryStartDoorTransition(other);
        }

        void TryStartDoorTransition(Collider2D other)
        {
            if (_doorUnlocked && other != null && other.gameObject.name == "NextBackgroundBarrier")
            {
                PauseMenuController.PlayDoorTransition();
            }
        }

        public static void NotifyDoorUnlocked()
        {
            if (_instance != null)
            {
                _instance._doorUnlocked = true;
                _instance.UpdateInteractionHighlights();
            }
        }

        public static bool CaptureSaveData(GameSaveData data)
        {
            if (_instance == null || data == null) return false;
            Vector2 position = _instance._body.position;
            data.playerX = position.x;
            data.playerY = position.y;
            data.carUnlocked = _instance._carUnlocked;
            data.keyCollected = _instance._keyCollected;
            data.doorUnlocked = _instance._doorUnlocked;
            return true;
        }

        public static void ApplySaveData(GameSaveData data)
        {
            if (_instance == null || data == null) return;
            _instance._body.position = new Vector2(data.playerX, data.playerY);
            _instance._body.linearVelocity = Vector2.zero;
            _instance._carUnlocked = data.carUnlocked;
            _instance._keyCollected = data.keyCollected;
            _instance._doorUnlocked = data.doorUnlocked;
            _instance.UpdateInteractionHighlights();
        }

        public static bool HasInstance => _instance != null;

        public static bool IsFacingLeft => _instance != null && _instance._imageRectTransform != null &&
                                           _instance._imageRectTransform.localScale.x < 0f;

        public static Vector2 ScreenPosition
        {
            get
            {
                if (_instance == null || _instance._body == null || _instance.worldCamera == null)
                    return Vector2.zero;
                return _instance.worldCamera.WorldToScreenPoint(_instance._body.position);
            }
        }

        public static void MoveToWorldPosition(Vector2 position)
        {
            if (_instance == null || _instance._body == null) return;
            _instance._body.position = position;
            _instance._body.linearVelocity = Vector2.zero;
            _instance._inputDirection = 0f;
            _instance._animationTimer = 0f;
            _instance._frameIndex = 0;
            _instance.SetSprite(_instance._idleSprite);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void LateUpdate()
        {
            Vector3 screenPosition = worldCamera.WorldToScreenPoint(_body.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPosition, null, out Vector2 imagePosition))
            {
                _visualRoot.anchoredPosition = imagePosition - _imageRectTransform.anchoredPosition;
            }
        }

        void OnDisable()
        {
            StopRunSound();
            if (_takeAnimationRoutine != null)
            {
                StopCoroutine(_takeAnimationRoutine);
                _takeAnimationRoutine = null;
                _playingTakeAnimation = false;
            }
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        void UpdateRunSound(bool moving)
        {
            if (_runAudioSource == null)
            {
                return;
            }

            _runAudioSource.volume = GameSettings.SfxVolume;
            if (!moving || _runAudioClip == null)
            {
                StopRunSound();
                return;
            }

            if (_runAudioSource.clip != _runAudioClip)
            {
                _runAudioSource.clip = _runAudioClip;
            }
            if (!_runAudioSource.isPlaying)
            {
                _runAudioSource.Play();
            }
        }

        void StopRunSound()
        {
            if (_runAudioSource != null && _runAudioSource.isPlaying)
            {
                _runAudioSource.Stop();
            }
        }

        void StartTakeAnimation()
        {
            if (_takeFrames == null || _takeFrames.Length == 0)
            {
                SetSprite(_idleSprite);
                return;
            }

            if (_takeAnimationRoutine != null)
            {
                StopCoroutine(_takeAnimationRoutine);
            }

            _inputDirection = 0f;
            StopRunSound();
            _playingTakeAnimation = true;
            _takeAnimationRoutine = StartCoroutine(PlayTakeAnimation());
        }

        IEnumerator PlayTakeAnimation()
        {
            float frameDuration = 1f / takeAnimationFramesPerSecond;
            for (int i = 0; i < _takeFrames.Length; i++)
            {
                SetSprite(_takeFrames[i]);
                float elapsed = 0f;
                while (elapsed < frameDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            SetSprite(_idleSprite);
            _animationTimer = 0f;
            _frameIndex = 0;
            _playingTakeAnimation = false;
            _takeAnimationRoutine = null;
        }

        void SetSprite(Sprite sprite)
        {
            if (sprite == null) return;

            characterImage.sprite = sprite;
            _imageRectTransform.sizeDelta = sprite.rect.size * _imageScale;
        }

        static int CompareFrameNames(Sprite left, Sprite right)
        {
            return GetFrameNumber(left).CompareTo(GetFrameNumber(right));
        }

        static int GetFrameNumber(Sprite sprite)
        {
            string name = sprite.name;
            int separator = name.LastIndexOf('_');
            return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int number)
                ? number
                : int.MaxValue;
        }
    }
}
