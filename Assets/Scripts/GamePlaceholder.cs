using QuestMenu.Services;
using QuestMenu.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuestMenu
{
    /// <summary>Заглушка игровой сцены: показывает слот и кнопку возврата в меню.</summary>
    public sealed class GamePlaceholder : MonoBehaviour
    {
        const string MenuSceneName = "MainMenu";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoInstall()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Game")
            {
                return;
            }

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<GamePlaceholder>(true) != null)
                {
                    return;
                }
            }

            new GameObject("GamePlaceholder").AddComponent<GamePlaceholder>();
        }

        void Start()
        {
            MenuAudio.EnsureAudioListener();
            GameSettings.Load();
            GameSettings.ApplyAudio();

            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var canvasObject = new GameObject("PlaceholderCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = UIFactory.CreateImage(canvasObject.transform, "Background",
                UISprites.CreateVerticalGradient("UI_Background", MenuTheme.BackgroundTop, MenuTheme.BackgroundBottom),
                Color.white);
            UIFactory.Stretch(background.rectTransform);

            var title = UIFactory.CreateText(canvasObject.transform, "Title", string.Empty, 64f,
                MenuTheme.TextPrimary, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            LocalizedText.Bind(title, LanguageLines.PlaceholderTitle);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 170f), new Vector2(1400f, 100f));

            var slot = UIFactory.CreateText(canvasObject.transform, "Slot",
                Localization.Get(LanguageLines.ActiveSlot, SaveSlots.ActiveSlot, SaveSlots.GetTitle(SaveSlots.ActiveSlot)),
                28f, MenuTheme.TextMuted, TMPro.TextAlignmentOptions.Center);
            UIFactory.Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 70f), new Vector2(1200f, 50f));

            var note = UIFactory.CreateText(canvasObject.transform, "Note", string.Empty,
                24f, MenuTheme.TextMuted, TMPro.TextAlignmentOptions.Center);
            LocalizedText.Bind(note, LanguageLines.PlaceholderNote);
            UIFactory.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 10f), new Vector2(1200f, 50f));

            var back = UIFactory.CreateButton(canvasObject.transform, "Back", string.Empty, 30f);
            LocalizedText.Bind(back.Label, LanguageLines.BackToMenu);
            UIFactory.Place(back.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -90f), new Vector2(340f, 74f));
            back.Button.onClick.AddListener(ReturnToMenu);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(back.Button.gameObject);
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReturnToMenu();
            }
        }

        static void ReturnToMenu()
        {
            SceneManager.LoadScene(MenuSceneName);
        }
    }
}
