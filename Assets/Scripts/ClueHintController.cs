using System.Collections;
using QuestMenu.Services;
using QuestMenu.UI;
using TMPro;
using UnityEngine;

namespace QuestMenu
{
    /// <summary>Показывает контекстные подсказки в элементе Canvas/Clue.</summary>
    public sealed class ClueHintController : MonoBehaviour
    {
        const float DismissDelay = 4f;
        const float FadeDuration = 0.8f;

        static ClueHintController _instance;

        TextMeshProUGUI _text;
        CanvasGroup _canvasGroup;
        Coroutine _dismissRoutine;
        int _activeHintLine;
        float _hintShownAt;
        bool _movementHintDismissed;
        bool _deadEngineerInteracted;
        bool _spannerInteracted;
        bool _boardHintShown;

        public static ClueHintController AttachToSceneClue()
        {
            GameObject clue = GameObject.Find("Clue");
            if (clue == null)
            {
                Debug.LogWarning("Game/Canvas/Clue was not found; contextual hints are unavailable.");
                return null;
            }

            var controller = clue.GetComponent<ClueHintController>();
            if (controller == null)
            {
                controller = clue.AddComponent<ClueHintController>();
            }
            return controller;
        }

        void Awake()
        {
            _instance = this;
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            BuildText();
            Localization.LanguageChanged += RefreshText;
        }

        void OnDestroy()
        {
            Localization.LanguageChanged -= RefreshText;
            if (_instance == this) _instance = null;
        }

        void BuildText()
        {
            _text = UIFactory.CreateText(transform, "ClueText", string.Empty, 24f, Color.black,
                TextAlignmentOptions.Center, FontStyles.Normal, MenuFonts.Get("MainMenuButtons", null));
            UIFactory.Place(_text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(200f, 50f));
            _text.textWrappingMode = TextWrappingModes.PreserveWhitespace;
            _text.overflowMode = TextOverflowModes.Overflow;
            SetAlpha(0f);
        }

        public static void NotifyIntroductionDismissed()
        {
            if (_instance == null || _instance._movementHintDismissed) return;
            _instance.Show(LanguageLines.MovementHint);
        }


        public static void NotifyMovementInput()
        {
            if (_instance == null || _instance._activeHintLine != LanguageLines.MovementHint ||
                Time.unscaledTime <= _instance._hintShownAt) return;
            _instance._movementHintDismissed = true;
            _instance.BeginDismissal();
        }

        public static void NotifyDeadEngineerInteraction()
        {
            if (_instance == null) return;
            _instance._deadEngineerInteracted = true;
            _instance.TryShowBoardHint();
        }

        public static void NotifySpannerInteraction()
        {
            if (_instance == null) return;
            _instance._spannerInteracted = true;
            _instance.TryShowBoardHint();
        }

        public static void NotifyTabPressed()
        {
            if (_instance == null || _instance._activeHintLine != LanguageLines.BoardHint) return;
            _instance.BeginDismissal();
        }

        void TryShowBoardHint()
        {
            if (_boardHintShown || !_deadEngineerInteracted || !_spannerInteracted) return;
            _boardHintShown = true;
            Show(LanguageLines.BoardHint);
        }

        void Show(int line)
        {
            StopDismissal();
            _activeHintLine = line;
            _hintShownAt = Time.unscaledTime;
            RefreshText();
            SetAlpha(1f);
        }

        void RefreshText()
        {
            if (_text != null && _activeHintLine > 0)
            {
                _text.text = Localization.Get(_activeHintLine).Replace("\\n", "\n");
            }
        }

        void BeginDismissal()
        {
            StopDismissal();
            _dismissRoutine = StartCoroutine(DismissAfterDelay());
        }

        IEnumerator DismissAfterDelay()
        {
            yield return new WaitForSecondsRealtime(DismissDelay);
            float elapsed = 0f;
            while (elapsed < FadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(1f - Mathf.Clamp01(elapsed / FadeDuration));
                yield return null;
            }

            SetAlpha(0f);
            _activeHintLine = 0;
            _dismissRoutine = null;
        }

        void StopDismissal()
        {
            if (_dismissRoutine == null) return;
            StopCoroutine(_dismissRoutine);
            _dismissRoutine = null;
        }

        void SetAlpha(float alpha)
        {
            if (_canvasGroup != null) _canvasGroup.alpha = alpha;
        }
    }
}
