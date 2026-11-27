# QuestMenu — главное меню для 2D-квеста (Unity + uGUI + TextMeshPro)

## Как открыть

1. Установите **Unity 6.3 (6000.3.x)** через Unity Hub.
2. В Unity Hub: **Add project from disk** → выберите папку `QuestMenu`.
3. Откройте проект. При первом запуске скрипт `Assets/Editor/ProjectSetup.cs`
   автоматически создаст только `Assets/Scenes/MainMenu.unity`. Сцену
   `Assets/Scenes/Game.unity` настраивайте вручную: скрипт её не создаёт и не изменяет.
   Существующие `MainMenu` и `Game` добавляются в **Build Settings**.
4. Настройте сцену `Game` вручную, затем откройте `MainMenu` и нажмите **Play**.

Если `MainMenu` не появилась: меню **Tools → QuestMenu → Пересобрать сцены меню**.

> Проект рассчитан на Unity 6. Если ставите Unity 2022.3, в `Packages/manifest.json`
> замените `"com.unity.ugui": "2.0.0"` на `"com.unity.ugui": "1.0.0"`.

## Как собрать игру без редактора

1. Откройте `File → Build Profiles` (в некоторых версиях — `File → Build Settings`).
2. Выберите платформу **Windows** и нажмите **Build** (или **Build And Run**, чтобы сразу запустить).
3. Укажите пустую папку, например `Builds/Windows`, и дождитесь окончания сборки.

В папке появятся `QuestMenu.exe`, папка `QuestMenu_Data`, `UnityPlayer.dll` и другие файлы.
Запускать нужно `.exe`, но переносить или отправлять кому-то — **всю папку целиком**:
без соседних файлов игра не запустится.










