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
        AudioClip _streetRunAudioClip;
        AudioClip _buildingRunAudioClip;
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
        GameObject _deadEngineerObject;
        Graphic _deadEngineerGraphic;
        Outline _deadEngineerOutline;
        GameObject _scene2ObjectsRoot;
        GameObject[] _scene2Objects = Array.Empty<GameObject>();
        Outline[] _scene2Outlines = Array.Empty<Outline>();
        GameObject[] _scene3Objects = Array.Empty<GameObject>();
        Outline[] _scene3Outlines = Array.Empty<Outline>();
        GameObject[] _scene4Objects = Array.Empty<GameObject>();
        Outline[] _scene4Outlines = Array.Empty<Outline>();
        readonly System.Collections.Generic.HashSet<GameObject> _interactedScene4Objects =
            new System.Collections.Generic.HashSet<GameObject>();
        bool _scene4ObjectsInitialized;
        GameObject _paintingObject;
        GameObject _safeObject;
        GameObject _drawersDeskObject;
        GameObject _encryptedDiaryObject;
        GameObject _closedHatchObject;
        GameObject _closedVentilationObject;
        GameObject _openVentilationObject;
        bool _ventilationOpened;
        GameObject _oilCanObject;
        GameObject _spannerInventoryObject;
        GameObject _criticalPressureGauge;
        GameObject _normalPressureGauge;
        GameObject _valveObject;
        GameObject _hatchObject;
        bool _criticalPressureGaugeExamined;
        bool _valveLubricated;
        bool _valveCompleted;
        float _valveRotationProgress;
        bool _turningValve;
        bool _scene3ObjectsInitialized;
        readonly System.Collections.Generic.HashSet<GameObject> _interactedScene3Objects =
            new System.Collections.Generic.HashSet<GameObject>();
        GameObject _spannerObject;
        GameObject _watchObject;
        bool _watchExamined;
        GameObject _dialogueWindow;
        Text _dialogueText;
        bool _dialogueOpen;
        bool _deadEngineerInteracted;
        bool _spannerInteracted;
        bool _clueSynthesisDialoguePending;
        bool _clueSynthesisDialogueShown;
        bool _boardConclusionDialoguePending;
        bool _boardConclusionDialogueShown;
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
            _streetRunAudioClip = Resources.Load<AudioClip>("Sound/RunAnimforStreet");
            _buildingRunAudioClip = Resources.Load<AudioClip>("Sound/RunAnimforBuilding");
            _runAudioClip = _streetRunAudioClip;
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
            ClueHintController.AttachToSceneClue();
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
            UpdateVentilationVisibility();

            if (IsIntroductionVisible())
            {
                _inputDirection = 0f;
                StopRunSound();
                SetInteractionHighlights(false);
                return;
            }

            if (_dialogueOpen || PauseMenuController.IsSafeMenuOpen)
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

            if (_turningValve)
            {
                _inputDirection = 0f;
                StopRunSound();
                if (Input.GetKey(KeyCode.E))
                {
                    TurnValve(Time.deltaTime);
                }
                else
                {
                    _turningValve = false;
                }
                UpdateInteractionHighlights();
                return;
            }

            _inputDirection = 0f;
            if (Input.GetKey(KeyCode.A)) _inputDirection -= 1f;
            if (Input.GetKey(KeyCode.D)) _inputDirection += 1f;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D))
            {
                ClueHintController.NotifyMovementInput();
            }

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

                if (_ventilationOpened && IsObjectInRange(_openVentilationObject))
                {
                    StartTakeAnimation();
                    PauseMenuController.ShowDevelopmentPlaceholder();
                    _inputDirection = 0f;
                    return;
                }

                if (!_ventilationOpened && IsObjectInRange(_closedVentilationObject))
                {
                    StartTakeAnimation();
                    PauseMenuController.OpenVentilationInteraction();
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_paintingObject))
                {
                    StartTakeAnimation();
                    _paintingObject.SetActive(false);
                    if (_safeObject != null) _safeObject.SetActive(true);
                    NotifyInteractiveObjectUsed(_paintingObject);
                    UpdateInteractionHighlights();
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_safeObject))
                {
                    StartTakeAnimation();
                    PauseMenuController.OpenSafeMenu();
                    _inputDirection = 0f;
                    return;
                }

                if (!PauseMenuController.HasBoardClueCard(6) && IsObjectInRange(_drawersDeskObject))
                {
                    StartTakeAnimation();
                    if (PauseMenuController.GrantBoardClueCard(6, _drawersDeskObject))
                    {
                        NotifyInteractiveObjectUsed(_drawersDeskObject);
                    }
                    UpdateInteractionHighlights();
                    _inputDirection = 0f;
                    return;
                }

                if (!PauseMenuController.HasBoardClueCard(7) && IsObjectInRange(_encryptedDiaryObject))
                {
                    StartTakeAnimation();
                    if (PauseMenuController.GrantBoardClueCard(7, _encryptedDiaryObject))
                    {
                        NotifyInteractiveObjectUsed(_encryptedDiaryObject);
                        _encryptedDiaryObject.SetActive(false);
                        if (_closedHatchObject != null) _closedHatchObject.SetActive(true);
                        PauseMenuController.StartPoisonTimer();
                    }
                    UpdateInteractionHighlights();
                    _inputDirection = 0f;
                    return;
                }



                if (IsDeadEngineerInRange())
                {
                    StartTakeAnimation();
                    InteractWithDeadEngineer();
                    _inputDirection = 0f;
                    return;
                }

                if (!PauseMenuController.HasBoardClueCard(3) && IsObjectInRange(_spannerObject))
                {
                    StartTakeAnimation();
                    InteractWithSpanner();
                    _inputDirection = 0f;
                    return;
                }

                if (!_watchExamined && IsObjectInRange(_watchObject))
                {
                    StartTakeAnimation();
                    InteractWithWatch();
                    _inputDirection = 0f;
                    return;
                }

                if (_valveCompleted && IsObjectInRange(_hatchObject))
                {
                    StartTakeAnimation();
                    PauseMenuController.TryEnterFourthLocation();
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_criticalPressureGauge))
                {
                    StartTakeAnimation();
                    _criticalPressureGaugeExamined = true;
                    OpenSceneObjectDialogue(LanguageLines.CriticalPressureGaugeDialogue);
                    UpdateInteractionHighlights();
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_normalPressureGauge))
                {
                    StartTakeAnimation();
                    OpenSceneObjectDialogue(LanguageLines.PressureNormalDialogue);
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_valveObject) && !_valveCompleted)
                {
                    StartTakeAnimation();
                    if (_valveLubricated)
                    {
                        _turningValve = true;
                    }
                    else if (PauseMenuController.HasInventoryItem("OilCan"))
                    {
                        PauseMenuController.OpenValveInteraction();
                    }
                    else
                    {
                        OpenSceneObjectDialogue(LanguageLines.ValveStuckDialogue);
                    }
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_oilCanObject) &&
                    PauseMenuController.TryAddInventoryItem(_oilCanObject))
                {
                    NotifyInteractiveObjectUsed(_oilCanObject);
                    StartTakeAnimation();
                    _inputDirection = 0f;
                    return;
                }

                if (IsObjectInRange(_spannerInventoryObject) &&
                    PauseMenuController.TryAddInventoryItem(_spannerInventoryObject))
                {
                    NotifyInteractiveObjectUsed(_spannerInventoryObject);
                    StartTakeAnimation();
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
            if (_deadEngineerObject == null)
            {
                _deadEngineerObject = GameObject.Find("DeadEngineer");
                _deadEngineerGraphic = FindGraphic(_deadEngineerObject);
                _deadEngineerOutline = ConfigureOutline(_deadEngineerGraphic);
            }

            GameObject canvas = GameObject.Find("Canvas");
            if (_scene2ObjectsRoot == null)
            {
                Transform scene2 = canvas != null
                    ? canvas.transform.Find("InteractiveObjects/Scene2_1")
                    : null;
                if (scene2 != null)
                {
                    _scene2ObjectsRoot = scene2.gameObject;
                    _spannerObject = scene2.Find("SpannerforOutlining")?.gameObject;
                    _watchObject = scene2.Find("Watch")?.gameObject;
                    _scene2Objects = new GameObject[scene2.childCount];
                    _scene2Outlines = new Outline[scene2.childCount];
                    for (int i = 0; i < scene2.childCount; i++)
                    {
                        GameObject sceneObject = scene2.GetChild(i).gameObject;
                        _scene2Objects[i] = sceneObject;
                        _scene2Outlines[i] = ConfigureOutline(FindGraphic(sceneObject));
                    }
                }
            }

            if (!_scene3ObjectsInitialized)
            {
                Transform scene3 = canvas != null
                    ? canvas.transform.Find("InteractiveObjects/Scene2_2")
                    : null;
                if (scene3 != null)
                {
                    _scene3ObjectsInitialized = true;
                    _oilCanObject = scene3.Find("OilCan")?.gameObject;
                    _spannerInventoryObject = scene3.Find("SpannerforInventory")?.gameObject;
                    _criticalPressureGauge = scene3.Find("CriticalPressureGauge")?.gameObject;
                    _normalPressureGauge = scene3.Find("NormalPressureGauge")?.gameObject;
                    _valveObject = scene3.Find("Valve")?.gameObject;
                    _hatchObject = scene3.Find("Hatch")?.gameObject;
                    ApplyValveRotation();
                    _scene3Objects = new GameObject[scene3.childCount];
                    _scene3Outlines = new Outline[scene3.childCount];
                    for (int i = 0; i < scene3.childCount; i++)
                    {
                        GameObject sceneObject = scene3.GetChild(i).gameObject;
                        _scene3Objects[i] = sceneObject;
                        _scene3Outlines[i] = ConfigureOutline(FindGraphic(sceneObject));
                    }
                }
            }

            if (!_scene4ObjectsInitialized)
            {
                Transform scene4 = canvas != null
                    ? canvas.transform.Find("InteractiveObjects/Scene3_1")
                    : null;
                if (scene4 != null)
                {
                    _scene4ObjectsInitialized = true;
                    _paintingObject = scene4.Find("Painting")?.gameObject;
                    _safeObject = scene4.Find("Safe")?.gameObject;
                    _drawersDeskObject = scene4.Find("DrawersDesk")?.gameObject;
                    _encryptedDiaryObject = scene4.Find("EncryptedDiaryofEngineer")?.gameObject;
                    _closedHatchObject = scene4.Find("ClosedHatch")?.gameObject;
                    _closedVentilationObject = scene4.Find("ClosedVentilation")?.gameObject;
                    _openVentilationObject = scene4.Find("OpenVentilation")?.gameObject;
                    _ventilationOpened = _openVentilationObject != null && _openVentilationObject.activeSelf;
                    if (_safeObject != null)
                    {
                        _safeObject.SetActive(false);
                    }

                    var scene4Objects = new System.Collections.Generic.List<GameObject>();
                    var scene4Outlines = new System.Collections.Generic.List<Outline>();
                    for (int i = 0; i < scene4.childCount; i++)
                    {
                        GameObject sceneObject = scene4.GetChild(i).gameObject;
                        if (sceneObject.name == "ClosedHatch" || sceneObject.name == "OpenVentilation") continue;
                        scene4Objects.Add(sceneObject);
                        scene4Outlines.Add(ConfigureOutline(FindGraphic(sceneObject)));
                    }
                    _scene4Objects = scene4Objects.ToArray();
                    _scene4Outlines = scene4Outlines.ToArray();
                }
            }
        }

        void UpdateVentilationVisibility()
        {
            if (_closedVentilationObject == null) return;

            bool diaryCollected = PauseMenuController.HasBoardClueCard(7);
            _closedVentilationObject.SetActive(diaryCollected && !_ventilationOpened);
        }

        Graphic FindGraphic(GameObject target)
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

        bool IsDeadEngineerInRange()
        {
            return !PauseMenuController.HasBoardClueCard(2) && IsObjectInRange(_deadEngineerObject);
        }

        void InteractWithSpanner()
        {
            if (OpenSceneObjectDialogue(LanguageLines.SpannerBloodDialogue))
            {
                _spannerInteracted = true;
                ClueHintController.NotifySpannerInteraction();
                TryShowClueSynthesisDialogue();
                PauseMenuController.GrantBoardClueCard(3, _spannerObject);
                UpdateInteractionHighlights();
            }
        }

        void InteractWithWatch()
        {
            if (OpenSceneObjectDialogue(LanguageLines.WatchDialogue))
            {
                _watchExamined = true;
                UpdateInteractionHighlights();
            }
        }

        bool OpenSceneObjectDialogue(int lineNumber)
        {
            PrepareDialogueWindow();
            if (_dialogueWindow == null || _dialogueText == null)
            {
                Debug.LogWarning("DialogueWindow or DialogueTextPlaceholder was not found.", this);
                return false;
            }

            var introduction = GameObject.Find("Introduction");
            if (introduction != null && _dialogueWindow.transform.IsChildOf(introduction.transform)) return false;

            _dialogueText.text = Localization.Get(lineNumber);
            _dialogueWindow.SetActive(true);
            _dialogueOpen = true;
            PauseMenuController.SetDialogueVisible(true);
            return true;
        }

        void InteractWithDeadEngineer()
        {
            _deadEngineerInteracted = true;
            ClueHintController.NotifyDeadEngineerInteraction();
            if (!PauseMenuController.HasBoardClueCard(1))
            {
                PauseMenuController.GrantBoardClueCard(1, _deadEngineerObject);
                OpenDeadEngineerDialogue();
                TryShowClueSynthesisDialogue();
                return;
            }

            if (PauseMenuController.GrantBoardClueCard(2, _deadEngineerObject))
            {
                UpdateInteractionHighlights();
            }
            TryShowClueSynthesisDialogue();
        }

        void OpenDeadEngineerDialogue()
        {
            PrepareDialogueWindow();
            if (_dialogueWindow == null || _dialogueText == null)
            {
                Debug.LogWarning("DialogueWindow or DialogueTextPlaceholder was not found.", this);
                return;
            }

            var introduction = GameObject.Find("Introduction");
            if (introduction != null && _dialogueWindow.transform.IsChildOf(introduction.transform)) return;

            _dialogueText.text = Localization.Get(LanguageLines.DeadEngineerDialogue);
            _dialogueWindow.SetActive(true);
            _dialogueOpen = true;
            PauseMenuController.SetDialogueVisible(true);
            if (_deadEngineerOutline != null) _deadEngineerOutline.enabled = false;
        }

        bool IsObjectInRange(GameObject target)
        {
            if (target == null || !target.activeInHierarchy)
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
            UpdateScene2Highlights(true);
            if (_lockOutline != null)
            {
                _lockOutline.enabled = !_doorUnlocked && IsLockInRange();
            }
            if (_carOutline != null)
            {
                _carOutline.enabled = _carUnlocked && !_keyCollected && IsCarInRange();
            }
            if (_deadEngineerOutline != null && !IsScene2Object(_deadEngineerObject))
            {
                _deadEngineerOutline.enabled = !_doorUnlocked && IsDeadEngineerInRange();
            }
        }

        void SetInteractionHighlights(bool visible)
        {
            UpdateScene2Highlights(visible);
            if (_lockOutline != null)
            {
                _lockOutline.enabled = visible && !_doorUnlocked && IsLockInRange();
            }
            if (_carOutline != null)
            {
                _carOutline.enabled = visible && _carUnlocked && !_keyCollected && IsCarInRange();
            }
            if (_deadEngineerOutline != null && !IsScene2Object(_deadEngineerObject))
            {
                _deadEngineerOutline.enabled = visible && !_doorUnlocked && IsDeadEngineerInRange();
            }
        }

        void UpdateScene2Highlights(bool visible)
        {
            if (_scene2Objects != null && _scene2Outlines != null)
            {
                for (int i = 0; i < _scene2Objects.Length; i++)
                {
                    GameObject sceneObject = _scene2Objects[i];
                    Outline outline = _scene2Outlines[i];
                    if (outline != null)
                    {
                        bool alreadyExamined = sceneObject == _deadEngineerObject
                            ? PauseMenuController.HasBoardClueCard(2)
                            : sceneObject == _spannerObject
                                ? PauseMenuController.HasBoardClueCard(3)
                                : sceneObject == _watchObject && _watchExamined;
                        outline.enabled = visible && !alreadyExamined && sceneObject != null &&
                                          sceneObject.activeInHierarchy && IsObjectInRange(sceneObject);
                    }
                }
            }

            if (_scene3Objects != null && _scene3Outlines != null)
            {
                for (int i = 0; i < _scene3Objects.Length; i++)
                {
                    GameObject sceneObject = _scene3Objects[i];
                    Outline outline = _scene3Outlines[i];
                    if (outline != null)
                    {
                        bool alreadyExamined = _interactedScene3Objects.Contains(sceneObject) ||
                                               (sceneObject == _valveObject && _valveCompleted) ||
                                               (sceneObject == _hatchObject && !_valveCompleted);
                        outline.enabled = visible && sceneObject != null && !alreadyExamined &&
                                          sceneObject.activeInHierarchy && IsObjectInRange(sceneObject);
                    }
                }
            }

            if (_scene4Objects == null || _scene4Outlines == null) return;
            for (int i = 0; i < _scene4Objects.Length; i++)
            {
                GameObject sceneObject = _scene4Objects[i];
                Outline outline = _scene4Outlines[i];
                if (outline != null)
                {
                    bool alreadyUsed = _interactedScene4Objects.Contains(sceneObject) ||
                                       (sceneObject == _drawersDeskObject && PauseMenuController.HasBoardClueCard(6)) ||
                                       (sceneObject == _encryptedDiaryObject && PauseMenuController.HasBoardClueCard(7)) ||
                                       (sceneObject == _closedVentilationObject && _ventilationOpened);
                    outline.enabled = visible && sceneObject != null && !alreadyUsed &&
                                      sceneObject.activeInHierarchy && IsObjectInRange(sceneObject);
                }
            }
        }

        public static void ApplyPressureState(bool lubricated, bool completed, float rotationProgress)
        {
            if (_instance == null) return;
            _instance._valveLubricated = lubricated;
            _instance._valveCompleted = completed;
            _instance._valveRotationProgress = Mathf.Clamp(rotationProgress, 0f, 720f);
            _instance._turningValve = false;
            _instance.ApplyValveRotation();
            PauseMenuController.SetPressureNormalized(completed);
            _instance.UpdateInteractionHighlights();
        }

        public static void NotifyValveLubricated()
        {
            if (_instance == null) return;
            _instance._valveLubricated = true;
            _instance._valveCompleted = false;
            _instance._turningValve = false;
            _instance.UpdateInteractionHighlights();
        }

        public static void NotifyValveInteractionRejected()
        {
            if (_instance == null) return;
            _instance.OpenSceneObjectDialogue(LanguageLines.ValveStuckDialogue);
            _instance.UpdateInteractionHighlights();
        }

        void ApplyValveRotation()
        {
            if (_valveObject == null) return;
            RectTransform valveRect = _valveObject.transform as RectTransform;
            if (valveRect != null)
            {
                valveRect.localRotation = Quaternion.Euler(0f, 0f, _valveRotationProgress);
            }
        }

        void TurnValve(float deltaTime)
        {
            if (!_valveLubricated || _valveCompleted || _valveObject == null) return;

            _valveRotationProgress = Mathf.Min(720f, _valveRotationProgress + 180f * deltaTime);
            ApplyValveRotation();
            if (_valveRotationProgress < 720f) return;

            _valveCompleted = true;
            _turningValve = false;
            _criticalPressureGaugeExamined = true;
            _interactedScene3Objects.Add(_valveObject);
            PauseMenuController.SetPressureNormalized(true);
            UpdateInteractionHighlights();
            OpenSceneObjectDialogue(LanguageLines.PressureNormalDialogue);
        }

        public static void NotifyVentilationOpened()
        {
            if (_instance == null) return;
            _instance._ventilationOpened = true;
            if (_instance._closedVentilationObject != null)
                _instance._closedVentilationObject.SetActive(false);
            if (_instance._openVentilationObject != null)
                _instance._openVentilationObject.SetActive(true);
            NotifyInteractiveObjectUsed(_instance._closedVentilationObject);
            _instance.UpdateInteractionHighlights();
        }

        public static void NotifyInteractiveObjectUsed(GameObject target)
        {
            if (_instance == null || target == null) return;
            for (int i = 0; i < _instance._scene4Objects.Length; i++)
            {
                GameObject sceneObject = _instance._scene4Objects[i];
                if (sceneObject == target || (sceneObject != null && target.transform.IsChildOf(sceneObject.transform)))
                {
                    _instance._interactedScene4Objects.Add(sceneObject);
                    if (_instance._scene4Outlines[i] != null)
                        _instance._scene4Outlines[i].enabled = false;
                    return;
                }
            }
            for (int i = 0; i < _instance._scene3Objects.Length; i++)
            {
                GameObject sceneObject = _instance._scene3Objects[i];
                if (sceneObject == target || (sceneObject != null && target.transform.IsChildOf(sceneObject.transform)))
                {
                    _instance._interactedScene3Objects.Add(sceneObject);
                    if (_instance._scene3Outlines[i] != null)
                        _instance._scene3Outlines[i].enabled = false;
                    return;
                }
            }
        }

        bool IsScene2Object(GameObject target)
        {
            return target != null && _scene2ObjectsRoot != null &&
                   target.transform.IsChildOf(_scene2ObjectsRoot.transform);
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
            TryShowClueSynthesisDialogue();
            TryShowBoardConclusionDialogue();
        }

        void TryShowClueSynthesisDialogue()
        {
            if (_clueSynthesisDialogueShown || !_deadEngineerInteracted || !_spannerInteracted)
            {
                return;
            }

            _clueSynthesisDialoguePending = true;
            if (_dialogueOpen) return;

            if (ShowDialogue(LanguageLines.ClueSynthesisDialogue))
            {
                _clueSynthesisDialoguePending = false;
                _clueSynthesisDialogueShown = true;
            }
        }

        void TryShowBoardConclusionDialogue()
        {
            if (!_boardConclusionDialoguePending || _boardConclusionDialogueShown || _dialogueOpen) return;
            if (ShowDialogue(LanguageLines.BoardConclusionDialogue))
            {
                _boardConclusionDialoguePending = false;
                _boardConclusionDialogueShown = true;
            }
        }

        bool ShowDialogue(int lineNumber)
        {
            PrepareDialogueWindow();
            if (_dialogueWindow == null || _dialogueText == null)
            {
                Debug.LogWarning("DialogueWindow or DialogueTextPlaceholder was not found.", this);
                return false;
            }

            var introduction = GameObject.Find("Introduction");
            if (introduction != null && _dialogueWindow.transform.IsChildOf(introduction.transform)) return false;

            _dialogueText.text = Localization.Get(lineNumber);
            _dialogueWindow.SetActive(true);
            _dialogueOpen = true;
            PauseMenuController.SetDialogueVisible(true);
            return true;
        }

        public static void NotifyInvestigationBoardClosed(bool reportAndWrenchConnected)
        {
            if (_instance == null || !reportAndWrenchConnected || _instance._boardConclusionDialogueShown)
            {
                return;
            }

            PauseMenuController.UnlockThirdLocation();
            _instance._boardConclusionDialoguePending = true;
            _instance.TryShowBoardConclusionDialogue();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryStartDoorTransition(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            TryStartDoorTransition(other);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null) return;
            if (collision.gameObject.name == "LeftBarrier")
            {
                PauseMenuController.TryReturnToPreviousLocation(collision.gameObject);
            }
            else if (collision.gameObject.name == "RightBarrier")
            {
                PauseMenuController.TryAdvanceToThirdLocation(collision.gameObject);
            }
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            if (collision == null) return;
            if (collision.gameObject.name == "LeftBarrier")
            {
                PauseMenuController.TryReturnToPreviousLocation(collision.gameObject);
            }
            else if (collision.gameObject.name == "RightBarrier")
            {
                PauseMenuController.TryAdvanceToThirdLocation(collision.gameObject);
            }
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
            data.watchExamined = _instance._watchExamined;
            data.deadEngineerInteracted = _instance._deadEngineerInteracted;
            data.spannerInteracted = _instance._spannerInteracted;
            data.clueSynthesisDialogueShown = _instance._clueSynthesisDialogueShown;
            data.boardConclusionDialogueShown = _instance._boardConclusionDialogueShown;
            data.criticalPressureGaugeExamined = _instance._criticalPressureGaugeExamined;
            data.valveLubricated = _instance._valveLubricated;
            data.valveCompleted = _instance._valveCompleted;
            data.valveRotationProgress = _instance._valveRotationProgress;
            return true;
        }

        public static void ApplySaveData(GameSaveData data)
        {
            if (_instance == null || data == null) return;
            _instance.FindInteractiveObjectsIfNeeded();
            _instance._ventilationOpened = _instance._openVentilationObject != null &&
                                          _instance._openVentilationObject.activeSelf;
            _instance._body.position = new Vector2(data.playerX, data.playerY);
            _instance._body.linearVelocity = Vector2.zero;
            _instance._carUnlocked = data.carUnlocked;
            _instance._keyCollected = data.keyCollected;
            _instance._doorUnlocked = data.doorUnlocked;
            _instance._watchExamined = data.watchExamined;
            _instance._deadEngineerInteracted = data.deadEngineerInteracted;
            _instance._spannerInteracted = data.spannerInteracted;
            _instance._clueSynthesisDialogueShown = data.clueSynthesisDialogueShown;
            _instance._boardConclusionDialogueShown = data.boardConclusionDialogueShown;
            _instance._criticalPressureGaugeExamined = data.criticalPressureGaugeExamined;
            _instance._valveLubricated = data.valveLubricated;
            _instance._valveCompleted = data.valveCompleted;
            _instance._valveRotationProgress = Mathf.Clamp(data.valveRotationProgress, 0f, 720f);
            _instance._turningValve = false;
            _instance.ApplyValveRotation();
            PauseMenuController.SetPressureNormalized(_instance._valveCompleted);
            _instance._boardConclusionDialoguePending = false;
            _instance._clueSynthesisDialoguePending =
                !_instance._clueSynthesisDialogueShown && _instance._deadEngineerInteracted && _instance._spannerInteracted;
            _instance.UpdateInteractionHighlights();
        }

        public static bool HasInstance => _instance != null;

        public static Vector2 WorldPosition => _instance != null && _instance._body != null
            ? _instance._body.position
            : Vector2.zero;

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
            _instance.ResetMovementAfterTeleport();
        }

        void ResetMovementAfterTeleport()
        {
            _body.linearVelocity = Vector2.zero;
            _inputDirection = 0f;
            _animationTimer = 0f;
            _frameIndex = 0;
            SetSprite(_idleSprite);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void LateUpdate()
        {
            Vector3 screenPosition = worldCamera.WorldToScreenPoint(_body.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPosition, null, out Vector2 cameraImagePosition))
            {
                _visualRoot.anchoredPosition = cameraImagePosition - _imageRectTransform.anchoredPosition;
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

        public static void SetLocationRunSound(bool secondLocation)
        {
            if (_instance == null) return;
            AudioClip nextClip = secondLocation
                ? _instance._buildingRunAudioClip
                : _instance._streetRunAudioClip;
            if (_instance._runAudioClip == nextClip) return;
            _instance.StopRunSound();
            _instance._runAudioClip = nextClip;
            if (_instance._runAudioSource != null)
            {
                _instance._runAudioSource.clip = nextClip;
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
