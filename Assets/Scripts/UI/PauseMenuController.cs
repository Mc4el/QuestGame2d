using System;
using System.Collections;
using System.Collections.Generic;
using QuestMenu.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Pause menu for gameplay scenes. The UI is created at runtime over the game.</summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        static PauseMenuController _instance;

        RectTransform _overlayRoot;
        RawImage _blurImage;
        RectTransform _boardRoot;
        RectTransform _boardContentRoot;
        RectTransform _inventoryRoot;
        RectTransform[] _inventorySlots;
        Image[] _inventoryItems;
        RectTransform _lockInteractionRoot;
        RectTransform _lockPanel;
        RectTransform _lockItemSlot;
        Image _lockItemImage;
        Image _lockDim;
        RawImage _lockBlurImage;
        RectTransform _safeMenuRoot;
        RawImage _safeMenuBlurImage;
        bool _safeMenuOpen;
        Coroutine _safeMenuRoutine;
        readonly int[] _safeCodeDigits = new int[4];
        readonly TextMeshProUGUI[] _safeCodeDigitLabels = new TextMeshProUGUI[4];
        GameObject _rightDoorOpen;
        GameObject _leftDoorOpen;
        GameObject _background;
        GameObject _interactiveObjects;
        GameObject[] _currentSceneInteractiveObjects;
        readonly Dictionary<GameObject, bool> _firstLocationObjectStates = new Dictionary<GameObject, bool>();
        GameObject _secondLocationObjects;
        GameObject _thirdLocationObjects;
        GameObject _fourthLocationObjects;
        bool _firstLocationStatesCached;
        GameObject _leftBarrier;
        GameObject _rightBarrier;
        GameObject _nextBackgroundBarrier;
        bool _doorUnlocked;
        int _locationIndex = 1;
        bool _thirdLocationUnlocked;
        bool _inSecondLocation;
        bool _transitionRunning;
        RawImage _boardBlurImage;
        RawImage _flashlightImage;
        Texture2D _flashlightTexture;
        Material _flashlightMaterial;
        RawImage _poisonImage;
        Material _poisonMaterial;
        RectTransform _deathScreenRoot;
        bool _deathScreenOpen;
        bool _poisonTimerActive;
        float _poisonTimeRemaining;
        Vector2 _flashlightCenter = new Vector2(0.5f, 0.5f);
        static readonly int FlashlightCenterId = Shader.PropertyToID("_LightCenter");
        MenuButton _pauseButton;
        MenuButton _boardButton;
        MenuButton _previousBoardPageButton;
        MenuButton _nextBoardPageButton;
        Image _previousBoardPagePlate;
        Image _nextBoardPagePlate;
        SettingsOverlay _settings;
        Texture2D _blurTexture;
        AudioSource _rainAudioSource;
        bool _isOpen;
        bool _isOpening;
        bool _boardIsOpen;
        bool _boardIsOpening;
        bool _dialogueVisible;
        bool _lockInteractionOpen;
        bool _keyInLockSlot;
        bool _itemInLockSlot;
        bool _valveInteractionMode;
        bool _ventilationInteractionMode;
        bool _pressureNormalized;
        int _stagedItemInventorySlot = -1;
        Image _actionProgressFill;
        bool _ventilationActionRunning;
        bool _ventilationActionHeld;
        float _ventilationActionDuration = 5.5f;
        RectTransform _actionProgressBackground;
        RectTransform _useButtonRect;
        RectTransform _developmentPlaceholderRoot;
        float _ventilationActionElapsed;
        int _keyInventorySlot = -1;
        int _boardRootSiblingIndex;
        int _pauseButtonSiblingIndex;
        int _boardButtonSiblingIndex;
        float _previousTimeScale = 1f;
        Coroutine _openRoutine;
        Coroutine _boardOpenRoutine;
        Coroutine _lockInteractionRoutine;
        const int MaxBoardCards = 64;
        const int BoardCardsPerPage = 3;
        int _boardPage;
        Image[] _trayCards;
        readonly List<int> _boardInventoryCards = new List<int>();
        int[] _visibleBoardCardIds = new int[BoardCardsPerPage];
        RectTransform _boardWorkArea;
        RectTransform _boardThreadRoot;
        RectTransform _boardPlacedCardsRoot;
        Sprite _boardCardArt;
        Sprite _boardCardBackArt;
        readonly HashSet<int> _placedBoardCardNumbers = new HashSet<int>();
        readonly List<BoardThreadSave> _boardThreads = new List<BoardThreadSave>();
        RectTransform _selectedBoardCard;
        RectTransform _loadOverlay;
        RectTransform _loadListRoot;
        RectTransform _loadViewport;
        readonly List<MenuButton> _loadSlots = new List<MenuButton>();
        readonly List<int> _loadSlotNumbers = new List<int>();
        readonly List<int> _loadSaveNumbers = new List<int>();
        TextMeshProUGUI _loadEmptyText;
        int _loadSelection;
        int _loadFirstVisible;
        bool _gameStateApplied;
        string _currentSceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneLoader()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForGameScene()
        {
            EnsureInstalledForScene(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureInstalledForScene(scene);
        }

        static void EnsureInstalledForScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.name != "Game")
            {
                return;
            }

            if (_instance != null && _instance.gameObject.scene == scene)
            {
                return;
            }

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<PauseMenuController>(true) != null)
                {
                    return;
                }
            }

            var controllerObject = new GameObject("PauseMenuController");
            SceneManager.MoveGameObjectToScene(controllerObject, scene);
            controllerObject.AddComponent<PauseMenuController>();
        }

        void Awake()
        {
            _instance = this;
            GameSettings.Load();
            GameSettings.ApplyAudio();
            EnsureEventSystem();
            MenuAudio.Install(gameObject, false);
            Build();
            InitializeDoorObjects();
            ApplyLocationVisuals(1);
            StartFirstLocationRain();
            _currentSceneName = SceneManager.GetActiveScene().name;
            StartCoroutine(ApplyPendingSaveAfterPlayerReady());
        }

        void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            if (_isOpen || _isOpening || _boardIsOpen || _boardIsOpening || _lockInteractionOpen || _safeMenuOpen)
            {
                Time.timeScale = _previousTimeScale;
            }
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
            }
            if (_flashlightTexture != null) Destroy(_flashlightTexture);
            if (_flashlightMaterial != null) Destroy(_flashlightMaterial);
            if (_poisonMaterial != null) Destroy(_poisonMaterial);
        }

        void Update()
        {
            UpdatePoisonTimer();
            bool introductionVisible = IsIntroductionVisible();
            if (_pauseButton != null)
            {
                _pauseButton.Root.gameObject.SetActive(!introductionVisible && !_boardIsOpen && !_isOpen);
            }
            if (_boardButton != null)
            {
                _boardButton.Root.gameObject.SetActive(!introductionVisible && !_isOpen);
            }
            if (_inventoryRoot != null)
            {
                bool shouldShowInventory = !introductionVisible && !_dialogueVisible;
                if (_inventoryRoot.gameObject.activeSelf != shouldShowInventory)
                {
                    _inventoryRoot.gameObject.SetActive(shouldShowInventory);
                }
            }
            UpdateFlashlightPosition();

            if (Input.GetKeyDown(KeyCode.Tab) && !_deathScreenOpen && !introductionVisible && !_isOpen && !_boardIsOpen && !_lockInteractionOpen && !_safeMenuOpen)
            {
                OpenBoard();
            }

            if (_developmentPlaceholderRoot != null && _developmentPlaceholderRoot.gameObject.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                    _developmentPlaceholderRoot.gameObject.SetActive(false);
                return;
            }

            if (_lockInteractionOpen)
            {
                UpdateLockInteractionAction();
                if (Input.GetKeyDown(KeyCode.Escape)) CloseLockInteraction(false);
                return;
            }

            if (_loadOverlay != null && _loadOverlay.gameObject.activeSelf)
            {
                HandleLoadMenuInput();
                if (!_deathScreenOpen && Input.GetKeyDown(KeyCode.Escape)) CloseLoadMenu();
                return;
            }

            if (_deathScreenOpen) return;
            if (!Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            if (_safeMenuOpen)
            {
                CloseSafeMenu();
                return;
            }

            if (_boardIsOpen)
            {
                if (!_boardIsOpening)
                {
                    CloseBoard();
                }
                return;
            }

            if (!_isOpen)
            {
                if (!introductionVisible)
                {
                    Open();
                }
                return;
            }

            if (_settings != null && _settings.IsOpen)
            {
                _settings.Close();
            }
            else if (!_isOpening)
            {
                Close();
            }
        }

        public static void SetDialogueVisible(bool visible)
        {
            if (_instance != null)
            {
                _instance._dialogueVisible = visible;
                bool introductionVisible = IsIntroductionVisible();
                if (_instance._inventoryRoot != null)
                {
                    _instance._inventoryRoot.gameObject.SetActive(!introductionVisible && !visible);
                }
            }
        }

        void Build()
        {
            var canvasObject = new GameObject("PauseMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var iconArt = Resources.Load<Sprite>("UI/SettingsButton");
            _pauseButton = UIFactory.CreateButton(canvasObject.transform, "PauseButton", string.Empty, 24f, iconArt);
            UIFactory.Place(_pauseButton.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(3f, -3f), new Vector2(90f, 94f));
            _pauseButton.Label.gameObject.SetActive(false);
            _pauseButton.Button.onClick.AddListener(Open);

            var boardIcon = Resources.Load<Sprite>("UI/BoardsButton");
            _boardButton = UIFactory.CreateButton(canvasObject.transform, "BoardButton", string.Empty, 24f, boardIcon);
            UIFactory.Place(_boardButton.Root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-3f, -3f), new Vector2(121f, 162f));
            _boardButton.Label.gameObject.SetActive(false);
            _boardButton.Button.onClick.AddListener(OpenBoard);

            _boardRoot = UIFactory.CreateRect("BoardOverlay", canvasObject.transform);
            UIFactory.Stretch(_boardRoot);
            _boardRoot.gameObject.SetActive(true);
            BuildInventorySlots(canvasObject.transform);

            _overlayRoot = UIFactory.CreateRect("PauseOverlay", canvasObject.transform);
            UIFactory.Stretch(_overlayRoot);

            var blurObject = new GameObject("BlurredBackground", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(_overlayRoot, false);
            UIFactory.Stretch((RectTransform)blurObject.transform);
            _blurImage = blurObject.GetComponent<RawImage>();
            _blurImage.raycastTarget = false;

            var dim = UIFactory.CreateImage(_overlayRoot, "Dim", null, new Color(0f, 0f, 0f, 0.38f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var buttons = UIFactory.CreateRect("PauseButtons", _overlayRoot);
            UIFactory.Place(buttons, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 520f));
            UIFactory.AddVerticalLayout(buttons, 12f, null, TextAnchor.MiddleCenter);

            AddPauseButton(buttons, "Resume", LanguageLines.ResumeGame, Resume);
            AddPauseButton(buttons, "Save", LanguageLines.PauseSave, SaveCurrentGame);
            AddPauseButton(buttons, "Load", LanguageLines.PauseLoad, OpenLoadMenu);
            AddPauseButton(buttons, "Settings", LanguageLines.Settings, OpenSettings);
            AddPauseButton(buttons, "MainMenu", LanguageLines.ExitToMenu, ExitToMenu);
            AddPauseButton(buttons, "Quit", LanguageLines.ExitGame, QuitGame);

            _settings = new SettingsOverlay(_overlayRoot, _overlayRoot, _pauseButton.Button);
            _overlayRoot.gameObject.SetActive(false);

            Transform gameCanvas = FindSceneObjectByPath("Canvas")?.transform;
            BuildFlashlight(gameCanvas != null ? gameCanvas : canvasObject.transform);
            BuildPoisonOverlay(gameCanvas != null ? gameCanvas : canvasObject.transform);
            BuildBoard();
            BuildLockInteraction(canvasObject.transform);
            ArrangeBoardLockInventoryOrder();
            BuildSafeMenu(canvasObject.transform);
            BuildLoadMenu(canvasObject.transform);
            BuildDeathScreen(canvasObject.transform);
        }

        MenuButton AddPauseButton(Transform parent, string name, int line, UnityEngine.Events.UnityAction action)
        {
            var button = UIFactory.CreateButton(parent, name, string.Empty, 30f, UISprites.ButtonArt);
            LocalizedText.Bind(button.Label, line);
            button.Label.font = MenuTheme.MainMenuButtonFont;
            button.Label.color = MenuTheme.MainMenuButtonText;
            button.Label.fontStyle = FontStyles.Bold;
            var layout = button.Root.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 520f;
            layout.minWidth = 520f;
            layout.preferredHeight = 68f;
            layout.minHeight = 68f;
            if (action != null)
            {
                button.Button.onClick.AddListener(action);
            }
            return button;
        }

        void BuildLoadMenu(Transform canvas)
        {
            _loadOverlay = UIFactory.CreateRect("LoadGameOverlay", canvas);
            UIFactory.Stretch(_loadOverlay);
            var dim = UIFactory.CreateImage(_loadOverlay, "Dim", null, new Color(0f, 0f, 0f, 0.75f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var panel = UIFactory.CreateImage(_loadOverlay, "Panel", UISprites.SaveMenuBackground, Color.white);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1920f, 1080f));
            var title = UIFactory.CreateText(panel.transform, "Title", Localization.Get(LanguageLines.PauseLoad),
                44f, MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Bold,
                MenuTheme.MainMenuButtonFont);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(900f, 60f));

            var back = UIFactory.CreateButton(panel.transform, "Back", string.Empty, 30f, UISprites.ButtonArt);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            StyleMainMenuButton(back);
            UIFactory.Place(back.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -28f), new Vector2(240f, 68f));
            back.Button.onClick.AddListener(CloseLoadMenu);

            _loadViewport = UIFactory.CreateRect("SlotViewport", panel.transform);
            UIFactory.Place(_loadViewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -15f), new Vector2(980f, 580f));
            var maskImage = _loadViewport.gameObject.AddComponent<Image>();
            maskImage.sprite = UISprites.Rounded;
            maskImage.type = Image.Type.Sliced;
            maskImage.color = new Color(1f, 1f, 1f, 0.01f);
            maskImage.raycastTarget = true;
            _loadViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            _loadEmptyText = UIFactory.CreateText(_loadViewport, "EmptySaves", string.Empty, 34f,
                MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Normal,
                MenuTheme.MainMenuButtonFont);
            LocalizedText.Bind(_loadEmptyText, LanguageLines.NoSavesInSlot);
            UIFactory.Place(_loadEmptyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(850f, 100f));
            _loadEmptyText.gameObject.SetActive(false);

            _loadListRoot = UIFactory.CreateRect("SlotList", _loadViewport);
            _loadListRoot.anchorMin = new Vector2(0f, 1f);
            _loadListRoot.anchorMax = new Vector2(1f, 1f);
            _loadListRoot.pivot = new Vector2(0.5f, 1f);
            _loadListRoot.anchoredPosition = Vector2.zero;
            _loadListRoot.sizeDelta = new Vector2(0f, 0f);
            UIFactory.AddVerticalLayout(_loadListRoot, 18f, null, TextAnchor.UpperCenter);

            _loadOverlay.gameObject.SetActive(false);
        }

        void BuildPoisonOverlay(Transform canvas)
        {
            Shader shader = Resources.Load<Shader>("FlashlightCircle");
            if (shader == null)
            {
                Debug.LogError("Resources/FlashlightCircle.shader was not found; poison vignette cannot be displayed.", this);
                return;
            }

            _poisonMaterial = new Material(shader);
            _poisonMaterial.SetColor("_Color", new Color(0.05f, 0.85f, 0.08f, 1f));
            _poisonMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
            _poisonMaterial.SetFloat("_Radius", 1.4f);
            _poisonMaterial.SetFloat("_Softness", 0.3f);
            _poisonMaterial.SetVector(FlashlightCenterId, new Vector4(0.5f, 0.5f, 0f, 0f));

            var root = UIFactory.CreateRect("PoisonVignette", canvas);
            UIFactory.Stretch(root);
            _poisonImage = root.gameObject.AddComponent<RawImage>();
            _poisonImage.texture = Texture2D.whiteTexture;
            _poisonImage.material = _poisonMaterial;
            _poisonImage.raycastTarget = false;
            Transform playerVisual = canvas.Find("PlayerVisual");
            Transform flashlight = canvas.Find("FlashlightDarkness");
            if (flashlight != null)
            {
                root.SetSiblingIndex(flashlight.GetSiblingIndex() + 1);
            }
            else if (playerVisual != null)
            {
                root.SetSiblingIndex(playerVisual.GetSiblingIndex() + 1);
            }
            else
            {
                root.SetAsLastSibling();
            }
            root.gameObject.SetActive(false);
        }

        void BuildDeathScreen(Transform canvas)
        {
            _deathScreenRoot = UIFactory.CreateRect("ScreenofDeath", canvas);
            UIFactory.Stretch(_deathScreenRoot);
            var black = UIFactory.CreateImage(_deathScreenRoot, "BlackBackground", null, Color.black);
            UIFactory.Stretch(black.rectTransform);
            black.raycastTarget = true;

            var title = UIFactory.CreateText(_deathScreenRoot, "Title", string.Empty, 96f,
                MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Bold,
                MenuTheme.MainMenuButtonFont);
            LocalizedText.Bind(title, LanguageLines.DeathScreenTitle);
            title.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 308f), new Vector2(625f, 111f));

            var buttons = UIFactory.CreateRect("Buttons", _deathScreenRoot);
            UIFactory.Place(buttons, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -70f), new Vector2(584f, 506f));
            AddDeathButton(buttons, "Load", LanguageLines.PauseLoad, 182f, OpenLoadMenu);
            AddDeathButton(buttons, "MainMenu", LanguageLines.ExitToMenu, 0f, ExitToMenu);
            AddDeathButton(buttons, "Quit", LanguageLines.ExitGame, -182f, QuitGame);
            _deathScreenRoot.gameObject.SetActive(false);
        }

        void AddDeathButton(Transform parent, string name, int line, float y, UnityEngine.Events.UnityAction action)
        {
            var button = UIFactory.CreateButton(parent, name, string.Empty, 48f, UISprites.ButtonArt);
            LocalizedText.Bind(button.Label, line);
            button.Label.font = MenuTheme.MainMenuButtonFont;
            button.Label.color = MenuTheme.MainMenuButtonText;
            button.Label.fontStyle = FontStyles.Bold;
            button.Label.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            button.Background.color = MenuTheme.MainMenuButtonTint;
            UIFactory.Place(button.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(584f, 142f));
            button.Button.onClick.AddListener(action);
        }

        public static void StartPoisonTimer()
        {
            if (_instance == null || _instance._locationIndex != 4 || _instance._poisonTimerActive ||
                _instance._deathScreenOpen) return;

            _instance._poisonTimerActive = true;
            _instance._poisonTimeRemaining = 90f;
            if (_instance._poisonImage != null) _instance._poisonImage.gameObject.SetActive(true);
            _instance.UpdatePoisonVignette();
        }

        void StopPoisonTimer()
        {
            _poisonTimerActive = false;
            if (_poisonImage != null) _poisonImage.gameObject.SetActive(false);
        }

        void UpdatePoisonTimer()
        {
            if (!_poisonTimerActive) return;
            if (_locationIndex != 4)
            {
                StopPoisonTimer();
                return;
            }

            _poisonTimeRemaining = Mathf.Max(0f, _poisonTimeRemaining - Time.unscaledDeltaTime);
            UpdatePoisonVignette();
            if (_poisonTimeRemaining <= 0f)
            {
                _poisonTimerActive = false;
                if (_poisonMaterial != null) _poisonMaterial.SetFloat("_Radius", -0.5f);
                ShowDeathScreen();
            }
        }

        void UpdatePoisonVignette()
        {
            if (_poisonMaterial == null || _poisonImage == null) return;
            float progress = 1f - Mathf.Clamp01(_poisonTimeRemaining / 90f);
            _poisonMaterial.SetFloat("_Radius", Mathf.Lerp(1.4f, -0.5f, progress));
            _poisonMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
        }


        void ShowDeathScreen()
        {
            if (_deathScreenOpen) return;
            _poisonTimerActive = false;
            _poisonTimeRemaining = 0f;
            _deathScreenOpen = true;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _deathScreenRoot.gameObject.SetActive(true);
            _deathScreenRoot.SetAsLastSibling();
        }

        void SaveCurrentGame()
        {
            if (!PlayerMovement2D.HasInstance)
            {
                return;
            }

            var data = new GameSaveData
            {
                sceneName = SceneManager.GetActiveScene().name,
                transitioned = _locationIndex >= 2,
                locationIndex = _locationIndex,
                thirdLocationUnlocked = _thirdLocationUnlocked,
                keyInventorySlot = _keyInventorySlot,
                inventoryItems = new string[_inventoryItems.Length],
                boardInventoryCards = _boardInventoryCards.ToArray(),
                boardCards = CapturePlacedBoardCards(),
                boardThreads = CaptureBoardThreads(),
                sceneObjects = CaptureSceneObjects(),
                poisonTimerActive = _poisonTimerActive,
                poisonTimeRemaining = _poisonTimeRemaining
            };
            PlayerMovement2D.CaptureSaveData(data);
            for (int i = 0; i < _inventoryItems.Length; i++)
            {
                data.inventoryItems[i] = _inventoryItems[i].gameObject.activeSelf && _inventoryItems[i].sprite != null
                    ? GetCanonicalInventoryItemName(_inventoryItems[i].sprite.name)
                    : string.Empty;
            }

            if (data.keyCollected && !data.doorUnlocked &&
                (_keyInventorySlot < 0 || _keyInventorySlot >= _inventoryItems.Length))
            {
                for (int i = 0; i < data.inventoryItems.Length; i++)
                {
                    if (!string.IsNullOrEmpty(data.inventoryItems[i]) && data.inventoryItems[i].StartsWith("Key"))
                    {
                        _keyInventorySlot = i;
                        break;
                    }
                }
                if (_keyInventorySlot < 0)
                {
                    int freeSlot = FindFreeInventorySlot();
                    if (freeSlot >= 0)
                    {
                        _keyInventorySlot = freeSlot;
                        data.inventoryItems[freeSlot] = "Key";
                    }
                }
            }
            data.keyInventorySlot = _keyInventorySlot;
            data.rightDoorActive = _rightDoorOpen != null && _rightDoorOpen.activeSelf;
            data.leftDoorActive = _leftDoorOpen != null && _leftDoorOpen.activeSelf;
            data.backgroundActive = _background != null && _background.activeSelf;
            data.interactiveObjectsActive = _interactiveObjects != null && _interactiveObjects.activeSelf;
            data.leftBarrierActive = _leftBarrier != null && _leftBarrier.activeSelf;
            data.rightBarrierActive = _rightBarrier != null && _rightBarrier.activeSelf;
            if (_leftBarrier != null) data.leftBarrierX = _leftBarrier.transform.position.x;
            if (_rightBarrier != null) data.rightBarrierX = _rightBarrier.transform.position.x;

            int activeSlot = Mathf.Clamp(SaveSlots.ActiveSlot, 1, SaveSlots.SlotCount);
            SaveSlots.SetActiveSlot(activeSlot);
            SaveSlots.SaveGame(activeSlot, data);
            Toast.Show((RectTransform)_inventoryRoot.parent,
                Localization.Get(LanguageLines.SaveCompleted) + " — " +
                Localization.Get(LanguageLines.SaveSlotTitle, SaveSlots.GetSaveCount(activeSlot)));
        }

        BoardCardSave[] CapturePlacedBoardCards()
        {
            var handlers = _boardPlacedCardsRoot.GetComponentsInChildren<BoardClueCardDragHandler>(false);
            var cards = new List<BoardCardSave>();
            for (int i = 0; i < handlers.Length; i++)
            {
                if (!handlers[i].IsPlaced) continue;
                var rect = (RectTransform)handlers[i].transform;
                cards.Add(new BoardCardSave
                {
                    cardNumber = handlers[i].CardNumber,
                    flipped = handlers[i].GetComponent<BoardClueCardFlipHandler>() != null &&
                              handlers[i].GetComponent<BoardClueCardFlipHandler>().IsFlipped,
                    x = rect.anchoredPosition.x,
                    y = rect.anchoredPosition.y
                });
            }
            return cards.ToArray();
        }

        BoardThreadSave[] CaptureBoardThreads()
        {
            var connectors = _boardWorkArea.GetComponentsInChildren<BoardThreadConnector>(false);
            var threads = new BoardThreadSave[connectors.Length];
            for (int i = 0; i < connectors.Length; i++)
            {
                threads[i] = connectors[i].ToSaveData();
            }
            return threads;
        }

        SceneObjectSave[] CaptureSceneObjects()
        {
            var saves = new List<SceneObjectSave>();
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == gameObject || roots[i].name == "EventSystem" || roots[i].name == "PauseEventSystem") continue;
                CaptureSceneObjectRecursive(roots[i].transform, roots[i].name, saves);
            }
            return saves.ToArray();
        }

        static void CaptureSceneObjectRecursive(Transform current, string path, List<SceneObjectSave> saves)
        {
            Vector3 position = current.position;
            saves.Add(new SceneObjectSave
            {
                path = path,
                active = current.gameObject.activeSelf,
                x = position.x,
                y = position.y,
                z = position.z
            });
            for (int i = 0; i < current.childCount; i++)
            {
                Transform child = current.GetChild(i);
                CaptureSceneObjectRecursive(child, path + "/" + child.name, saves);
            }
        }

        IEnumerator ApplyPendingSaveAfterPlayerReady()
        {
            int slot = SaveSlots.ConsumePendingLoad();
            int saveIndex = SaveSlots.ConsumePendingSaveIndex();
            if (slot < 1 || saveIndex < 1) yield break;
            while (!PlayerMovement2D.HasInstance) yield return null;
            var data = SaveSlots.LoadGame(slot, saveIndex);
            if (data == null) yield break;
            ApplyGameSave(data);
        }

        void ApplyGameSave(GameSaveData data)
        {
            if (_gameStateApplied || data == null) return;
            _gameStateApplied = true;
            if (data.sceneName != SceneManager.GetActiveScene().name) return;

            if (data.sceneObjects != null)
            {
                for (int i = 0; i < data.sceneObjects.Length; i++)
                {
                    var savedObject = data.sceneObjects[i];
                    var target = FindSceneObjectByPath(savedObject.path);
                    if (target == null) continue;
                    target.transform.position = new Vector3(savedObject.x, savedObject.y, savedObject.z);
                    target.SetActive(savedObject.active);
                    if (_interactiveObjects != null &&
                        target.transform.IsChildOf(_interactiveObjects.transform) &&
                        (_secondLocationObjects == null ||
                         (target.transform != _secondLocationObjects.transform &&
                          !target.transform.IsChildOf(_secondLocationObjects.transform))))
                    {
                        _firstLocationObjectStates[target] = savedObject.active;
                        _firstLocationStatesCached = true;
                    }
                }
            }

            PlayerMovement2D.ApplySaveData(data);
            _doorUnlocked = data.doorUnlocked;
            if (_inventoryItems != null)
            {
                for (int i = 0; i < _inventoryItems.Length; i++)
                {
                    string spriteName = data.inventoryItems != null && i < data.inventoryItems.Length
                        ? data.inventoryItems[i]
                        : string.Empty;
                    _inventoryItems[i].gameObject.SetActive(false);
                    if (string.IsNullOrEmpty(spriteName)) continue;
                    Sprite sprite = LoadInventorySprite(spriteName);
                    _inventoryItems[i].sprite = sprite;
                    ConfigureInventoryItem(_inventoryItems[i], spriteName);
                    _inventoryItems[i].gameObject.SetActive(sprite != null);
                }
            }
            _keyInventorySlot = data.keyInventorySlot;
            _pressureNormalized = data.valveCompleted;
            if (data.keyCollected && !data.doorUnlocked &&
                (_keyInventorySlot < 0 || _keyInventorySlot >= _inventoryItems.Length ||
                                      !_inventoryItems[_keyInventorySlot].gameObject.activeSelf))
            {
                _keyInventorySlot = -1;
                for (int i = 0; i < _inventoryItems.Length; i++)
                {
                    if (_inventoryItems[i].gameObject.activeSelf && _inventoryItems[i].sprite != null &&
                        _inventoryItems[i].sprite.name.StartsWith("Key"))
                    {
                        _keyInventorySlot = i;
                        break;
                    }
                }
                if (_keyInventorySlot < 0)
                {
                    _keyInventorySlot = FindFreeInventorySlot();
                    Sprite keySprite = Resources.Load<Sprite>("UI/Key");
                    if (keySprite == null)
                    {
                        Sprite[] keySprites = Resources.LoadAll<Sprite>("UI/Key");
                        if (keySprites.Length > 0) keySprite = keySprites[0];
                    }
                    if (_keyInventorySlot >= 0 && keySprite != null)
                    {
                        _inventoryItems[_keyInventorySlot].sprite = keySprite;
                        _inventoryItems[_keyInventorySlot].gameObject.SetActive(true);
                    }
                }
            }
            RestoreBoard(data);
            UpdateDoorObjectReferences();
            _doorUnlocked = data.doorUnlocked;
            _locationIndex = data.locationIndex > 0
                ? Mathf.Clamp(data.locationIndex, 1, 4)
                : data.transitioned ? 2 : 1;
            _thirdLocationUnlocked = data.thirdLocationUnlocked || data.boardConclusionDialogueShown;
            _inSecondLocation = _locationIndex >= 2;
            _poisonTimerActive = data.poisonTimerActive && _locationIndex == 4;
            _poisonTimeRemaining = Mathf.Max(0f, data.poisonTimeRemaining);
            if (_poisonImage != null) _poisonImage.gameObject.SetActive(_poisonTimerActive);
            if (_poisonTimerActive && _poisonTimeRemaining <= 0f) ShowDeathScreen();
            else if (_poisonTimerActive) UpdatePoisonVignette();
            ApplyLocationVisuals(_locationIndex);
            PlayerMovement2D.ApplyPressureState(data.valveLubricated, data.valveCompleted, data.valveRotationProgress);
            SetLocationRain(_locationIndex);
            PlayerMovement2D.SetLocationRunSound(_inSecondLocation);
            if (_locationIndex == 1 && data.doorUnlocked)
            {
                OpenDoorAndCreateTransitionBarrier();
            }
            else if (_locationIndex >= 2)
            {
                MoveBarrierToNewScreen(_leftBarrier, _locationIndex == 3 ? 949f : 952f, 540f);
                MoveBarrierToNewScreen(_rightBarrier, 969f);
                if (_rightDoorOpen != null) _rightDoorOpen.SetActive(false);
                if (_leftDoorOpen != null) _leftDoorOpen.SetActive(false);
                SetFlashlightActive(true);
                if (_locationIndex == 3 && !_thirdLocationUnlocked && _rightBarrier != null)
                    _rightBarrier.SetActive(false);
            }
        }

        void RestoreBoard(GameSaveData data)
        {
            _placedBoardCardNumbers.Clear();
            _boardInventoryCards.Clear();
            if (data.boardInventoryCards != null)
            {
                for (int i = 0; i < data.boardInventoryCards.Length; i++)
                {
                    int cardId = data.boardInventoryCards[i];
                    if (cardId >= 1 && cardId <= MaxBoardCards && !_boardInventoryCards.Contains(cardId))
                    {
                        _boardInventoryCards.Add(cardId);
                    }
                }
            }
            else if (data.boardCards != null)
            {
                for (int i = 0; i < data.boardCards.Length; i++)
                {
                    int legacyCardId = data.boardCards[i].cardNumber;
                    if (legacyCardId >= 1 && legacyCardId <= MaxBoardCards && !_boardInventoryCards.Contains(legacyCardId))
                    {
                        _boardInventoryCards.Add(legacyCardId);
                    }
                }
            }

            if (data.boardCards != null)
            {
                for (int i = 0; i < data.boardCards.Length; i++)
                {
                    var saved = data.boardCards[i];
                    var card = UIFactory.CreateImage(_boardPlacedCardsRoot, "PlacedClueCard" + saved.cardNumber,
                        _boardCardArt, Color.white);
                    card.raycastTarget = true;
                    UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(saved.x, saved.y), new Vector2(186f, 263f));

                    var outline = card.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.white;
                    outline.effectDistance = new Vector2(5f, -5f);
                    outline.enabled = false;
                    card.gameObject.AddComponent<BoardPlacedCardClickHandler>()
                        .Initialize(this, card.rectTransform, outline);
                    card.gameObject.AddComponent<BoardClueCardDragHandler>()
                        .Initialize(this, saved.cardNumber);
                    UpdateBoardClueCardContents(card.transform, saved.cardNumber);
                    card.gameObject.AddComponent<BoardClueCardFlipHandler>()
                        .Initialize(this, card.rectTransform, saved.cardNumber, saved.flipped);
                    _placedBoardCardNumbers.Add(saved.cardNumber);
                }
            }
            UpdateBoardPage();

            if (data.boardThreads == null) return;
            for (int i = 0; i < data.boardThreads.Length; i++)
            {
                var saved = data.boardThreads[i];
                var first = FindPlacedCard(saved.firstCardNumber);
                var second = FindPlacedCard(saved.secondCardNumber);
                if (first != null && second != null)
                {
                    DrawBoardThread(first, second, saved.threadWidth);
                }
            }
        }

        RectTransform FindPlacedCard(int cardNumber)
        {
            var handlers = _boardPlacedCardsRoot.GetComponentsInChildren<BoardClueCardDragHandler>(false);
            for (int i = 0; i < handlers.Length; i++)
            {
                if (handlers[i].IsPlaced && handlers[i].CardNumber == cardNumber)
                    return (RectTransform)handlers[i].transform;
            }
            return null;
        }

        void UpdateDoorObjectReferences()
        {
            _rightDoorOpen = FindSceneObjectIncludingInactive("RightDoorOpen");
            _leftDoorOpen = FindSceneObjectIncludingInactive("LeftDoorOpen");
            _background = FindSceneObjectByPath("Canvas/Background");
            if (_background == null) _background = FindSceneObjectIncludingInactive("Background");
            _interactiveObjects = FindSceneObjectIncludingInactive("InteractiveObjects");
            _leftBarrier = FindSceneObjectIncludingInactive("LeftBarrier");
            _rightBarrier = FindSceneObjectIncludingInactive("RightBarrier");
            _nextBackgroundBarrier = FindSceneObjectIncludingInactive("NextBackgroundBarrier");
            _secondLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_1");
            _thirdLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_2");
            _fourthLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene3_1");
            CacheCurrentSceneInteractiveObjects();
        }

        static GameObject FindSceneObjectByPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string[] parts = path.Split('/');
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            GameObject current = null;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == parts[0])
                {
                    current = roots[i];
                    break;
                }
            }
            if (current == null) return null;
            for (int i = 1; i < parts.Length; i++)
            {
                var child = current.transform.Find(parts[i]);
                if (child == null) return null;
                current = child.gameObject;
            }
            return current;
        }

        void OpenLoadMenu()
        {
            if (_loadOverlay == null || (!_isOpen && !_deathScreenOpen)) return;
            RefreshLoadMenu();
            _loadSelection = FindLoadSelection(-1, 1);
            _loadFirstVisible = 0;
            UpdateLoadListPosition();
            UpdateLoadSelectionVisuals();
            _loadOverlay.gameObject.SetActive(true);
            _loadOverlay.SetAsLastSibling();
            if (EventSystem.current != null && _loadSelection >= 0)
                EventSystem.current.SetSelectedGameObject(_loadSlots[_loadSelection].Root.gameObject);
        }

        void RefreshLoadMenu()
        {
            for (int i = _loadListRoot.childCount - 1; i >= 0; i--)
                Destroy(_loadListRoot.GetChild(i).gameObject);
            _loadSlots.Clear();
            _loadSlotNumbers.Clear();
            _loadSaveNumbers.Clear();

            int slot = SaveSlots.ActiveSlot;
            int saveCount = SaveSlots.GetSaveCount(slot);
            _loadEmptyText.gameObject.SetActive(saveCount == 0);
            _loadListRoot.gameObject.SetActive(saveCount > 0);
            for (int saveIndex = saveCount; saveIndex >= 1; saveIndex--)
            {
                var button = UIFactory.CreateButton(_loadListRoot, "Save" + saveIndex, string.Empty, 36f, UISprites.ButtonArt);
                button.Label.text = string.Empty;
                StyleMainMenuButton(button);
                var layout = button.Root.gameObject.AddComponent<LayoutElement>();
                layout.preferredWidth = 940f;
                layout.minWidth = 940f;
                layout.preferredHeight = 132f;
                layout.minHeight = 132f;

                var title = UIFactory.CreateText(button.Root, "SlotTitle", SaveSlots.GetSaveTitle(slot, saveIndex), 34f,
                    MenuTheme.MainMenuButtonText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold,
                    MenuTheme.MainMenuButtonFont);
                UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(36f, -18f), new Vector2(850f, 46f));
                var status = UIFactory.CreateText(button.Root, "Status", Localization.Get(LanguageLines.SaveSlotTitle, slot), 26f,
                    MenuTheme.MainMenuButtonText, TextAlignmentOptions.MidlineLeft, FontStyles.Normal,
                    MenuTheme.MainMenuButtonFont);
                UIFactory.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(36f, 18f), new Vector2(850f, 38f));
                int capturedSlot = slot;
                int capturedSaveIndex = saveIndex;
                button.Button.onClick.AddListener(() => LoadSlot(capturedSlot, capturedSaveIndex));
                _loadSlots.Add(button);
                _loadSlotNumbers.Add(slot);
                _loadSaveNumbers.Add(saveIndex);
            }

            _loadListRoot.sizeDelta = new Vector2(0f, Mathf.Max(0, saveCount) * 150f);
        }

        void HandleLoadMenuInput()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f) ScrollLoadSelection(wheel < 0f ? 1 : -1);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) ScrollLoadSelection(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) ScrollLoadSelection(-1);
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
                _loadSelection >= 0 && _loadSelection < _loadSlots.Count)
            {
                LoadSlot(_loadSlotNumbers[_loadSelection], _loadSaveNumbers[_loadSelection]);
            }
        }

        void ScrollLoadSelection(int direction)
        {
            if (_loadSlots.Count == 0) return;
            int next = FindLoadSelection(_loadSelection, direction);
            if (next < 0) return;
            _loadSelection = next;
            _loadFirstVisible = Mathf.Clamp(_loadSelection - 1, 0, Mathf.Max(0, _loadSlots.Count - 3));
            UpdateLoadListPosition();
            UpdateLoadSelectionVisuals();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_loadSlots[_loadSelection].Root.gameObject);
        }

        int FindLoadSelection(int current, int direction)
        {
            int candidate = current < 0
                ? (direction > 0 ? 0 : _loadSlots.Count - 1)
                : current + direction;
            while (candidate >= 0 && candidate < _loadSlots.Count)
            {
                if (_loadSlots[candidate].Button.interactable) return candidate;
                candidate += direction;
            }
            return -1;
        }

        void UpdateLoadSelectionVisuals()
        {
            for (int i = 0; i < _loadSlots.Count; i++)
            {
                var background = _loadSlots[i].Background;
                if (background != null)
                {
                    background.color = i == _loadSelection
                        ? new Color(1f, 1f, 1f, 0.85f)
                        : MenuTheme.MainMenuButtonTint;
                }
            }
        }

        void UpdateLoadListPosition()
        {
            if (_loadListRoot == null) return;
            _loadListRoot.anchoredPosition = new Vector2(0f, _loadFirstVisible * 150f);
        }

        void CloseLoadMenu()
        {
            if (_loadOverlay != null) _loadOverlay.gameObject.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        void LoadSlot(int slot, int saveIndex)
        {
            if (SaveSlots.LoadGame(slot, saveIndex) == null) return;
            CloseLoadMenu();
            SaveSlots.SetPendingLoad(slot, saveIndex);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void BuildInventorySlots(Transform canvas)
        {
            _inventoryRoot = UIFactory.CreateRect("InventorySlots", canvas);
            UIFactory.Stretch(_inventoryRoot);
            var slotArt = Resources.Load<Sprite>("UI/ItemSlot");
            float startX = 600f;
            const float y = 959f;
            const float size = 120f;
            const float spacing = 120f;

            _inventorySlots = new RectTransform[6];
            _inventoryItems = new Image[6];
            for (int i = 0; i < _inventorySlots.Length; i++)
            {
                var slot = UIFactory.CreateImage(_inventoryRoot, "InventorySlot" + (i + 1), slotArt, Color.white);
                PlaceFromTopLeft(slot.rectTransform, startX + spacing * i, y, size, size);
                _inventorySlots[i] = slot.rectTransform;

                var item = UIFactory.CreateImage(slot.transform, "Item", null, Color.white);
                UIFactory.Place(item.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(73f, 26f));
                item.gameObject.SetActive(false);
                item.raycastTarget = true;
                var dragHandler = item.gameObject.AddComponent<InventoryItemDragHandler>();
                dragHandler.Initialize(this, i);
                _inventoryItems[i] = item;
            }
        }

        public static bool TryAddInventoryItem(GameObject source)
        {
            return _instance != null && _instance.AddInventoryItem(source);
        }

        bool AddInventoryItem(GameObject source)
        {
            if (source == null || _inventoryItems == null) return false;
            Image sourceImage = source.GetComponent<Image>();
            if (sourceImage == null || sourceImage.sprite == null) return false;

            int freeSlot = FindFreeInventorySlot();
            if (freeSlot < 0) return false;

            Vector2 itemSize;
            float itemRotation = 0f;
            if (source.name == "OilCan")
            {
                itemSize = new Vector2(54f, 81f);
            }
            else if (source.name == "SpannerforInventory")
            {
                itemSize = new Vector2(26f, 90f);
                itemRotation = -225f;
            }
            else
            {
                return false;
            }

            Image slotItem = _inventoryItems[freeSlot];
            Vector2 startPosition = ScreenToInventoryLocal(GetScreenCenter(source.transform as RectTransform));
            Vector2 endPosition = ScreenToInventoryLocal(GetScreenCenter(_inventorySlots[freeSlot]));
            slotItem.sprite = sourceImage.sprite;
            ConfigureInventoryItem(slotItem, source.name);
            slotItem.color = new Color(1f, 1f, 1f, 0f);
            slotItem.raycastTarget = false;
            slotItem.gameObject.SetActive(true);

            Image flyingItem = UIFactory.CreateImage(_inventoryRoot, source.name + "PickupAnimation",
                sourceImage.sprite, Color.white);
            UIFactory.Place(flyingItem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, itemSize);
            flyingItem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, itemRotation);
            flyingItem.rectTransform.anchoredPosition = startPosition;
            source.SetActive(false);
            StartCoroutine(AnimateInventoryItemToSlot(flyingItem, slotItem, startPosition, endPosition));
            return true;
        }

        static bool IsOilCanSpriteName(string spriteName)
        {
            return spriteName == "OilCan" ||
                   (!string.IsNullOrEmpty(spriteName) && spriteName.StartsWith("OilCan_", StringComparison.Ordinal));
        }

        static bool IsSpannerSpriteName(string spriteName)
        {
            return spriteName == "SpannerforInventory" ||
                   (!string.IsNullOrEmpty(spriteName) && spriteName.StartsWith("SpannerforInventory_", StringComparison.Ordinal));
        }

        static string GetCanonicalInventoryItemName(string spriteName)
        {
            if (IsOilCanSpriteName(spriteName)) return "OilCan";
            if (IsSpannerSpriteName(spriteName)) return "SpannerforInventory";
            return spriteName;
        }

        static Sprite LoadInventorySprite(string spriteName)
        {
            Sprite sprite = Resources.Load<Sprite>("UI/" + spriteName);
            if (sprite != null) return sprite;

            string resourceName = GetCanonicalInventoryItemName(spriteName);
            Sprite[] sprites = Resources.LoadAll<Sprite>("Sprites/Scene2_2/" + resourceName);
            if (sprites.Length == 0 && resourceName != spriteName)
                sprites = Resources.LoadAll<Sprite>("Sprites/Scene2_2/" + spriteName);
            return sprites.Length > 0 ? sprites[0] : null;
        }

        static void ConfigureInventoryItem(Image item, string spriteName)
        {
            if (item == null) return;

            if (IsOilCanSpriteName(spriteName))
            {
                item.rectTransform.sizeDelta = new Vector2(54f, 81f);
                item.rectTransform.localRotation = Quaternion.identity;
            }
            else if (IsSpannerSpriteName(spriteName))
            {
                item.rectTransform.sizeDelta = new Vector2(26f, 90f);
                item.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -225f);
            }
            else
            {
                item.rectTransform.sizeDelta = new Vector2(73f, 26f);
                item.rectTransform.localRotation = Quaternion.identity;
            }
        }

        IEnumerator AnimateInventoryItemToSlot(Image flyingItem, Image slotItem, Vector2 start, Vector2 end)
        {
            const float duration = 0.45f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (flyingItem == null || slotItem == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                flyingItem.rectTransform.anchoredPosition = Vector2.Lerp(start, end, t);
                yield return null;
            }

            slotItem.color = Color.white;
            slotItem.raycastTarget = true;
            Destroy(flyingItem.gameObject);
        }

        public static bool TryAddKeyFrom(RectTransform source)
        {
            return _instance != null && _instance.AddKeyFrom(source);
        }

        bool AddKeyFrom(RectTransform source)
        {
            if (source == null || _inventoryItems == null)
            {
                return false;
            }

            int freeSlot = -1;
            for (int i = 0; i < _inventoryItems.Length; i++)
            {
                if (!_inventoryItems[i].gameObject.activeSelf)
                {
                    freeSlot = i;
                    break;
                }
            }
            if (freeSlot < 0)
            {
                return false;
            }

            Sprite keySprite = null;
            Sprite[] keySprites = Resources.LoadAll<Sprite>("UI/Key");
            if (keySprites.Length > 0)
            {
                keySprite = keySprites[0];
            }
            if (keySprite == null)
            {
                Debug.LogWarning("UI/Key sprite was not found in Resources.", this);
                return false;
            }

            var slotItem = _inventoryItems[freeSlot];
            slotItem.sprite = keySprite;
            slotItem.color = new Color(1f, 1f, 1f, 0f);
            slotItem.raycastTarget = false;
            slotItem.gameObject.SetActive(true);
            _keyInventorySlot = freeSlot;

            var flyingKey = UIFactory.CreateImage(_inventoryRoot, "KeyPickupAnimation", keySprite, Color.white);
            UIFactory.Place(flyingKey.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(73f, 26f));
            Vector2 startPosition = ScreenToInventoryLocal(GetScreenCenter(source));
            Vector2 endPosition = ScreenToInventoryLocal(GetScreenCenter(_inventorySlots[freeSlot]));
            flyingKey.rectTransform.anchoredPosition = startPosition;
            StartCoroutine(AnimateKeyToSlot(flyingKey, slotItem, keySprite, startPosition, endPosition));
            return true;
        }

        IEnumerator AnimateKeyToSlot(Image flyingKey, Image slotItem, Sprite keySprite, Vector2 start, Vector2 end)
        {
            const float duration = 0.45f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                flyingKey.rectTransform.anchoredPosition = Vector2.Lerp(start, end, t);
                yield return null;
            }

            slotItem.sprite = keySprite;
            slotItem.color = Color.white;
            slotItem.raycastTarget = true;
            slotItem.gameObject.SetActive(true);
            Destroy(flyingKey.gameObject);
        }

        static Vector2 GetScreenCenter(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * 0.5f);
        }

        Vector2 ScreenToInventoryLocal(Vector2 screenPosition)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_inventoryRoot, screenPosition, null, out Vector2 localPoint);
            return localPoint;
        }

        void BuildLockInteraction(Transform canvas)
        {
            _lockInteractionRoot = UIFactory.CreateRect("LockInteraction", canvas);
            UIFactory.Stretch(_lockInteractionRoot);

            var blurObject = new GameObject("BlurredBackground", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(_lockInteractionRoot, false);
            UIFactory.Stretch((RectTransform)blurObject.transform);
            _lockBlurImage = blurObject.GetComponent<RawImage>();
            _lockBlurImage.raycastTarget = false;

            _lockDim = UIFactory.CreateImage(_lockInteractionRoot, "Dim", null, new Color(0f, 0f, 0f, 0.38f));
            UIFactory.Stretch(_lockDim.rectTransform);
            _lockDim.raycastTarget = true;

            var panelArt = Resources.Load<Sprite>("UI/ConfirmMenuForDeleteSave");
            var panel = UIFactory.CreateImage(_lockInteractionRoot, "Panel", panelArt, Color.white);
            PlaceFromTopLeft(panel.rectTransform, 661f, 387f, 603f, 387f);
            _lockPanel = panel.rectTransform;

            var prompt = UIFactory.CreateText(_lockInteractionRoot, "InsertItemPrompt", string.Empty, 32f, Color.black,
                TextAlignmentOptions.Center, FontStyles.Normal, MenuFonts.Get("MainMenuButtons", null));
            PlaceFromTopLeft(prompt.rectTransform, 661f, 387f, 603f, 133f);
            LocalizedText.Bind(prompt, LanguageLines.InsertItemPrompt);

            var slotArt = Resources.Load<Sprite>("UI/ItemSlot");
            var itemSlot = UIFactory.CreateImage(_lockPanel, "LockItemSlot", slotArt, Color.white);
            PlaceFromTopLeft(itemSlot.rectTransform, 241f, 133f, 120f, 120f);
            itemSlot.raycastTarget = true;
            _lockItemSlot = itemSlot.rectTransform;
            var dropHandler = itemSlot.gameObject.AddComponent<LockItemDropHandler>();
            dropHandler.Initialize(this);

            var itemImage = UIFactory.CreateImage(_lockItemSlot, "Item", null, Color.white);
            UIFactory.Place(itemImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(73f, 26f));
            itemImage.raycastTarget = false;
            itemImage.gameObject.SetActive(false);
            _lockItemImage = itemImage;

            var use = UIFactory.CreateButton(_lockPanel, "UseKey", string.Empty, 40f, UISprites.ButtonArt);
            use.Background.color = Color.white;
            use.Label.font = MenuTheme.MainMenuButtonFont;
            use.Label.color = MenuTheme.MainMenuButtonText;
            use.Label.alignment = TextAlignmentOptions.Center;
            use.Label.fontSize = 40f;
            use.Label.fontStyle = FontStyles.Bold;
            LocalizedText.Bind(use.Label, LanguageLines.UseItem);
            PlaceFromTopLeft(use.Root, 124f, 287f, 355f, 81f);
            _useButtonRect = use.Root;
            use.Button.onClick.AddListener(UseKeyInLock);
            use.Root.gameObject.AddComponent<HoldActionButton>().Initialize(this);

            var progressBackground = UIFactory.CreateImage(_lockPanel, "ActionProgressBackground",
                UISprites.Rounded, new Color32(0x46, 0x46, 0x46, 0xFF));
            PlaceFromTopLeft(progressBackground.rectTransform, 124f, 263f, 355f, 14f);
            _actionProgressBackground = progressBackground.rectTransform;
            progressBackground.gameObject.SetActive(false);
            var progressFill = UIFactory.CreateImage(progressBackground.transform, "Fill",
                UISprites.Rounded, Color.black);
            progressFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            progressFill.rectTransform.anchoredPosition = Vector2.zero;
            progressFill.rectTransform.sizeDelta = new Vector2(0f, 0f);
            progressFill.raycastTarget = false;
            _actionProgressFill = progressFill;
            _actionProgressFill.gameObject.SetActive(false);
            _actionProgressFill.transform.parent.gameObject.SetActive(false);

            _lockInteractionRoot.gameObject.SetActive(false);
        }

        void BuildSafeMenu(Transform canvas)
        {
            _safeMenuRoot = UIFactory.CreateRect("SafeMenuUI", canvas);
            UIFactory.Place(_safeMenuRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1920f, 1080f));

            var blurObject = new GameObject("BlurredBackground", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(_safeMenuRoot, false);
            UIFactory.Stretch((RectTransform)blurObject.transform);
            _safeMenuBlurImage = blurObject.GetComponent<RawImage>();
            _safeMenuBlurImage.raycastTarget = false;

            var dim = UIFactory.CreateImage(_safeMenuRoot, "Dim", null, new Color(0f, 0f, 0f, 0.38f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var safeArt = Resources.Load<Sprite>("Sprites/Scene3_1/SafeMenu");
            var safeImage = UIFactory.CreateImage(_safeMenuRoot, "SafeMenu", safeArt, Color.white);
            UIFactory.Place(safeImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-334f, 0f), new Vector2(741f, 837f));

            Sprite installerArt = Resources.Load<Sprite>("UI/ConfirmMenuForDeleteSave");
            var installer = UIFactory.CreateImage(_safeMenuRoot, "CodeInstaller", installerArt, Color.white);
            UIFactory.Place(installer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(455f, 0f), new Vector2(603f, 387f));

            float[] digitX = { -200f, -70f, 70f, 200f };
            for (int i = 0; i < 4; i++)
            {
                var digitRoot = UIFactory.CreateRect(i == 0 ? "FirstNum" : i == 1 ? "SecondNum" : i == 2 ? "ThirdNum" : "FourthNum",
                    installer.transform);
                UIFactory.Place(digitRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(digitX[i], 0f), new Vector2(78f, 342f));

                var addOne = UIFactory.CreateButton(digitRoot, "AddOne", string.Empty, 24f,
                    Resources.Load<Sprite>("UI/SwitchToRight"));
                addOne.Label.gameObject.SetActive(false);
                UIFactory.Place(addOne.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 127f), new Vector2(78f, 88f));
                addOne.Root.localRotation = Quaternion.Euler(0f, 0f, 90f);
                int digitIndex = i;
                addOne.Button.onClick.AddListener(() => AdjustSafeDigit(digitIndex, 1));

                var subtractOne = UIFactory.CreateButton(digitRoot, "SubtractOne", string.Empty, 24f,
                    Resources.Load<Sprite>("UI/SwitchToRight"));
                subtractOne.Label.gameObject.SetActive(false);
                UIFactory.Place(subtractOne.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -127f), new Vector2(78f, 88f));
                subtractOne.Root.localRotation = Quaternion.Euler(0f, 0f, 270f);
                subtractOne.Button.onClick.AddListener(() => AdjustSafeDigit(digitIndex, -1));

                var number = UIFactory.CreateText(digitRoot, "Num", "0", 128f, Color.black,
                    TextAlignmentOptions.Center, FontStyles.Normal, MenuFonts.Get("MainMenuButtons", null));
                UIFactory.Place(number.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(86f, 148f));
                number.textWrappingMode = TextWrappingModes.PreserveWhitespace;
                _safeCodeDigitLabels[i] = number;
            }

            var useButton = UIFactory.CreateButton(_safeMenuRoot, "UseButton", "Использовать", 64f,
                Resources.Load<Sprite>("UI/Button"));
            useButton.Background.color = Color.white;
            useButton.Label.font = MenuFonts.Get("MainMenuButtons", null);
            useButton.Label.color = new Color32(0xB0, 0x9E, 0x87, 0xFF);
            useButton.Label.fontSize = 64f;
            useButton.Label.fontStyle = FontStyles.Normal;
            useButton.Label.alignment = TextAlignmentOptions.Center;
            useButton.Label.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            UIFactory.Place(useButton.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(464f, -322f), new Vector2(594f, 144f));
            useButton.Button.onClick.AddListener(UseSafeCode);
            _safeMenuRoot.gameObject.SetActive(false);
        }

        void AdjustSafeDigit(int index, int delta)
        {
            _safeCodeDigits[index] = (_safeCodeDigits[index] + delta + 10) % 10;
            if (_safeCodeDigitLabels[index] != null)
                _safeCodeDigitLabels[index].text = _safeCodeDigits[index].ToString();
        }

        void UseSafeCode()
        {
            if (_safeCodeDigits[0] != 0 || _safeCodeDigits[1] != 3 ||
                _safeCodeDigits[2] != 1 || _safeCodeDigits[3] != 5)
            {
                return;
            }

            Transform safeSource = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene3_1/Safe")?.transform;
            GameObject safeSourceObject = safeSource != null ? safeSource.gameObject : null;
            _safeObjectSetActive("Painting", false);
            _safeObjectSetActive("Safe", false);
            bool addedSuppliersCard = AddBoardClueCard(4, null);
            bool addedPhotographCard = AddBoardClueCard(5, null);
            CloseSafeMenu();
            if (safeSourceObject != null)
            {
                if (addedSuppliersCard) StartCoroutine(AnimateClueCardToBoardIcon(4, safeSourceObject));
                if (addedPhotographCard) StartCoroutine(AnimateClueCardToBoardIcon(5, safeSourceObject));
            }
        }

        void _safeObjectSetActive(string objectName, bool active)
        {
            Transform scene4 = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene3_1")?.transform;
            Transform target = scene4 != null ? scene4.Find(objectName) : null;
            if (target != null) target.gameObject.SetActive(active);
        }

        public static bool IsSafeMenuOpen => _instance != null && _instance._safeMenuOpen;

        public static void OpenSafeMenu()
        {
            if (_instance != null) _instance.ShowSafeMenu();
        }

        void ShowSafeMenu()
        {
            if (_safeMenuOpen || _isOpen || _boardIsOpen || _lockInteractionOpen) return;
            _safeMenuOpen = true;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_safeMenuRoutine != null) StopCoroutine(_safeMenuRoutine);
            _safeMenuRoutine = StartCoroutine(CaptureBackgroundThenShowSafeMenu());
        }

        IEnumerator CaptureBackgroundThenShowSafeMenu()
        {
            yield return new WaitForEndOfFrame();
            Texture2D texture = CaptureBlurredBackground();
            if (texture != null) _safeMenuBlurImage.texture = texture;
            _safeMenuRoot.gameObject.SetActive(true);
            _safeMenuRoot.SetAsLastSibling();
            _safeMenuRoutine = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void CloseSafeMenu()
        {
            if (!_safeMenuOpen) return;
            if (_safeMenuRoutine != null)
            {
                StopCoroutine(_safeMenuRoutine);
                _safeMenuRoutine = null;
            }
            _safeMenuOpen = false;
            _safeMenuRoot.gameObject.SetActive(false);
            _safeMenuBlurImage.texture = null;
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
                _blurTexture = null;
            }
            Time.timeScale = _previousTimeScale;
        }

        void InitializeDoorObjects()
        {
            _rightDoorOpen = FindSceneObjectIncludingInactive("RightDoorOpen");
            _leftDoorOpen = FindSceneObjectIncludingInactive("LeftDoorOpen");
            _background = FindSceneObjectByPath("Canvas/Background");
            if (_background == null) _background = FindSceneObjectIncludingInactive("Background");
            _interactiveObjects = FindSceneObjectIncludingInactive("InteractiveObjects");
            _leftBarrier = FindSceneObjectIncludingInactive("LeftBarrier");
            _rightBarrier = FindSceneObjectIncludingInactive("RightBarrier");
            _secondLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_1");
            _thirdLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_2");
            _fourthLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene3_1");
            CacheCurrentSceneInteractiveObjects();
            if (_rightDoorOpen != null) _rightDoorOpen.SetActive(false);
            if (_leftDoorOpen != null) _leftDoorOpen.SetActive(false);
        }

        void CacheCurrentSceneInteractiveObjects()
        {
            if (_interactiveObjects == null) return;

            var objects = new List<GameObject>();
            var transforms = _interactiveObjects.GetComponentsInChildren<Transform>(true);
            for (int i = 1; i < transforms.Length; i++)
            {
                Transform current = transforms[i];
                if ((_secondLocationObjects != null &&
                     (current == _secondLocationObjects.transform || current.IsChildOf(_secondLocationObjects.transform))) ||
                    (_thirdLocationObjects != null &&
                     (current == _thirdLocationObjects.transform || current.IsChildOf(_thirdLocationObjects.transform))) ||
                    (_fourthLocationObjects != null &&
                     (current == _fourthLocationObjects.transform || current.IsChildOf(_fourthLocationObjects.transform))))
                {
                    continue;
                }
                objects.Add(current.gameObject);
            }
            _currentSceneInteractiveObjects = objects.ToArray();
        }

        void CacheFirstLocationObjectStates()
        {
            if (_currentSceneInteractiveObjects == null) return;
            _firstLocationObjectStates.Clear();
            _firstLocationStatesCached = true;
            for (int i = 0; i < _currentSceneInteractiveObjects.Length; i++)
            {
                GameObject sceneObject = _currentSceneInteractiveObjects[i];
                if (sceneObject != null && sceneObject != _interactiveObjects)
                {
                    _firstLocationObjectStates[sceneObject] = sceneObject.activeSelf;
                }
            }
        }

        void SetLocationInteractiveObjects(int locationIndex)
        {
            bool awayFromFirstLocation = locationIndex >= 2;
            if (awayFromFirstLocation && !_firstLocationStatesCached)
            {
                CacheFirstLocationObjectStates();
            }
            if (_interactiveObjects != null) _interactiveObjects.SetActive(true);
            if (_currentSceneInteractiveObjects != null)
            {
                for (int i = 0; i < _currentSceneInteractiveObjects.Length; i++)
                {
                    GameObject sceneObject = _currentSceneInteractiveObjects[i];
                    if (sceneObject == null) continue;
                    if (awayFromFirstLocation)
                    {
                        sceneObject.SetActive(false);
                    }
                    else if (_firstLocationStatesCached &&
                             _firstLocationObjectStates.TryGetValue(sceneObject, out bool wasActive))
                    {
                        sceneObject.SetActive(wasActive);
                    }
                }
            }
            if (!awayFromFirstLocation && _firstLocationStatesCached)
            {
                _firstLocationStatesCached = false;
                _firstLocationObjectStates.Clear();
            }

            if (_secondLocationObjects == null)
                _secondLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_1");
            if (_thirdLocationObjects == null)
                _thirdLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_2");
            if (_fourthLocationObjects == null)
                _fourthLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene3_1");
            if (_secondLocationObjects != null) _secondLocationObjects.SetActive(locationIndex == 2);
            if (_thirdLocationObjects != null) _thirdLocationObjects.SetActive(locationIndex == 3);
            if (_fourthLocationObjects != null) _fourthLocationObjects.SetActive(locationIndex == 4);
            UpdatePressureGaugeVisibility();
        }

        static GameObject FindSceneObjectIncludingInactive(string objectName)
        {
            var objects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i].name == objectName && objects[i].scene == SceneManager.GetActiveScene())
                {
                    return objects[i];
                }
            }
            return null;
        }

        public static void OpenLockInteraction()
        {
            if (_instance != null)
            {
                _instance._valveInteractionMode = false;
                _instance.ShowLockInteraction();
            }
        }

        public static void OpenValveInteraction()
        {
            if (_instance != null)
            {
                _instance._valveInteractionMode = true;
                _instance._ventilationInteractionMode = false;
                _instance.ShowLockInteraction();
            }
        }

        public static void OpenVentilationInteraction()
        {
            if (_instance != null)
            {
                _instance._valveInteractionMode = false;
                _instance._ventilationInteractionMode = true;
                _instance.ShowLockInteraction();
            }
        }

        public static void ShowDevelopmentPlaceholder()
        {
            if (_instance == null) return;
            _instance.StopPoisonTimer();
            _instance.BuildDevelopmentPlaceholder();
            if (_instance._developmentPlaceholderRoot != null)
            {
                _instance._developmentPlaceholderRoot.gameObject.SetActive(true);
                _instance._developmentPlaceholderRoot.SetAsLastSibling();
            }
        }

        public static void SetPressureNormalized(bool normalized)
        {
            if (_instance == null) return;
            _instance._pressureNormalized = normalized;
            _instance.UpdatePressureGaugeVisibility();
        }

        void UpdatePressureGaugeVisibility()
        {
            if (_thirdLocationObjects == null)
                _thirdLocationObjects = FindSceneObjectByPath("Canvas/InteractiveObjects/Scene2_2");
            if (_thirdLocationObjects == null) return;

            bool onThirdLocation = _locationIndex == 3;
            Transform normalGauge = _thirdLocationObjects.transform.Find("NormalPressureGauge");
            Transform criticalGauge = _thirdLocationObjects.transform.Find("CriticalPressureGauge");
            if (normalGauge != null) normalGauge.gameObject.SetActive(onThirdLocation && _pressureNormalized);
            if (criticalGauge != null) criticalGauge.gameObject.SetActive(onThirdLocation && !_pressureNormalized);
        }

        internal void BeginVentilationActionHold()
        {
            if (!_lockInteractionOpen || !_ventilationInteractionMode || _ventilationActionRunning ||
                !_itemInLockSlot || _lockItemImage == null || !_lockItemImage.gameObject.activeSelf ||
                _lockItemImage.sprite == null || !IsSpannerSpriteName(_lockItemImage.sprite.name) ||
                _stagedItemInventorySlot < 0 || _stagedItemInventorySlot >= _inventoryItems.Length)
            {
                return;
            }

            _ventilationActionRunning = true;
            _ventilationActionHeld = true;
            _ventilationActionElapsed = 0f;
            SetActionProgress(0f, true);
        }

        internal void EndVentilationActionHold()
        {
            if (!_ventilationActionRunning || !_ventilationInteractionMode) return;
            _ventilationActionHeld = false;
            _ventilationActionRunning = false;
            _ventilationActionElapsed = 0f;
            SetActionProgress(0f, true);
        }

        void UpdateLockInteractionAction()
        {
            if (!_ventilationInteractionMode || !_ventilationActionRunning || !_ventilationActionHeld) return;

            _ventilationActionElapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_ventilationActionElapsed / _ventilationActionDuration);
            SetActionProgress(progress, true);
            if (progress < 1f) return;

            if (_stagedItemInventorySlot >= 0 && _stagedItemInventorySlot < _inventoryItems.Length)
                _inventoryItems[_stagedItemInventorySlot].gameObject.SetActive(false);
            _itemInLockSlot = false;
            _stagedItemInventorySlot = -1;
            if (_lockItemImage != null) _lockItemImage.gameObject.SetActive(false);
            _ventilationActionRunning = false;
            _ventilationActionHeld = false;
            CloseLockInteraction(true);
            PlayerMovement2D.NotifyVentilationOpened();
        }

        void SetActionProgress(float progress, bool visible)
        {
            if (_actionProgressBackground != null)
                _actionProgressBackground.gameObject.SetActive(visible);
            if (_actionProgressFill != null)
            {
                RectTransform fill = _actionProgressFill.rectTransform;
                float width = _actionProgressBackground != null ? _actionProgressBackground.rect.width : 355f;
                fill.sizeDelta = new Vector2(Mathf.Max(0f, width * Mathf.Clamp01(progress)), 0f);
                fill.gameObject.SetActive(visible);
            }
            if (_useButtonRect != null && _actionProgressBackground != null)
                _actionProgressBackground.SetAsLastSibling();
        }

        void BuildDevelopmentPlaceholder()
        {
            if (_developmentPlaceholderRoot != null) return;

            var canvas = _loadOverlay != null ? _loadOverlay.parent : null;
            if (canvas == null) return;
            _developmentPlaceholderRoot = UIFactory.CreateRect("DevelopmentPlaceholder", canvas);
            UIFactory.Stretch(_developmentPlaceholderRoot);
            var background = UIFactory.CreateImage(_developmentPlaceholderRoot, "BlackBackground", null, Color.black);
            UIFactory.Stretch(background.rectTransform);
            background.raycastTarget = true;
            var text = UIFactory.CreateText(_developmentPlaceholderRoot, "Message", string.Empty, 48f,
                MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Normal,
                MenuTheme.MainMenuButtonFont);
            LocalizedText.Bind(text, LanguageLines.DevelopmentPlaceholder);
            text.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            UIFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1200f, 220f));
            _developmentPlaceholderRoot.gameObject.SetActive(false);
        }

        void ShowLockInteraction()
        {
            if (_lockInteractionOpen || (_doorUnlocked && !_valveInteractionMode && !_ventilationInteractionMode) || _isOpen || _boardIsOpen)
            {
                return;
            }

            _lockInteractionOpen = true;
            _ventilationActionRunning = false;
            _ventilationActionHeld = false;
            _ventilationActionElapsed = 0f;
            SetActionProgress(0f, _ventilationInteractionMode);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_boardRoot != null)
            {
                _boardRootSiblingIndex = _boardRoot.GetSiblingIndex();
                _boardRoot.SetAsLastSibling();
            }
            if (_inventoryRoot != null) _inventoryRoot.gameObject.SetActive(true);
            ArrangeBoardLockInventoryOrder();
            if (_pauseButton != null) _pauseButtonSiblingIndex = _pauseButton.Root.GetSiblingIndex();
            if (_boardButton != null) _boardButtonSiblingIndex = _boardButton.Root.GetSiblingIndex();
            if (_lockInteractionRoutine != null) StopCoroutine(_lockInteractionRoutine);
            _lockInteractionRoutine = StartCoroutine(CaptureBackgroundThenShowLockInteraction());
        }

        IEnumerator CaptureBackgroundThenShowLockInteraction()
        {
            yield return new WaitForEndOfFrame();
            var texture = CaptureBlurredBackground();
            if (texture != null) _lockBlurImage.texture = texture;
            _lockInteractionRoot.gameObject.SetActive(true);
            _lockInteractionRoot.SetAsLastSibling();
            ArrangeBoardLockInventoryOrder();
            if (_pauseButton != null)
            {
                _pauseButton.Root.SetAsLastSibling();
                _pauseButton.Button.interactable = false;
            }
            if (_boardButton != null)
            {
                _boardButton.Root.SetAsLastSibling();
                _boardButton.Button.interactable = false;
            }
            _lockInteractionRoutine = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void CloseLockInteraction(bool usedKey)
        {
            if (!_lockInteractionOpen) return;
            if (_ventilationActionRunning) EndVentilationActionHold();
            if (_lockInteractionRoutine != null)
            {
                StopCoroutine(_lockInteractionRoutine);
                _lockInteractionRoutine = null;
            }

            if (!usedKey && _keyInLockSlot)
            {
                ReturnKeyToInventory();
            }
            if (!usedKey && _itemInLockSlot)
            {
                ReturnStagedItemToInventory();
            }
            _lockInteractionOpen = false;
            _ventilationActionRunning = false;
            _ventilationActionHeld = false;
            SetActionProgress(0f, false);
            _ventilationInteractionMode = false;
            _lockInteractionRoot.gameObject.SetActive(false);
            _lockBlurImage.texture = null;
            if (_boardRoot != null)
            {
                _boardRoot.SetSiblingIndex(Mathf.Min(_boardRootSiblingIndex, _boardRoot.parent.childCount - 1));
            }
            ArrangeBoardLockInventoryOrder();
            if (_pauseButton != null)
            {
                _pauseButton.Button.interactable = true;
                _pauseButton.Root.SetSiblingIndex(Mathf.Min(_pauseButtonSiblingIndex, _pauseButton.Root.parent.childCount - 1));
            }
            if (_boardButton != null)
            {
                _boardButton.Button.interactable = true;
                _boardButton.Root.SetSiblingIndex(Mathf.Min(_boardButtonSiblingIndex, _boardButton.Root.parent.childCount - 1));
            }
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
                _blurTexture = null;
            }
            Time.timeScale = _previousTimeScale;
        }

        void UseKeyInLock()
        {
            if (_ventilationInteractionMode) return;

            if (_valveInteractionMode)
            {
                if (_itemInLockSlot && _lockItemImage != null && _lockItemImage.gameObject.activeSelf &&
                    _lockItemImage.sprite != null && IsOilCanSpriteName(_lockItemImage.sprite.name))
                {
                    if (_stagedItemInventorySlot >= 0 && _stagedItemInventorySlot < _inventoryItems.Length)
                        _inventoryItems[_stagedItemInventorySlot].gameObject.SetActive(false);
                    _itemInLockSlot = false;
                    _stagedItemInventorySlot = -1;
                    _lockItemImage.gameObject.SetActive(false);
                    CloseLockInteraction(true);
                    PlayerMovement2D.NotifyValveLubricated();
                }
                else
                {
                    if (_itemInLockSlot) ReturnStagedItemToInventory();
                    CloseLockInteraction(false);
                    PlayerMovement2D.NotifyValveInteractionRejected();
                }
                return;
            }

            if (!_keyInLockSlot || _lockItemImage == null || !_lockItemImage.gameObject.activeSelf)
            {
                return;
            }

            _keyInLockSlot = false;
            _lockItemImage.gameObject.SetActive(false);
            if (_keyInventorySlot >= 0 && _keyInventorySlot < _inventoryItems.Length)
            {
                _inventoryItems[_keyInventorySlot].gameObject.SetActive(false);
            }
            _keyInventorySlot = -1;
            OpenDoorAndCreateTransitionBarrier();
            CloseLockInteraction(true);
        }

        void ReturnKeyToInventory()
        {
            int slot = _keyInventorySlot;
            if (slot < 0 || slot >= _inventoryItems.Length || _inventoryItems[slot].gameObject.activeSelf)
            {
                slot = FindFreeInventorySlot();
            }
            if (slot >= 0)
            {
                CopyInventoryItemDisplay(_lockItemImage, _inventoryItems[slot]);
                _inventoryItems[slot].gameObject.SetActive(true);
                _keyInventorySlot = slot;
            }
            _lockItemImage.gameObject.SetActive(false);
            _keyInLockSlot = false;
        }

        void ReturnStagedItemToInventory()
        {
            int slot = _stagedItemInventorySlot;
            if (slot < 0 || slot >= _inventoryItems.Length ||
                (_inventoryItems[slot].gameObject.activeSelf && slot != _keyInventorySlot))
            {
                slot = FindFreeInventorySlot();
            }
            if (slot >= 0 && _lockItemImage != null && _lockItemImage.sprite != null)
            {
                Image item = _inventoryItems[slot];
                CopyInventoryItemDisplay(_lockItemImage, item);
                item.color = Color.white;
                item.raycastTarget = true;
                item.gameObject.SetActive(true);
            }
            if (_lockItemImage != null) _lockItemImage.gameObject.SetActive(false);
            _itemInLockSlot = false;
            _stagedItemInventorySlot = -1;
        }

        static void CopyInventoryItemDisplay(Image source, Image destination)
        {
            if (source == null || destination == null) return;

            destination.sprite = source.sprite;
            destination.preserveAspect = source.preserveAspect;
            destination.type = source.type;
            destination.fillMethod = source.fillMethod;
            destination.fillAmount = source.fillAmount;
            destination.fillClockwise = source.fillClockwise;
            destination.fillOrigin = source.fillOrigin;
            destination.useSpriteMesh = source.useSpriteMesh;
            destination.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            destination.rectTransform.sizeDelta = source.rectTransform.sizeDelta;
            destination.rectTransform.localRotation = source.rectTransform.localRotation;
        }

        int FindFreeInventorySlot()
        {
            for (int i = 0; i < _inventoryItems.Length; i++)
            {
                if (!_inventoryItems[i].gameObject.activeSelf) return i;
            }
            return -1;
        }

        public static bool IsLockInteractionOpen
        {
            get { return _instance != null && _instance._lockInteractionOpen; }
        }

        public static bool HasInventoryItem(string spriteName)
        {
            if (_instance == null || _instance._inventoryItems == null || string.IsNullOrEmpty(spriteName))
                return false;
            for (int i = 0; i < _instance._inventoryItems.Length; i++)
            {
                Image item = _instance._inventoryItems[i];
                if (item != null && item.gameObject.activeSelf && item.sprite != null &&
                    (item.sprite.name == spriteName ||
                     (spriteName == "OilCan" && IsOilCanSpriteName(item.sprite.name)) ||
                     (spriteName == "SpannerforInventory" && IsSpannerSpriteName(item.sprite.name)))) return true;
            }
            return false;
        }

        internal bool CanDragInventoryItem(int index)
        {
            return _lockInteractionOpen && index >= 0 && index < _inventoryItems.Length &&
                   _inventoryItems[index].gameObject.activeSelf && !_keyInLockSlot && !_itemInLockSlot;
        }

        internal RectTransform DragRoot
        {
            get { return _inventoryRoot; }
        }

        internal bool HandleInventoryDrop(Image draggedItem, int inventoryIndex)
        {
            if (!_lockInteractionOpen || _keyInLockSlot || _itemInLockSlot || draggedItem == null ||
                draggedItem.sprite == null || inventoryIndex < 0 || inventoryIndex >= _inventoryItems.Length ||
                draggedItem != _inventoryItems[inventoryIndex]) return false;

            if (_valveInteractionMode)
            {
                _stagedItemInventorySlot = inventoryIndex;
                CopyInventoryItemDisplay(draggedItem, _lockItemImage);
                _lockItemImage.gameObject.SetActive(true);
                _itemInLockSlot = true;
            }
            else if (_ventilationInteractionMode)
            {
                if (!IsSpannerSpriteName(draggedItem.sprite.name)) return false;
                _stagedItemInventorySlot = inventoryIndex;
                CopyInventoryItemDisplay(draggedItem, _lockItemImage);
                _lockItemImage.gameObject.SetActive(true);
                _itemInLockSlot = true;
            }
            else
            {
                if (!draggedItem.sprite.name.StartsWith("Key")) return false;
                _keyInventorySlot = inventoryIndex;
                CopyInventoryItemDisplay(draggedItem, _lockItemImage);
                _lockItemImage.gameObject.SetActive(true);
                _keyInLockSlot = true;
            }

            var dragHandler = draggedItem.GetComponent<InventoryItemDragHandler>();
            if (dragHandler != null) dragHandler.MarkStagedForLock();
            return true;
        }

        internal bool HandleLockSlotDrop(Image draggedItem, int inventoryIndex)
        {
            return HandleInventoryDrop(draggedItem, inventoryIndex);
        }

        static void MoveBarrierToNewScreen(GameObject barrier, float x, float? y = null)
        {
            if (barrier == null) return;
            Vector3 position = barrier.transform.position;
            position.x = x;
            if (y.HasValue) position.y = y.Value;
            barrier.transform.position = position;
            barrier.SetActive(true);
        }

        void OpenDoorAndCreateTransitionBarrier()
        {
            _doorUnlocked = true;
            if (_rightDoorOpen == null) _rightDoorOpen = FindSceneObjectIncludingInactive("RightDoorOpen");
            if (_leftDoorOpen == null) _leftDoorOpen = FindSceneObjectIncludingInactive("LeftDoorOpen");
            if (_rightDoorOpen != null) _rightDoorOpen.SetActive(true);
            else Debug.LogWarning("RightDoorOpen was not found in the active scene.", this);
            if (_leftDoorOpen != null) _leftDoorOpen.SetActive(true);
            else Debug.LogWarning("LeftDoorOpen was not found in the active scene.", this);
            if (_rightBarrier != null) _rightBarrier.SetActive(false);

            QuestMenu.PlayerMovement2D.NotifyDoorUnlocked();

            CreateTransitionBarrier();
        }

        void CreateTransitionBarrier()
        {
            if (_nextBackgroundBarrier != null) return;
            _nextBackgroundBarrier = new GameObject("NextBackgroundBarrier", typeof(BoxCollider2D));
            _nextBackgroundBarrier.transform.position = new Vector3(967.1f, 535f, 0f);
            var barrier = _nextBackgroundBarrier.GetComponent<BoxCollider2D>();
            barrier.size = new Vector2(0.5f, 1080f);
            barrier.isTrigger = true;
            _nextBackgroundBarrier.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        public static void PlayDoorTransition()
        {
            if (_instance != null && !_instance._transitionRunning && _instance._locationIndex == 1)
            {
                _instance.StartCoroutine(_instance.DoorTransition(2, new Vector2(955f, 536f)));
            }
        }

        public static void TryReturnToPreviousLocation(GameObject barrier)
        {
            if (_instance == null || _instance._transitionRunning || _instance._locationIndex <= 1 ||
                _instance._locationIndex == 4 || barrier == null || barrier != _instance._leftBarrier)
            {
                return;
            }

            if (_instance._locationIndex == 3)
            {
                _instance.StartCoroutine(_instance.DoorTransition(2, new Vector2(966f, 536f)));
            }
            else
            {
                _instance.StartCoroutine(_instance.DoorTransition(1, new Vector2(964f, 536f)));
            }
        }

        public static void UnlockThirdLocation()
        {
            if (_instance == null) return;
            _instance._thirdLocationUnlocked = true;
            if (_instance._locationIndex == 2 && _instance._rightBarrier != null)
                _instance._rightBarrier.SetActive(true);
        }

        public static void TryAdvanceToThirdLocation(GameObject barrier)
        {
            if (_instance == null || _instance._transitionRunning || _instance._locationIndex == 4 ||
                _instance._locationIndex != 2 || !_instance._thirdLocationUnlocked ||
                barrier == null || barrier != _instance._rightBarrier)
            {
                return;
            }

            _instance.StartCoroutine(_instance.DoorTransition(3, new Vector2(951.5f, 536f)));
        }

        public static void TryEnterFourthLocation()
        {
            if (_instance == null || _instance._transitionRunning || _instance._locationIndex != 3)
                return;

            if (PlayerMovement2D.HasInstance)
            {
                _instance.StartCoroutine(_instance.DoorTransition(4, Vector2.zero));
            }
        }


        public static void SetSfxVolume(float volume)
        {
            if (_instance != null && _instance._rainAudioSource != null)
            {
                _instance._rainAudioSource.volume = Mathf.Clamp01(volume);
            }
        }

        void StartFirstLocationRain()
        {
            SetLocationRain(1);
        }

        void SetLocationRain(int locationIndex)
        {
            string soundPath = locationIndex == 1 ? "Sound/RainSound1"
                : locationIndex == 4 ? "Sound/WhiteNoise"
                : "Sound/RainSound2";
            AudioClip rainClip = Resources.Load<AudioClip>(soundPath);
            if (rainClip == null)
            {
                Debug.LogWarning("Rain audio was not found at Resources/" + soundPath + ".", this);
                return;
            }

            if (locationIndex == 1)
            {
                var introduction = GameObject.Find("Introduction");
                if (introduction != null)
                {
                    var introductionAudio = introduction.GetComponent<AudioSource>();
                    if (introductionAudio != null && introductionAudio.clip == rainClip)
                    {
                        introductionAudio.Stop();
                        introductionAudio.enabled = false;
                    }
                }
            }

            if (_rainAudioSource == null)
            {
                var rainObject = new GameObject("LocationRainAudio");
                _rainAudioSource = rainObject.AddComponent<AudioSource>();
                _rainAudioSource.playOnAwake = false;
                _rainAudioSource.loop = true;
                _rainAudioSource.spatialBlend = 0f;
            }
            if (_rainAudioSource.clip != rainClip)
            {
                _rainAudioSource.Stop();
                _rainAudioSource.clip = rainClip;
            }
            _rainAudioSource.volume = GameSettings.SfxVolume;
            if (!_rainAudioSource.isPlaying) _rainAudioSource.Play();
        }

        void ApplyLocationVisuals(int locationIndex)
        {
            _background = FindSceneObjectByPath("Canvas/Background");
            if (_background == null)
            {
                Debug.LogError("Could not find the Background object at Canvas/Background.", this);
            }
            else
            {
                _background.SetActive(true);
                Image backgroundImage = _background.GetComponent<Image>();
                string spritePath = locationIndex == 1 ? "Scene1/Scene1_1"
                    : locationIndex == 2 ? "Scene1/Scene2_1"
                    : locationIndex == 3 ? "Scene1/Scene2_2"
                    : "Scene1/Scene3_1";
                Sprite[] sprites = Resources.LoadAll<Sprite>(spritePath);
                if (backgroundImage == null)
                {
                    Debug.LogError("Canvas/Background does not have a UI Image component.", this);
                }
                else if (sprites.Length == 0 || sprites[0] == null)
                {
                    Debug.LogError("Could not load a Sprite from Resources/" + spritePath + ".png.", this);
                }
                else
                {
                    backgroundImage.sprite = sprites[0];
                    backgroundImage.enabled = true;
                    backgroundImage.SetAllDirty();
                    Debug.Log("Canvas/Background Source Image set to " + spritePath + ".png.", this);
                }
            }

            SetLocationInteractiveObjects(locationIndex);
            if (_rightDoorOpen != null) _rightDoorOpen.SetActive(locationIndex == 1 && _doorUnlocked);
            if (_leftDoorOpen != null) _leftDoorOpen.SetActive(locationIndex == 1 && _doorUnlocked);
        }

        IEnumerator DoorTransition(int destinationLocation, Vector2 playerPosition)
        {
            _transitionRunning = true;
            if (destinationLocation == 2 && _locationIndex == 1 && _nextBackgroundBarrier != null)
                _nextBackgroundBarrier.SetActive(false);

            var canvas = _inventoryRoot.parent;
            var overlay = UIFactory.CreateImage(canvas, "DoorTransitionFade", null, Color.black);
            UIFactory.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            overlay.transform.SetAsLastSibling();

            const float duration = 0.6f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            group.alpha = 1f;
            int previousLocation = _locationIndex;
            _locationIndex = Mathf.Clamp(destinationLocation, 1, 4);
            if (previousLocation == 4 && _locationIndex != 4) StopPoisonTimer();
            _inSecondLocation = _locationIndex >= 2;
            ApplyLocationVisuals(_locationIndex);
            SetLocationRain(_locationIndex);
            PlayerMovement2D.SetLocationRunSound(_inSecondLocation);
            if (_locationIndex == 4)
                PlayerMovement2D.MoveToWorldPosition(new Vector2(955.5f, 536f));
            else
                PlayerMovement2D.MoveToWorldPosition(playerPosition);

            if (_locationIndex == 1)
            {
                MoveBarrierToNewScreen(_leftBarrier, 953f);
                if (_rightBarrier != null) _rightBarrier.SetActive(false);
                SetFlashlightActive(false);
                if (_doorUnlocked) CreateTransitionBarrier();
            }
            else
            {
                MoveBarrierToNewScreen(_leftBarrier, _locationIndex == 3 ? 949f : 952f, 540f);
                MoveBarrierToNewScreen(_rightBarrier, 969f);
                if (_rightBarrier != null)
                    _rightBarrier.SetActive(_locationIndex == 2 ||
                                            (_locationIndex == 3 && _thirdLocationUnlocked) ||
                                            _locationIndex == 4);
                SetFlashlightActive(true);
                if (_nextBackgroundBarrier != null)
                {
                    Destroy(_nextBackgroundBarrier);
                    _nextBackgroundBarrier = null;
                }
            }
            yield return new WaitForSecondsRealtime(0.25f);
            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            Destroy(overlay.gameObject);
            _transitionRunning = false;
        }

        void BuildFlashlight(Transform canvas)
        {
            var shader = Resources.Load<Shader>("FlashlightCircle");
            if (shader == null)
            {
                Debug.LogError("Resources/FlashlightCircle.shader was not found.", this);
                return;
            }

            _flashlightMaterial = new Material(shader);
            _flashlightMaterial.SetColor("_Color", Color.black);
            _flashlightMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
            _flashlightMaterial.SetFloat("_Radius", 0.5f);
            _flashlightMaterial.SetFloat("_Softness", 0.3f);

            var flashlightObject = new GameObject("FlashlightDarkness", typeof(RectTransform), typeof(RawImage));
            flashlightObject.transform.SetParent(canvas, false);
            var rect = (RectTransform)flashlightObject.transform;
            UIFactory.Stretch(rect);
            _flashlightImage = flashlightObject.GetComponent<RawImage>();
            _flashlightImage.material = _flashlightMaterial;
            _flashlightImage.color = Color.white;
            _flashlightImage.uvRect = new Rect(-0.05f, -0.15f, 1f, 1f);
            _flashlightImage.raycastTarget = false;
            Transform playerVisual = canvas.Find("PlayerVisual");
            if (playerVisual != null)
            {
                flashlightObject.transform.SetSiblingIndex(playerVisual.GetSiblingIndex() + 1);
            }
            else
            {
                flashlightObject.transform.SetAsLastSibling();
            }
            flashlightObject.SetActive(false);
        }

        void UpdateFlashlightPosition()
        {
            if (_flashlightImage == null || !_flashlightImage.gameObject.activeSelf || !PlayerMovement2D.HasInstance)
                return;

            Vector2 screenPosition = PlayerMovement2D.ScreenPosition;
            float uvOffsetX = PlayerMovement2D.IsFacingLeft ? 0.05f : -0.05f;
            _flashlightImage.uvRect = new Rect(uvOffsetX, -0.15f, 1f, 1f);
            _flashlightCenter = new Vector2(
                Mathf.Clamp01(screenPosition.x / Mathf.Max(1, Screen.width)),
                Mathf.Clamp01(screenPosition.y / Mathf.Max(1, Screen.height)));
            _flashlightMaterial.SetVector(FlashlightCenterId, new Vector4(_flashlightCenter.x, _flashlightCenter.y, 0f, 0f));
            _flashlightMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
        }

        void SetFlashlightActive(bool active)
        {
            if (_flashlightImage == null) return;
            _flashlightImage.gameObject.SetActive(active);
            if (active) UpdateFlashlightPosition();
        }

        void BuildBoard()
        {
            _boardContentRoot = UIFactory.CreateRect("BoardContent", _boardRoot);
            UIFactory.Stretch(_boardContentRoot);

            var blurObject = new GameObject("BlurredBackground", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(_boardContentRoot, false);
            UIFactory.Stretch((RectTransform)blurObject.transform);
            _boardBlurImage = blurObject.GetComponent<RawImage>();
            _boardBlurImage.raycastTarget = false;

            var dim = UIFactory.CreateImage(_boardContentRoot, "Dim", null, new Color(0f, 0f, 0f, 0.38f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var back = UIFactory.CreateButton(_boardContentRoot, "Back", string.Empty, 30f, UISprites.ButtonArt);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            StyleMainMenuButton(back);
            PlaceFromTopLeft(back.Root, 3f, 3f, 309f, 78f);
            back.Button.onClick.AddListener(CloseBoard);

            var boardArt = Resources.Load<Sprite>("UI/Board");
            var board = UIFactory.CreateImage(_boardContentRoot, "Board", boardArt, Color.white);
            PlaceFromTopLeft(board.rectTransform, 9f, 92f, 1584f, 973f);

            _visibleBoardCardIds = new int[BoardCardsPerPage];
            _trayCards = new Image[BoardCardsPerPage];
            var cardArt = Resources.Load<Sprite>("UI/CardforBoard");
            _boardCardBackArt = Resources.Load<Sprite>("UI/CardforBoard2");
            float[] cardY = { 58f, 352f, 646f };
            for (int i = 0; i < _trayCards.Length; i++)
            {
                var card = UIFactory.CreateImage(_boardContentRoot, "ClueCardSlot" + (i + 1), cardArt, Color.white);
                PlaceFromTopLeft(card.rectTransform, 1662f, cardY[i], 186f, 263f);
                card.raycastTarget = true;
                card.gameObject.SetActive(false);
                _trayCards[i] = card;
                card.gameObject.AddComponent<BoardClueCardDragHandler>().Initialize(this, 0);
            }

            var paginationArt = Resources.Load<Sprite>("UI/ConfirmMenuForDeleteSave");
            var leftPlate = UIFactory.CreateImage(_boardContentRoot, "PreviousCardsPlate", paginationArt, Color.white);
            _previousBoardPagePlate = leftPlate;
            PlaceFromTopLeft(leftPlate.rectTransform, 1610f, 953f, 131f, 84f);

            var rightPlate = UIFactory.CreateImage(_boardContentRoot, "NextCardsPlate", paginationArt, Color.white);
            _nextBoardPagePlate = rightPlate;
            PlaceFromTopLeft(rightPlate.rectTransform, 1780f, 953f, 131f, 84f);

            var left = UIFactory.CreateButton(_boardContentRoot, "PreviousCards", string.Empty, 24f, UISprites.SwitchLeftArt);
            _previousBoardPageButton = left;
            UIFactory.Place(left.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1632f, -960f), new Vector2(63f, 71f));
            left.Label.gameObject.SetActive(false);
            left.Button.onClick.AddListener(() => ChangeBoardPage(-1));

            var right = UIFactory.CreateButton(_boardContentRoot, "NextCards", string.Empty, 24f, UISprites.SwitchRightArt);
            _nextBoardPageButton = right;
            UIFactory.Place(right.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1812f, -960f), new Vector2(63f, 71f));
            right.Label.gameObject.SetActive(false);
            right.Button.onClick.AddListener(() => ChangeBoardPage(1));

            _boardCardArt = cardArt;
            var workAreaObject = new GameObject("BoardWorkArea", typeof(RectTransform), typeof(Image));
            workAreaObject.transform.SetParent(_boardContentRoot, false);
            _boardWorkArea = (RectTransform)workAreaObject.transform;
            UIFactory.Place(_boardWorkArea, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(845f, -486f), new Vector2(1264f, 890f));
            var workAreaImage = workAreaObject.GetComponent<Image>();
            workAreaImage.color = new Color(1f, 1f, 1f, 0f);
            workAreaImage.raycastTarget = false;

            _boardThreadRoot = UIFactory.CreateRect("BoardThreads", _boardWorkArea);
            UIFactory.Stretch(_boardThreadRoot);
            _boardPlacedCardsRoot = UIFactory.CreateRect("PlacedClueCards", _boardWorkArea);
            UIFactory.Stretch(_boardPlacedCardsRoot);
            _boardWorkArea.SetAsLastSibling();
            _boardContentRoot.SetAsFirstSibling();

            UpdateBoardPage();
            _boardContentRoot.gameObject.SetActive(false);
        }

        public RectTransform BoardWorkArea => _boardWorkArea;
        public Transform BoardPlacedCardsRoot => _boardPlacedCardsRoot;
        public Sprite BoardCardArt => _boardCardArt;


        public void SelectBoardCardForThread(RectTransform card, Outline outline)
        {
            if (_selectedBoardCard == card)
            {
                if (outline != null) outline.enabled = false;
                _selectedBoardCard = null;
                return;
            }

            if (_selectedBoardCard != null)
            {
                RectTransform first = _selectedBoardCard;
                var previousOutline = first.GetComponent<Outline>();
                if (previousOutline != null) previousOutline.enabled = false;
                if (RemoveBoardThread(first, card))
                {
                    _selectedBoardCard = null;
                    if (outline != null) outline.enabled = false;
                    return;
                }

                DrawBoardThread(first, card);
                _selectedBoardCard = card;
                if (outline != null) outline.enabled = true;
                return;
            }

            _selectedBoardCard = card;
            if (outline != null) outline.enabled = true;
        }

        bool RemoveBoardThread(RectTransform first, RectTransform second)
        {
            if (first == null || second == null || _boardThreadRoot == null) return false;
            var connectors = _boardWorkArea.GetComponentsInChildren<BoardThreadConnector>(true);
            for (int i = 0; i < connectors.Length; i++)
            {
                if (connectors[i].Connects(first, second))
                {
                    Destroy(connectors[i].gameObject);
                    return true;
                }
            }
            return false;
        }

        public void FlipBoardCard(RectTransform card, int cardId, bool flipped)
        {
            if (card == null) return;
            Image image = card.GetComponent<Image>();
            if (image != null) image.sprite = flipped ? _boardCardBackArt : _boardCardArt;
            for (int i = card.childCount - 1; i >= 0; i--)
            {
                Transform child = card.GetChild(i);
                if (child.name.StartsWith("BoardClueContent_")) Destroy(child.gameObject);
            }
            if (flipped)
            {
                CreateBoardCardBackText(card, cardId);
            }
            else
            {
                UpdateBoardClueCardContents(card, cardId);
            }
        }

        void CreateBoardCardBackText(Transform card, int cardId)
        {
            int line = cardId == 1 ? LanguageLines.DeadEngineerCardBack
                : cardId == 2 ? LanguageLines.SchemeCardBack
                : cardId == 3 ? LanguageLines.SpannerCardBack
                : cardId == 4 ? LanguageLines.ToxicChemicalSuppliersCardBack
                : cardId == 5 ? LanguageLines.MaskedPersonPhotographCardBack
                : cardId == 6 ? LanguageLines.ThreateningLetterCardBack
                : LanguageLines.EncryptedDiaryCardBack;
            var text = UIFactory.CreateText(card, "BoardClueContent_BackText_" + cardId,
                string.Empty, 24f, Color.black, TextAlignmentOptions.Top,
                FontStyles.Normal, MenuTheme.SettingsFont);
            LocalizedText.Bind(text, line);
            text.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            UIFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(160f, 239f));
        }

        public static bool GrantBoardClueCard(int cardId)
        {
            return _instance != null && _instance.AddBoardClueCard(cardId, null);
        }

        public static bool GrantBoardClueCard(int cardId, GameObject source)
        {
            return _instance != null && _instance.AddBoardClueCard(cardId, source);
        }

        public static bool HasBoardClueCard(int cardId)
        {
            return _instance != null && _instance._boardInventoryCards.Contains(cardId);
        }

        bool AddBoardClueCard(int cardId, GameObject source)
        {
            if (cardId < 1 || cardId > MaxBoardCards || _boardInventoryCards.Contains(cardId)) return false;
            _boardInventoryCards.Add(cardId);
            _boardInventoryCards.Sort();
            UpdateBoardPage();
            if (source != null) StartCoroutine(AnimateClueCardToBoardIcon(cardId, source));
            return true;
        }

        IEnumerator AnimateClueCardToBoardIcon(int cardId, GameObject source)
        {
            if (source == null || _boardButton == null || _boardButton.Root == null) yield break;

            Sprite cardSprite = Resources.Load<Sprite>("UI/CardforBoard");
            if (cardSprite == null) cardSprite = _boardCardArt;
            if (cardSprite == null) yield break;

            RectTransform sourceRect = source.transform as RectTransform;
            if (sourceRect == null) yield break;

            Image flyingCard = UIFactory.CreateImage(_inventoryRoot.parent, "ClueCardPickupAnimation_" + cardId,
                cardSprite, Color.white);
            flyingCard.raycastTarget = false;
            flyingCard.preserveAspect = true;
            RectTransform flyingRect = flyingCard.rectTransform;
            UIFactory.Place(flyingRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(186f, 263f));
            UpdateBoardClueCardContents(flyingCard.transform, cardId);

            Vector2 startScreen = GetScreenCenter(sourceRect);
            Vector2 endScreen = GetScreenCenter(_boardButton.Root);
            RectTransform animationCanvas = _inventoryRoot.parent as RectTransform;
            if (animationCanvas == null)
            {
                Destroy(flyingCard.gameObject);
                yield break;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(animationCanvas, startScreen, null,
                out Vector2 startLocal);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(animationCanvas, endScreen, null,
                out Vector2 endLocal);
            flyingRect.anchoredPosition = startLocal;

            const float duration = 0.75f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (flyingCard == null || _boardButton == null || _boardButton.Root == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                flyingRect.anchoredPosition = Vector2.Lerp(startLocal, endLocal, eased);
                float scale = Mathf.Lerp(1f, 0.2f, eased);
                flyingRect.localScale = new Vector3(scale, scale, 1f);
                flyingCard.color = new Color(1f, 1f, 1f, 1f - eased);
                yield return null;
            }

            Destroy(flyingCard.gameObject);
        }

        public void SetTrayCardVisible(int cardNumber, bool visible)
        {
            if (_trayCards == null) return;
            if (visible) _placedBoardCardNumbers.Remove(cardNumber);
            else _placedBoardCardNumbers.Add(cardNumber);
            UpdateBoardPage();
        }

        public void ReturnPlacedCard(RectTransform card, int cardNumber)
        {
            if (card == null)
            {
                return;
            }

            if (_selectedBoardCard == card)
            {
                _selectedBoardCard = null;
            }

            var connections = _boardWorkArea.GetComponentsInChildren<BoardThreadConnector>(true);
            for (int i = 0; i < connections.Length; i++)
            {
                if (connections[i].References(card))
                {
                    Destroy(connections[i].gameObject);
                }
            }

            Destroy(card.gameObject);
            int inventoryIndex = _boardInventoryCards.IndexOf(cardNumber);
            _boardPage = Mathf.Max(0, inventoryIndex / BoardCardsPerPage);
            SetTrayCardVisible(cardNumber, true);
        }

        void DrawBoardThread(RectTransform first, RectTransform second, float width = 5f)
        {
            if (first == null || second == null || _boardThreadRoot == null)
            {
                return;
            }

            Vector2 start = _boardWorkArea.InverseTransformPoint(first.position);
            Vector2 end = _boardWorkArea.InverseTransformPoint(second.position);
            Vector2 difference = end - start;
            var thread = UIFactory.CreateImage(_boardWorkArea, "RedThread", UISprites.Rounded,
                new Color32(0xFF, 0x69, 0x61, 0xFF));
            thread.raycastTarget = false;
            var rect = thread.rectTransform;
            UIFactory.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                start, new Vector2(difference.magnitude, width));
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg);
            rect.SetAsFirstSibling();
            thread.gameObject.AddComponent<BoardThreadConnector>().Initialize(_boardWorkArea, first, second, rect);
        }

        void UpdateBoardPage()
        {
            if (_trayCards == null) return;

            List<int> availableCards = new List<int>();
            for (int i = 0; i < _boardInventoryCards.Count; i++)
            {
                int cardId = _boardInventoryCards[i];
                if (!_placedBoardCardNumbers.Contains(cardId)) availableCards.Add(cardId);
            }

            int pageCount = Mathf.Max(1, Mathf.CeilToInt((float)availableCards.Count / BoardCardsPerPage));
            _boardPage = Mathf.Clamp(_boardPage, 0, pageCount - 1);
            for (int slot = 0; slot < _trayCards.Length; slot++)
            {
                int index = _boardPage * BoardCardsPerPage + slot;
                bool hasCard = index < availableCards.Count;
                Image cardImage = _trayCards[slot];
                cardImage.enabled = true;
                cardImage.gameObject.SetActive(hasCard);
                _visibleBoardCardIds[slot] = hasCard ? availableCards[index] : 0;
                int cardId = hasCard ? availableCards[index] : 0;
                BoardClueCardDragHandler dragHandler = cardImage.GetComponent<BoardClueCardDragHandler>();
                if (dragHandler != null) dragHandler.SetCardNumber(cardId);
                UpdateBoardClueCardContents(cardImage.transform, cardId);
            }

            bool showPreviousPage = availableCards.Count > BoardCardsPerPage && _boardPage > 0;
            bool showNextPage = availableCards.Count > BoardCardsPerPage && _boardPage < pageCount - 1;
            if (_previousBoardPageButton != null)
                _previousBoardPageButton.Root.gameObject.SetActive(showPreviousPage);
            if (_previousBoardPagePlate != null)
                _previousBoardPagePlate.gameObject.SetActive(showPreviousPage);
            if (_nextBoardPageButton != null)
                _nextBoardPageButton.Root.gameObject.SetActive(showNextPage);
            if (_nextBoardPagePlate != null)
                _nextBoardPagePlate.gameObject.SetActive(showNextPage);
        }

        public void UpdateBoardClueCardContents(Transform card, int cardId)
        {
            for (int i = card.childCount - 1; i >= 0; i--)
            {
                Transform child = card.GetChild(i);
                if (child.name.StartsWith("BoardClueContent_")) Destroy(child.gameObject);
            }

            if (cardId < 1 || cardId > 7) return;

            int titleLine;
            Vector2 imageSize;
            Vector2 imagePosition;
            string illustrationPath;
            switch (cardId)
            {
                case 1:
                    titleLine = LanguageLines.DeadEngineerClueTitle;
                    imageSize = new Vector2(145f, 39f);
                    imagePosition = new Vector2(0f, 20f);
                    illustrationPath = "Sprites/Scene2_1/DeadEngineer";
                    break;
                case 2:
                    titleLine = LanguageLines.EngineerSchemeClueTitle;
                    imageSize = new Vector2(126f, 100f);
                    imagePosition = new Vector2(0f, 30f);
                    illustrationPath = "Sprites/Scene2_1/Scheme";
                    break;
                case 3:
                    titleLine = LanguageLines.SpannerBloodClueTitle;
                    imageSize = new Vector2(135f, 43f);
                    imagePosition = new Vector2(0f, 26f);
                    illustrationPath = "Sprites/Scene2_1/SpannerforOutlining";
                    break;
                case 4:
                    titleLine = LanguageLines.ToxicChemicalSuppliersTitle;
                    imageSize = new Vector2(128f, 93f);
                    imagePosition = new Vector2(0f, 30f);
                    illustrationPath = "Sprites/Scene3_1/ForCard/ListSuppliersToxicChemicals";
                    break;
                case 5:
                    titleLine = LanguageLines.MaskedPersonPhotographTitle;
                    imageSize = new Vector2(120f, 96f);
                    imagePosition = new Vector2(0f, 30f);
                    illustrationPath = "Sprites/Scene3_1/ForCard/PhotographUnknownPerson";
                    break;
                case 6:
                    titleLine = LanguageLines.ThreateningLetterTitle;
                    imageSize = new Vector2(141f, 112f);
                    imagePosition = new Vector2(0f, 30f);
                    illustrationPath = "Sprites/Scene3_1/ForCard/ThreateningLetter";
                    break;
                default:
                    titleLine = LanguageLines.EncryptedDiaryTitle;
                    imageSize = new Vector2(138f, 63f);
                    imagePosition = new Vector2(0f, 30f);
                    illustrationPath = "Sprites/Scene3_1/EncryptedDiaryofEngineer";
                    break;
            }
            Sprite illustration = Resources.Load<Sprite>(illustrationPath);
            if (illustration == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>(illustrationPath);
                if (sprites.Length > 0) illustration = sprites[0];
            }

            var title = UIFactory.CreateText(card, "BoardClueContent_Title_" + cardId, string.Empty, 15f,
                Color.black, TextAlignmentOptions.Center, FontStyles.Normal, MenuTheme.SettingsFont);
            LocalizedText.Bind(title, titleLine);
            title.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -89f), new Vector2(140f, 35f));

            var image = UIFactory.CreateImage(card, "BoardClueContent_Image_" + cardId, illustration, Color.white);
            image.raycastTarget = false;
            UIFactory.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                imagePosition, imageSize);
        }

        static void PlaceFromTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            UIFactory.Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -y), new Vector2(width, height));
        }

        static void StyleMainMenuButton(MenuButton button)
        {
            button.Label.font = MenuTheme.MainMenuButtonFont;
            button.Label.color = MenuTheme.MainMenuButtonText;
            button.Label.fontStyle = FontStyles.Bold;
            button.Background.color = MenuTheme.MainMenuButtonTint;
        }

        static bool IsIntroductionVisible()
        {
            var introduction = GameObject.Find("Introduction");
            return introduction != null && introduction.activeInHierarchy;
        }

        void ArrangeBoardLockInventoryOrder()
        {
            if (_boardRoot == null || _lockInteractionRoot == null || _inventoryRoot == null) return;
            if (_lockInteractionRoot.parent != _boardRoot.parent || _inventoryRoot.parent != _boardRoot.parent) return;

            _lockInteractionRoot.SetAsLastSibling();
            _inventoryRoot.SetAsLastSibling();
            _boardRoot.SetAsLastSibling();
        }

        void ChangeBoardPage(int direction)
        {
            _boardPage = Mathf.Max(0, _boardPage + direction);
            UpdateBoardPage();
        }

        void OpenBoard()
        {
            ClueHintController.NotifyTabPressed();
            if (_isOpen || _boardIsOpen || IsIntroductionVisible())
            {
                return;
            }

            _boardIsOpen = true;
            _boardIsOpening = true;
            _boardRootSiblingIndex = _boardRoot.GetSiblingIndex();
            _boardRoot.SetAsLastSibling();
            ArrangeBoardLockInventoryOrder();
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _boardOpenRoutine = StartCoroutine(CaptureBackgroundThenShowBoard());
        }

        IEnumerator CaptureBackgroundThenShowBoard()
        {
            yield return new WaitForEndOfFrame();
            var texture = CaptureBlurredBackground();
            if (texture != null)
            {
                _boardBlurImage.texture = texture;
            }
            _boardContentRoot.gameObject.SetActive(true);
            ArrangeBoardLockInventoryOrder();
            _boardIsOpening = false;
            _boardOpenRoutine = null;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void CloseBoard()
        {
            if (!_boardIsOpen)
            {
                return;
            }

            if (_boardOpenRoutine != null)
            {
                StopCoroutine(_boardOpenRoutine);
                _boardOpenRoutine = null;
            }
            _boardContentRoot.gameObject.SetActive(false);
            _boardIsOpen = false;
            _boardIsOpening = false;
            _boardRoot.SetSiblingIndex(Mathf.Min(_boardRootSiblingIndex, _boardRoot.parent.childCount - 1));
            ArrangeBoardLockInventoryOrder();
            Time.timeScale = _previousTimeScale;
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
                _blurTexture = null;
            }
            _boardBlurImage.texture = null;
            PlayerMovement2D.NotifyInvestigationBoardClosed(HasReportAndWrenchThread());
        }

        bool HasReportAndWrenchThread()
        {
            if (_boardWorkArea == null) return false;
            var connectors = _boardWorkArea.GetComponentsInChildren<BoardThreadConnector>(false);
            for (int i = 0; i < connectors.Length; i++)
            {
                BoardThreadSave thread = connectors[i].ToSaveData();
                if ((thread.firstCardNumber == 1 && thread.secondCardNumber == 3) ||
                    (thread.firstCardNumber == 3 && thread.secondCardNumber == 1))
                {
                    return true;
                }
            }
            return false;
        }

        void Open()
        {
            if (_isOpen || _isOpening)
            {
                return;
            }

            _isOpen = true;
            _isOpening = true;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _openRoutine = StartCoroutine(CaptureBackgroundThenShow());
        }

        IEnumerator CaptureBackgroundThenShow()
        {
            yield return new WaitForEndOfFrame();

            var texture = CaptureBlurredBackground();
            if (texture != null)
            {
                _blurImage.texture = texture;
            }

            _overlayRoot.gameObject.SetActive(true);
            _isOpening = false;
            _openRoutine = null;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        Texture2D CaptureBlurredBackground()
        {
            Texture2D capture = ScreenCapture.CaptureScreenshotAsTexture();
            if (capture == null)
            {
                return null;
            }

            int width = Mathf.Max(1, capture.width / 5);
            int height = Mathf.Max(1, capture.height / 5);
            var blurred = new Texture2D(width, height, TextureFormat.RGB24, false);
            blurred.filterMode = FilterMode.Bilinear;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = capture.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
                }
            }
            blurred.SetPixels(pixels);
            blurred.Apply();
            Destroy(capture);
            _blurTexture = blurred;
            return blurred;
        }

        void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            if (_openRoutine != null)
            {
                StopCoroutine(_openRoutine);
                _openRoutine = null;
            }
            _isOpen = false;
            _isOpening = false;
            _overlayRoot.gameObject.SetActive(false);
            Time.timeScale = _previousTimeScale;
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
                _blurTexture = null;
                _blurImage.texture = null;
            }
        }

        void OpenSettings()
        {
            if (_settings != null)
            {
                _settings.Open();
            }
        }

        void Resume()
        {
            Close();
        }

        void ExitToMenu()
        {
            Time.timeScale = _previousTimeScale;
            _isOpen = false;
            SceneManager.LoadScene(MenuBootstrap.MenuSceneName);
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current == null)
            {
                new GameObject("PauseEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }
    }

    sealed class BoardClueCardDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        PauseMenuController _controller;
        int _cardNumber;
        int _draggedCardNumber;
        RectTransform _cardRect;
        RectTransform _dragRect;
        Image _cardImage;
        Transform _originalParent;
        bool _dragging;
        bool _wasPlaced;
        bool _draggedFlipped;

        public void Initialize(PauseMenuController controller, int cardNumber)
        {
            _controller = controller;
            _cardNumber = cardNumber;
            _cardRect = (RectTransform)transform;
            _cardImage = GetComponent<Image>();
        }

        public void SetCardNumber(int cardNumber)
        {
            _cardNumber = cardNumber;
        }

        public int CardNumber => _cardNumber;
        public bool IsPlaced => _controller != null && transform.parent == _controller.BoardPlacedCardsRoot;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_controller == null || _cardNumber < 1 || eventData.button != PointerEventData.InputButton.Left ||
                _controller.BoardWorkArea == null)
            {
                return;
            }

            _dragging = true;
            _draggedCardNumber = _cardNumber;
            _originalParent = _cardRect.parent;
            _wasPlaced = _originalParent == _controller.BoardPlacedCardsRoot;
            var flipHandler = _cardRect.GetComponent<BoardClueCardFlipHandler>();
            _draggedFlipped = flipHandler != null && flipHandler.IsFlipped;
            _cardImage.enabled = false;
            for (int i = 0; i < _cardRect.childCount; i++)
            {
                Transform child = _cardRect.GetChild(i);
                if (child.name.StartsWith("BoardClueContent_")) child.gameObject.SetActive(false);
            }

            var preview = UIFactory.CreateImage(_controller.BoardPlacedCardsRoot, "DraggedClueCard",
                _cardImage.sprite, Color.white);
            preview.raycastTarget = false;
            _dragRect = preview.rectTransform;
            UIFactory.Place(_dragRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(186f, 263f));
            if (_draggedFlipped)
            {
                _controller.FlipBoardCard(_dragRect, _draggedCardNumber, true);
            }
            else
            {
                _controller.UpdateBoardClueCardContents(_dragRect, _draggedCardNumber);
            }
            UpdateCardPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging)
            {
                UpdateCardPosition(eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging)
            {
                return;
            }

            bool droppedOnWorkArea = RectTransformUtility.RectangleContainsScreenPoint(
                _controller.BoardWorkArea, eventData.position, eventData.pressEventCamera);
            if (droppedOnWorkArea)
            {
                if (_wasPlaced)
                {
                    _cardRect.anchoredPosition = _dragRect.anchoredPosition;
                    RestoreOriginalCardVisual();
                    Destroy(_dragRect.gameObject);
                }
                else
                {
                    _controller.SetTrayCardVisible(_draggedCardNumber, false);
                    var placedImage = _dragRect.GetComponent<Image>();
                    if (placedImage != null)
                    {
                        placedImage.enabled = true;
                        placedImage.raycastTarget = true;
                    }
                    var outline = _dragRect.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.white;
                    outline.effectDistance = new Vector2(5f, -5f);
                    outline.enabled = false;
                    var clickHandler = _dragRect.gameObject.AddComponent<BoardPlacedCardClickHandler>();
                    clickHandler.Initialize(_controller, _dragRect, outline);
                    _dragRect.gameObject.AddComponent<BoardClueCardDragHandler>()
                        .Initialize(_controller, _draggedCardNumber);
                    _dragRect.gameObject.AddComponent<BoardClueCardFlipHandler>()
                        .Initialize(_controller, _dragRect, _draggedCardNumber, _draggedFlipped);
                    _dragRect.name = "PlacedClueCard" + _draggedCardNumber;
                }
            }
            else if (_wasPlaced)
            {
                Destroy(_dragRect.gameObject);
                _controller.ReturnPlacedCard(_cardRect, _draggedCardNumber);
            }
            else
            {
                RestoreOriginalCardVisual();
                Destroy(_dragRect.gameObject);
            }

            _dragging = false;
            _dragRect = null;
        }

        void RestoreOriginalCardVisual()
        {
            if (_cardImage != null) _cardImage.enabled = true;
            if (_cardRect == null) return;
            for (int i = 0; i < _cardRect.childCount; i++)
            {
                Transform child = _cardRect.GetChild(i);
                if (child.name.StartsWith("BoardClueContent_")) child.gameObject.SetActive(true);
            }
        }

        void UpdateCardPosition(PointerEventData eventData)
        {
            if (_dragRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _controller.BoardWorkArea, eventData.position, eventData.pressEventCamera, out Vector2 localPosition))
            {
                _dragRect.anchoredPosition = localPosition;
            }
        }
    }

    sealed class BoardClueCardFlipHandler : MonoBehaviour, IPointerClickHandler
    {
        PauseMenuController _controller;
        RectTransform _card;
        int _cardId;
        bool _flipped;
        float _lastLeftClickTime = -1f;

        public bool IsFlipped => _flipped;

        public void Initialize(PauseMenuController controller, RectTransform card, int cardId, bool flipped)
        {
            _controller = controller;
            _card = card;
            _cardId = cardId;
            _flipped = flipped;
            if (_controller != null && _card != null && _flipped)
            {
                _controller.FlipBoardCard(_card, _cardId, true);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_controller == null || eventData.button != PointerEventData.InputButton.Left) return;
            float now = Time.unscaledTime;
            if (_lastLeftClickTime >= 0f && now - _lastLeftClickTime <= 0.3f)
            {
                _flipped = !_flipped;
                _controller.FlipBoardCard(_card, _cardId, _flipped);
                _lastLeftClickTime = -1f;
                return;
            }
            _lastLeftClickTime = now;
        }
    }

    sealed class BoardPlacedCardClickHandler : MonoBehaviour, IPointerClickHandler
    {
        PauseMenuController _controller;
        RectTransform _card;
        Outline _outline;

        public void Initialize(PauseMenuController controller, RectTransform card, Outline outline)
        {
            _controller = controller;
            _card = card;
            _outline = outline;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_controller != null && eventData.button == PointerEventData.InputButton.Right)
            {
                _controller.SelectBoardCardForThread(_card, _outline);
            }
        }
    }

    sealed class BoardThreadConnector : MonoBehaviour
    {
        RectTransform _workArea;
        RectTransform _first;
        RectTransform _second;
        RectTransform _line;

        public void Initialize(RectTransform workArea, RectTransform first, RectTransform second, RectTransform line)
        {
            _workArea = workArea;
            _first = first;
            _second = second;
            _line = line;
            Update();
        }

        public bool References(RectTransform card)
        {
            return _first == card || _second == card;
        }

        public bool Connects(RectTransform first, RectTransform second)
        {
            return (_first == first && _second == second) || (_first == second && _second == first);
        }

        public BoardThreadSave ToSaveData()
        {
            return new BoardThreadSave
            {
                firstCardNumber = _first != null ? _first.GetComponent<BoardClueCardDragHandler>().CardNumber : 0,
                secondCardNumber = _second != null ? _second.GetComponent<BoardClueCardDragHandler>().CardNumber : 0,
                threadWidth = _line != null ? _line.sizeDelta.y : 5f
            };
        }

        void Update()
        {
            if (_workArea == null || _first == null || _second == null || _line == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 start = _workArea.InverseTransformPoint(_first.position);
            Vector2 end = _workArea.InverseTransformPoint(_second.position);
            Vector2 difference = end - start;
            _line.anchoredPosition = start;
            _line.sizeDelta = new Vector2(difference.magnitude, 5f);
            _line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg);
        }
    }

    sealed class InventoryItemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        PauseMenuController _controller;
        Image _image;
        Transform _originalParent;
        Vector3 _originalPosition;
        int _inventoryIndex;
        bool _dragging;
        bool _stagedForLock;

        public void Initialize(PauseMenuController controller, int index)
        {
            _controller = controller;
            _inventoryIndex = index;
            _image = GetComponent<Image>();
        }

        public void MarkStagedForLock()
        {
            _stagedForLock = true;
        }

        public void TryDrop(LockItemDropHandler target)
        {
            if (target != null) target.Accept(_image, _inventoryIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = _controller != null && _controller.CanDragInventoryItem(_inventoryIndex);
            if (!_dragging) return;
            _originalParent = transform.parent;
            _originalPosition = transform.localPosition;
            transform.SetParent(_controller.DragRoot, true);
            _image.raycastTarget = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform.parent, eventData.position, eventData.pressEventCamera, out Vector2 localPosition);
            ((RectTransform)transform).anchoredPosition = localPosition;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _image.raycastTarget = true;
            transform.SetParent(_originalParent, false);
            transform.localPosition = _originalPosition;
            if (_stagedForLock)
            {
                gameObject.SetActive(false);
                _stagedForLock = false;
            }
            _dragging = false;
        }
    }

    sealed class HoldActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        PauseMenuController _controller;

        public void Initialize(PauseMenuController controller)
        {
            _controller = controller;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && _controller != null)
                _controller.BeginVentilationActionHold();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && _controller != null)
                _controller.EndVentilationActionHold();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_controller != null) _controller.EndVentilationActionHold();
        }

        void OnDisable()
        {
            if (_controller != null) _controller.EndVentilationActionHold();
        }
    }

    sealed class LockItemDropHandler : MonoBehaviour, IDropHandler
    {
        PauseMenuController _controller;

        public void Initialize(PauseMenuController controller)
        {
            _controller = controller;
        }

        public void OnDrop(PointerEventData eventData)
        {
            var dragged = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<InventoryItemDragHandler>()
                : null;
            if (dragged != null)
            {
                dragged.TryDrop(this);
            }
        }

        public bool Accept(Image draggedItem, int inventoryIndex)
        {
            if (_controller == null || draggedItem == null) return false;
            return _controller.HandleLockSlotDrop(draggedItem, inventoryIndex);
        }
    }
}
