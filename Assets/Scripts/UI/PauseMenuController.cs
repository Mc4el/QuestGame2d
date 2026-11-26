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
        RectTransform _inventoryRoot;
        RectTransform[] _inventorySlots;
        Image[] _inventoryItems;
        RectTransform _lockInteractionRoot;
        RectTransform _lockPanel;
        RectTransform _lockItemSlot;
        Image _lockItemImage;
        Image _lockDim;
        RawImage _lockBlurImage;
        GameObject _rightDoorOpen;
        GameObject _leftDoorOpen;
        GameObject _background;
        GameObject _interactiveObjects;
        GameObject[] _currentSceneInteractiveObjects;
        GameObject _leftBarrier;
        GameObject _rightBarrier;
        GameObject _nextBackgroundBarrier;
        bool _doorUnlocked;
        bool _transitionRunning;
        RawImage _boardBlurImage;
        RawImage _flashlightImage;
        Texture2D _flashlightTexture;
        Material _flashlightMaterial;
        Vector2 _flashlightCenter = new Vector2(0.5f, 0.5f);
        static readonly int FlashlightCenterId = Shader.PropertyToID("_LightCenter");
        MenuButton _pauseButton;
        MenuButton _boardButton;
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
        int _keyInventorySlot = -1;
        int _inventorySiblingIndex;
        int _pauseButtonSiblingIndex;
        int _boardButtonSiblingIndex;
        float _previousTimeScale = 1f;
        Coroutine _openRoutine;
        Coroutine _boardOpenRoutine;
        Coroutine _lockInteractionRoutine;
        int _boardPage;
        TextMeshProUGUI[] _cardNumbers;
        Image[] _trayCards;
        RectTransform _boardWorkArea;
        RectTransform _boardThreadRoot;
        RectTransform _boardPlacedCardsRoot;
        Sprite _boardCardArt;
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
            if (_isOpen || _isOpening || _boardIsOpen || _boardIsOpening || _lockInteractionOpen)
            {
                Time.timeScale = _previousTimeScale;
            }
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
            }
            if (_flashlightTexture != null) Destroy(_flashlightTexture);
            if (_flashlightMaterial != null) Destroy(_flashlightMaterial);
        }

        void Update()
        {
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

            if (Input.GetKeyDown(KeyCode.Tab) && !introductionVisible && !_isOpen && !_boardIsOpen && !_lockInteractionOpen)
            {
                OpenBoard();
            }

            if (_loadOverlay != null && _loadOverlay.gameObject.activeSelf)
            {
                HandleLoadMenuInput();
                if (Input.GetKeyDown(KeyCode.Escape)) CloseLoadMenu();
                return;
            }

            if (!Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            if (_lockInteractionOpen)
            {
                CloseLockInteraction(false);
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

            BuildFlashlight(canvasObject.transform);
            BuildBoard(canvasObject.transform);
            BuildLockInteraction(canvasObject.transform);
            BuildLoadMenu(canvasObject.transform);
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

        void SaveCurrentGame()
        {
            if (!PlayerMovement2D.HasInstance)
            {
                return;
            }

            var data = new GameSaveData
            {
                sceneName = SceneManager.GetActiveScene().name,
                transitioned = _background != null && !_background.activeSelf,
                keyInventorySlot = _keyInventorySlot,
                inventoryItems = new string[_inventoryItems.Length],
                boardCards = CapturePlacedBoardCards(),
                boardThreads = CaptureBoardThreads(),
                sceneObjects = CaptureSceneObjects()
            };
            PlayerMovement2D.CaptureSaveData(data);
            for (int i = 0; i < _inventoryItems.Length; i++)
            {
                data.inventoryItems[i] = _inventoryItems[i].gameObject.activeSelf && _inventoryItems[i].sprite != null
                    ? _inventoryItems[i].sprite.name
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
                    var sprite = Resources.Load<Sprite>("UI/" + spriteName);
                    if (sprite == null)
                    {
                        var sprites = Resources.LoadAll<Sprite>("UI/" + spriteName);
                        if (sprites.Length > 0) sprite = sprites[0];
                    }
                    _inventoryItems[i].sprite = sprite;
                    _inventoryItems[i].gameObject.SetActive(sprite != null);
                }
            }
            _keyInventorySlot = data.keyInventorySlot;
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
            if (data.doorUnlocked && !data.transitioned)
            {
                OpenDoorAndCreateTransitionBarrier();
            }
            else if (data.transitioned)
            {
                StopFirstLocationRain();
                SetFlashlightActive(true);
            }
        }

        void RestoreBoard(GameSaveData data)
        {
            _placedBoardCardNumbers.Clear();
            if (data.boardCards != null)
            {
                for (int i = 0; i < data.boardCards.Length; i++)
                {
                    var saved = data.boardCards[i];
                    var card = UIFactory.CreateImage(_boardPlacedCardsRoot, "PlacedClueCard" + saved.cardNumber,
                        _boardCardArt, Color.white);
                    UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(saved.x, saved.y), new Vector2(186f, 263f));
                    var label = UIFactory.CreateText(card.transform, "ClueNumber", saved.cardNumber.ToString(),
                        30f, MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Bold,
                        MenuTheme.MainMenuButtonFont);
                    UIFactory.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -12f), new Vector2(186f, 40f));
                    var outline = card.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.white;
                    outline.effectDistance = new Vector2(5f, -5f);
                    outline.enabled = false;
                    card.gameObject.AddComponent<BoardPlacedCardClickHandler>()
                        .Initialize(this, card.rectTransform, outline);
                    card.gameObject.AddComponent<BoardClueCardDragHandler>()
                        .Initialize(this, saved.cardNumber - 1);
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
            _background = FindSceneObjectIncludingInactive("Background");
            _interactiveObjects = FindSceneObjectIncludingInactive("InteractiveObjects");
            _leftBarrier = FindSceneObjectIncludingInactive("LeftBarrier");
            _rightBarrier = FindSceneObjectIncludingInactive("RightBarrier");
            _nextBackgroundBarrier = FindSceneObjectIncludingInactive("NextBackgroundBarrier");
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
            if (_loadOverlay == null || !_isOpen) return;
            RefreshLoadMenu();
            _loadSelection = FindLoadSelection(-1, 1);
            _loadFirstVisible = 0;
            UpdateLoadListPosition();
            UpdateLoadSelectionVisuals();
            _loadOverlay.gameObject.SetActive(true);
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
            use.Button.onClick.AddListener(UseKeyInLock);

            _lockInteractionRoot.gameObject.SetActive(false);
        }

        void InitializeDoorObjects()
        {
            _rightDoorOpen = FindSceneObjectIncludingInactive("RightDoorOpen");
            _leftDoorOpen = FindSceneObjectIncludingInactive("LeftDoorOpen");
            _background = FindSceneObjectIncludingInactive("Background");
            _interactiveObjects = FindSceneObjectIncludingInactive("InteractiveObjects");
            _leftBarrier = FindSceneObjectIncludingInactive("LeftBarrier");
            _rightBarrier = FindSceneObjectIncludingInactive("RightBarrier");
            CacheCurrentSceneInteractiveObjects();
            if (_rightDoorOpen != null) _rightDoorOpen.SetActive(false);
            if (_leftDoorOpen != null) _leftDoorOpen.SetActive(false);
        }

        void CacheCurrentSceneInteractiveObjects()
        {
            if (_interactiveObjects == null) return;

            var transforms = _interactiveObjects.GetComponentsInChildren<Transform>(true);
            _currentSceneInteractiveObjects = new GameObject[Mathf.Max(0, transforms.Length - 1)];
            for (int i = 1; i < transforms.Length; i++)
            {
                _currentSceneInteractiveObjects[i - 1] = transforms[i].gameObject;
            }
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
                _instance.ShowLockInteraction();
            }
        }

        void ShowLockInteraction()
        {
            if (_lockInteractionOpen || _doorUnlocked || _isOpen || _boardIsOpen)
            {
                return;
            }

            _lockInteractionOpen = true;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_inventoryRoot != null)
            {
                _inventoryRoot.gameObject.SetActive(true);
                _inventorySiblingIndex = _inventoryRoot.GetSiblingIndex();
                _inventoryRoot.SetAsLastSibling();
            }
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
            if (_inventoryRoot != null) _inventoryRoot.SetAsLastSibling();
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
            if (_lockInteractionRoutine != null)
            {
                StopCoroutine(_lockInteractionRoutine);
                _lockInteractionRoutine = null;
            }

            if (!usedKey && _keyInLockSlot)
            {
                ReturnKeyToInventory();
            }
            _lockInteractionOpen = false;
            _lockInteractionRoot.gameObject.SetActive(false);
            _lockBlurImage.texture = null;
            if (_inventoryRoot != null)
            {
                _inventoryRoot.SetSiblingIndex(Mathf.Min(_inventorySiblingIndex, _inventoryRoot.parent.childCount - 1));
            }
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
                _inventoryItems[slot].sprite = _lockItemImage.sprite;
                _inventoryItems[slot].gameObject.SetActive(true);
                _keyInventorySlot = slot;
            }
            _lockItemImage.gameObject.SetActive(false);
            _keyInLockSlot = false;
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

        internal bool CanDragInventoryItem(int index)
        {
            return _lockInteractionOpen && index >= 0 && index < _inventoryItems.Length &&
                   _inventoryItems[index].gameObject.activeSelf && !_keyInLockSlot;
        }

        internal RectTransform DragRoot
        {
            get { return _inventoryRoot; }
        }

        internal bool HandleInventoryDrop(Image draggedItem, int inventoryIndex)
        {
            if (!_lockInteractionOpen || _keyInLockSlot || draggedItem == null || draggedItem.sprite == null ||
                !draggedItem.sprite.name.StartsWith("Key") ||
                inventoryIndex < 0 || inventoryIndex >= _inventoryItems.Length ||
                draggedItem != _inventoryItems[inventoryIndex]) return false;

            _keyInventorySlot = inventoryIndex;
            _lockItemImage.sprite = draggedItem.sprite;
            _lockItemImage.gameObject.SetActive(true);
            _keyInLockSlot = true;
            var dragHandler = draggedItem.GetComponent<InventoryItemDragHandler>();
            if (dragHandler != null) dragHandler.MarkStagedForLock();
            return true;
        }

        internal bool HandleLockSlotDrop(Image draggedItem, int inventoryIndex)
        {
            return HandleInventoryDrop(draggedItem, inventoryIndex);
        }

        static void MoveBarrierToNewScreen(GameObject barrier, float x)
        {
            if (barrier == null) return;
            Vector3 position = barrier.transform.position;
            position.x = x;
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

            _nextBackgroundBarrier = new GameObject("NextBackgroundBarrier", typeof(BoxCollider2D));
            _nextBackgroundBarrier.transform.position = new Vector3(967.1f, 535f, 0f);
            var barrier = _nextBackgroundBarrier.GetComponent<BoxCollider2D>();
            barrier.size = new Vector2(0.5f, 1080f);
            barrier.isTrigger = true;
            _nextBackgroundBarrier.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        public static void PlayDoorTransition()
        {
            if (_instance != null && !_instance._transitionRunning)
            {
                _instance.StartCoroutine(_instance.DoorTransition());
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
            var rainClip = Resources.Load<AudioClip>("Sound/RainSound1");
            if (rainClip == null)
            {
                return;
            }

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

            var rainObject = new GameObject("FirstLocationRainAudio");
            _rainAudioSource = rainObject.AddComponent<AudioSource>();
            _rainAudioSource.clip = rainClip;
            _rainAudioSource.playOnAwake = false;
            _rainAudioSource.loop = true;
            _rainAudioSource.spatialBlend = 0f;
            _rainAudioSource.volume = GameSettings.SfxVolume;
            _rainAudioSource.Play();
        }

        void StopFirstLocationRain()
        {
            if (_rainAudioSource != null)
            {
                _rainAudioSource.Stop();
                Destroy(_rainAudioSource.gameObject);
                _rainAudioSource = null;
            }
        }

        IEnumerator DoorTransition()
        {
            _transitionRunning = true;
            if (_nextBackgroundBarrier != null) _nextBackgroundBarrier.SetActive(false);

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
            StopFirstLocationRain();
            if (_background != null) _background.SetActive(false);
            if (_rightDoorOpen != null) _rightDoorOpen.SetActive(false);
            if (_leftDoorOpen != null) _leftDoorOpen.SetActive(false);
            if (_interactiveObjects != null) _interactiveObjects.SetActive(false);
            if (_currentSceneInteractiveObjects != null)
            {
                for (int i = 0; i < _currentSceneInteractiveObjects.Length; i++)
                {
                    if (_currentSceneInteractiveObjects[i] != null)
                    {
                        _currentSceneInteractiveObjects[i].SetActive(false);
                    }
                }
            }
            MoveBarrierToNewScreen(_leftBarrier, 949.5f);
            MoveBarrierToNewScreen(_rightBarrier, 970.5f);
            if (_rightBarrier != null) _rightBarrier.SetActive(true);
            PlayerMovement2D.MoveToWorldPosition(new Vector2(952f, 535f));
            SetFlashlightActive(true);
            if (_nextBackgroundBarrier != null)
            {
                Destroy(_nextBackgroundBarrier);
                _nextBackgroundBarrier = null;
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
            _flashlightMaterial.SetFloat("_Radius", 0.3f);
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
            flashlightObject.transform.SetAsFirstSibling();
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

        void BuildBoard(Transform canvas)
        {
            _boardRoot = UIFactory.CreateRect("BoardOverlay", canvas);
            UIFactory.Stretch(_boardRoot);

            var blurObject = new GameObject("BlurredBackground", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(_boardRoot, false);
            UIFactory.Stretch((RectTransform)blurObject.transform);
            _boardBlurImage = blurObject.GetComponent<RawImage>();
            _boardBlurImage.raycastTarget = false;

            var dim = UIFactory.CreateImage(_boardRoot, "Dim", null, new Color(0f, 0f, 0f, 0.38f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var back = UIFactory.CreateButton(_boardRoot, "Back", string.Empty, 30f, UISprites.ButtonArt);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            StyleMainMenuButton(back);
            PlaceFromTopLeft(back.Root, 3f, 3f, 309f, 78f);
            back.Button.onClick.AddListener(CloseBoard);

            var boardArt = Resources.Load<Sprite>("UI/Board");
            var board = UIFactory.CreateImage(_boardRoot, "Board", boardArt, Color.white);
            PlaceFromTopLeft(board.rectTransform, 9f, 92f, 1584f, 973f);

            _cardNumbers = new TextMeshProUGUI[3];
            _trayCards = new Image[3];
            var cardArt = Resources.Load<Sprite>("UI/CardforBoard");
            float[] cardY = { 58f, 352f, 646f };
            for (int i = 0; i < _cardNumbers.Length; i++)
            {
                var card = UIFactory.CreateImage(_boardRoot, "ClueCard" + (i + 1), cardArt, Color.white);
                PlaceFromTopLeft(card.rectTransform, 1662f, cardY[i], 186f, 263f);
                card.raycastTarget = true;
                _trayCards[i] = card;
                var dragHandler = card.gameObject.AddComponent<BoardClueCardDragHandler>();
                dragHandler.Initialize(this, i);

                var number = UIFactory.CreateText(_boardRoot, "ClueNumber" + (i + 1), string.Empty,
                    30f, MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Bold,
                    MenuTheme.MainMenuButtonFont);
                PlaceFromTopLeft(number.rectTransform, 1662f, cardY[i] + 12f, 186f, 40f);
                _cardNumbers[i] = number;
            }

            var paginationArt = Resources.Load<Sprite>("UI/ConfirmMenuForDeleteSave");
            var leftPlate = UIFactory.CreateImage(_boardRoot, "PreviousCardsPlate", paginationArt, Color.white);
            PlaceFromTopLeft(leftPlate.rectTransform, 1610f, 953f, 131f, 84f);

            var rightPlate = UIFactory.CreateImage(_boardRoot, "NextCardsPlate", paginationArt, Color.white);
            PlaceFromTopLeft(rightPlate.rectTransform, 1780f, 953f, 131f, 84f);

            var left = UIFactory.CreateButton(_boardRoot, "PreviousCards", string.Empty, 24f, UISprites.SwitchLeftArt);
            UIFactory.Place(left.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1632f, -960f), new Vector2(63f, 71f));
            left.Label.gameObject.SetActive(false);
            left.Button.onClick.AddListener(() => ChangeBoardPage(-1));

            var right = UIFactory.CreateButton(_boardRoot, "NextCards", string.Empty, 24f, UISprites.SwitchRightArt);
            UIFactory.Place(right.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1812f, -960f), new Vector2(63f, 71f));
            right.Label.gameObject.SetActive(false);
            right.Button.onClick.AddListener(() => ChangeBoardPage(1));

            _boardCardArt = cardArt;
            var workAreaObject = new GameObject("BoardWorkArea", typeof(RectTransform), typeof(Image));
            workAreaObject.transform.SetParent(_boardRoot, false);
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

            UpdateBoardPage();
            _boardRoot.gameObject.SetActive(false);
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
                var previousOutline = _selectedBoardCard.GetComponent<Outline>();
                if (previousOutline != null) previousOutline.enabled = false;
                DrawBoardThread(_selectedBoardCard, card);
            }

            _selectedBoardCard = card;
            if (outline != null) outline.enabled = true;
        }

        public void SetTrayCardLabelVisible(int cardNumber, bool visible)
        {
            if (_cardNumbers == null || _cardNumbers.Length == 0)
            {
                return;
            }

            int slotIndex = (cardNumber - 1) % _cardNumbers.Length;
            if (slotIndex >= 0 && slotIndex < _cardNumbers.Length)
            {
                _cardNumbers[slotIndex].gameObject.SetActive(visible);
            }
        }

        public void SetTrayCardVisible(int cardNumber, bool visible)
        {
            if (_trayCards == null || _cardNumbers == null)
            {
                return;
            }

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
            _boardPage = (cardNumber - 1) / _cardNumbers.Length;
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
            if (_cardNumbers == null || _trayCards == null)
            {
                return;
            }

            for (int i = 0; i < _cardNumbers.Length; i++)
            {
                int cardNumber = _boardPage * _cardNumbers.Length + i + 1;
                bool cardIsOnBoard = _placedBoardCardNumbers.Contains(cardNumber);
                _cardNumbers[i].text = cardNumber.ToString();
                _trayCards[i].enabled = !cardIsOnBoard;
                _trayCards[i].gameObject.SetActive(!cardIsOnBoard);
                _cardNumbers[i].gameObject.SetActive(!cardIsOnBoard);
                var dragHandler = _trayCards[i].GetComponent<BoardClueCardDragHandler>();
                if (dragHandler != null)
                {
                    dragHandler.SetCardNumber(cardNumber);
                }
            }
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

        void ChangeBoardPage(int direction)
        {
            _boardPage = Mathf.Max(0, _boardPage + direction);
            UpdateBoardPage();
        }

        void OpenBoard()
        {
            if (_isOpen || _boardIsOpen || IsIntroductionVisible())
            {
                return;
            }

            _boardIsOpen = true;
            _boardIsOpening = true;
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
            _boardRoot.gameObject.SetActive(true);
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
            _boardRoot.gameObject.SetActive(false);
            _boardIsOpen = false;
            _boardIsOpening = false;
            Time.timeScale = _previousTimeScale;
            if (_blurTexture != null)
            {
                Destroy(_blurTexture);
                _blurTexture = null;
            }
            _boardBlurImage.texture = null;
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
        RectTransform _cardRect;
        RectTransform _dragRect;
        Image _cardImage;
        Transform _originalParent;
        bool _dragging;
        bool _wasPlaced;

        public void Initialize(PauseMenuController controller, int cardNumber)
        {
            _controller = controller;
            _cardNumber = cardNumber + 1;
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
            if (_controller == null || eventData.button != PointerEventData.InputButton.Left ||
                _controller.BoardWorkArea == null)
            {
                return;
            }

            _dragging = true;
            _originalParent = _cardRect.parent;
            _wasPlaced = _originalParent == _controller.BoardPlacedCardsRoot;
            if (_wasPlaced)
            {
                _dragRect = _cardRect;
                _dragRect.SetParent(_controller.BoardPlacedCardsRoot, true);
                _dragRect.anchorMin = new Vector2(0.5f, 0.5f);
                _dragRect.anchorMax = new Vector2(0.5f, 0.5f);
                _dragRect.pivot = new Vector2(0.5f, 0.5f);
                _dragRect.sizeDelta = new Vector2(186f, 263f);
                _dragRect.SetAsLastSibling();
            }
            else
            {
                _cardImage.enabled = false;
                _controller.SetTrayCardLabelVisible(_cardNumber, false);
                var preview = UIFactory.CreateImage(_controller.BoardPlacedCardsRoot, "DraggedClueCard",
                    _cardImage.sprite, Color.white);
                preview.raycastTarget = false;
                _dragRect = preview.rectTransform;
                UIFactory.Place(_dragRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(186f, 263f));
                var label = UIFactory.CreateText(_dragRect, "ClueNumber", _cardNumber.ToString(),
                    30f, MenuTheme.MainMenuButtonText, TextAlignmentOptions.Center, FontStyles.Bold,
                    MenuTheme.MainMenuButtonFont);
                UIFactory.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -12f), new Vector2(186f, 40f));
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
                if (!_wasPlaced)
                {
                    _controller.SetTrayCardVisible(_cardNumber, false);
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
                        .Initialize(_controller, _cardNumber - 1);
                    _dragRect.name = "PlacedClueCard" + _cardNumber;
                }
            }
            else if (_wasPlaced)
            {
                _controller.ReturnPlacedCard(_dragRect, _cardNumber);
            }
            else
            {
                _cardImage.enabled = true;
                _controller.SetTrayCardLabelVisible(_cardNumber, true);
                Destroy(_dragRect.gameObject);
            }

            _dragging = false;
            _dragRect = null;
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
