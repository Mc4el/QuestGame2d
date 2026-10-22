using System.Collections;
using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>Короткое всплывающее сообщение внизу экрана.</summary>
    public sealed class Toast : MonoBehaviour
    {
        public static void Show(RectTransform parent, string message, float duration = 2f)
        {
            if (parent == null)
            {
                Debug.Log("[QuestMenu] " + message);
                return;
            }

            var root = UIFactory.CreateRect("Toast", parent);
            UIFactory.Place(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(900f, 64f));

            var background = UIFactory.CreateImage(root, "Background", UISprites.Rounded, MenuTheme.Panel, true);
            UIFactory.Stretch(background.rectTransform);

            var label = UIFactory.CreateText(root, "Label", message, 24f, MenuTheme.TextPrimary);
            UIFactory.Stretch(label.rectTransform, 24f, 4f, 24f, 4f);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var toast = root.gameObject.AddComponent<Toast>();
            toast.StartCoroutine(toast.Run(group, duration));
        }

        IEnumerator Run(CanvasGroup group, float duration)
        {
            const float fade = 0.18f;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / fade);
                yield return null;
            }

            group.alpha = 1f;
            yield return new WaitForSecondsRealtime(duration);

            t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / fade);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
