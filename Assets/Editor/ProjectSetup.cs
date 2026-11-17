#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuestMenu.EditorTools
{
    /// <summary>
    /// При первом открытии проекта создаёт сцены MainMenu/Game,
    /// прописывает их в Build Settings и проверяет ресурсы TextMeshPro.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/Scenes/MainMenu.unity";
        public const string GameScenePath = "Assets/Scenes/Game.unity";

        // Версия в ключе позволяет повторить автонастройку после обновления скрипта.
        const string SessionKey = "QuestMenu.SetupChecked.v2";

        static ProjectSetup()
        {
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }
            SessionState.SetBool(SessionKey, true);

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            try
            {
                EnsureFolder();
                ImportTmpEssentialsIfNeeded();

                bool createdMain = CreateSceneIfMissing(MainScenePath, BuildMenuScene);
                bool createdGame = CreateSceneIfMissing(GameScenePath, BuildGameScene);

                if (File.Exists(MainScenePath) && File.Exists(GameScenePath))
                {
                    EnsureBuildSettings();
                }

                if (createdMain || createdGame)
                {
                    Debug.Log("[QuestMenu] Сцены готовы: Assets/Scenes/MainMenu.unity и Assets/Scenes/Game.unity.");
                    OpenMainSceneIfPossible();
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[QuestMenu] Не удалось подготовить сцены автоматически: " + exception.Message +
                               "\nЗапустите Tools > QuestMenu > Пересобрать сцены меню.");
            }
        }

        [MenuItem("Tools/QuestMenu/Пересобрать сцены меню")]
        static void RebuildScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            try
            {
                EnsureFolder();
                ImportTmpEssentialsIfNeeded();
                CreateSceneIfMissing(MainScenePath, BuildMenuScene);
                CreateSceneIfMissing(GameScenePath, BuildGameScene);
                EnsureBuildSettings();
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                Debug.Log("[QuestMenu] Сцены пересобраны, открыта MainMenu.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[QuestMenu] Не удалось пересобрать сцены: " + exception);
            }
        }

        /// <summary>Точка входа для Unity в batchmode (-executeMethod).</summary>
        public static void RebuildScenesBatch()
        {
            EnsureFolder();
            ImportTmpEssentialsIfNeeded();
            CreateSceneIfMissing(MainScenePath, BuildMenuScene);
            CreateSceneIfMissing(GameScenePath, BuildGameScene);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[QuestMenu] Batch setup complete: " + MainScenePath + ", " + GameScenePath);
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
        }

        static void ImportTmpEssentialsIfNeeded()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                return;
            }

            if (EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources"))
            {
                AssetDatabase.Refresh();
                Debug.Log("[QuestMenu] Импортированы TMP Essential Resources.");
                return;
            }

            Debug.LogWarning("[QuestMenu] Не найдены TMP Essential Resources. Если текст не отображается, " +
                             "выполните Window > TextMeshPro > Import TMP Essential Resources.");
        }

        static bool CreateSceneIfMissing(string path, Action<Scene> build)
        {
            if (File.Exists(path))
            {
                return false;
            }

            var previousScene = SceneManager.GetActiveScene();

            // Несохранённую пустую сцену нельзя дополнить аддитивно — заменяем её.
            // Сохранённые сцены не трогаем: новую создаём аддитивно и закрываем после сохранения.
            bool replaceUntitled = string.IsNullOrEmpty(previousScene.path);

            var scene = replaceUntitled
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            EditorSceneManager.SetActiveScene(scene);

            try
            {
                build(scene);
                EditorSceneManager.SaveScene(scene, path);
            }
            finally
            {
                if (!replaceUntitled)
                {
                    if (scene.IsValid() && scene.isLoaded)
                    {
                        EditorSceneManager.CloseScene(scene, true);
                    }
                    if (previousScene.IsValid())
                    {
                        EditorSceneManager.SetActiveScene(previousScene);
                    }
                }
            }

            AssetDatabase.Refresh();
            return true;
        }

        static void BuildMenuScene(Scene scene)
        {
            CreateCamera(new Color(0.059f, 0.075f, 0.133f, 1f));

            var bootstrap = new GameObject("MenuBootstrap");
            bootstrap.AddComponent<MenuBootstrap>();
        }

        static void BuildGameScene(Scene scene)
        {
            CreateCamera(new Color(0.059f, 0.075f, 0.133f, 1f));
        }

        static void CreateCamera(Color background)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.orthographic = true;
        }

        static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool hasMain = false;
            bool hasGame = false;

            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == MainScenePath)
                {
                    hasMain = true;
                }
                else if (scenes[i].path == GameScenePath)
                {
                    hasGame = true;
                }
            }

            if (hasMain && hasGame)
            {
                return;
            }

            if (!hasMain)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            }
            if (!hasGame)
            {
                scenes.Add(new EditorBuildSettingsScene(GameScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void OpenMainSceneIfPossible()
        {
            var active = SceneManager.GetActiveScene();
            if (active.path == MainScenePath)
            {
                return;
            }

            if (active.isDirty)
            {
                Debug.Log("[QuestMenu] Сцена MainMenu создана. Откройте её вручную: " + MainScenePath);
                return;
            }

            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }
    }
}
#endif
