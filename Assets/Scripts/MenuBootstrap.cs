using QuestMenu.Services;
using QuestMenu.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuestMenu
{
    /// <summary>
    /// Точка входа меню: собирает Canvas и все экраны кодом.
    /// Компонент лежит на сцене MainMenu; если его нет — создаётся автоматически.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class MenuBootstrap : MonoBehaviour
    {
        public const string MenuSceneName = "MainMenu";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoInstall()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != MenuSceneName)
            {
                return;
            }

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<MenuBootstrap>(true) != null)
                {
                    return;
                }
            }

            new GameObject("MenuBootstrap").AddComponent<MenuBootstrap>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;

            GameSettings.Load();
            GameSettings.ApplyAudio();
            GameSettings.ApplySavedResolution();

            try
            {
                Build();
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[QuestMenu] Не удалось построить меню: " + exception);
            }
        }

        void Build()
        {
            EnsureEventSystem();

            var canvasObject = new GameObject("QuestMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.SetActive(false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var background = UIFactory.CreateImage(canvasObject.transform, "Background",
                UISprites.CreateVerticalGradient("UI_Background", MenuTheme.BackgroundTop, MenuTheme.BackgroundBottom),
                Color.white);
            UIFactory.Stretch(background.rectTransform);

            var pagesRoot = UIFactory.CreateRect("Pages", canvasObject.transform);
            UIFactory.Stretch(pagesRoot);

            var navigator = gameObject.AddComponent<MenuNavigator>();
            navigator.Register("main", new MainMenuPage(pagesRoot));
            navigator.Register("saves", new SaveSelectPage(pagesRoot));
            navigator.Register("settings", new SettingsPage(pagesRoot));

            canvasObject.SetActive(true);
            navigator.SetInitial("main");
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}
