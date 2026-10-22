using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace QuestMenu.UI
{
    /// <summary>Переключение экранов с плавным затемнением и историей «назад».</summary>
    public sealed class MenuNavigator : MonoBehaviour
    {
        const float FadeDuration = 0.16f;

        readonly Dictionary<string, MenuPage> _pages = new Dictionary<string, MenuPage>();
        readonly List<string> _history = new List<string>();

        MenuPage _current;
        string _currentId;
        Coroutine _routine;

        public string CurrentId
        {
            get { return _currentId; }
        }

        public void Register(string id, MenuPage page)
        {
            if (page == null)
            {
                return;
            }

            page.Nav = this;
            _pages[id] = page;
        }

        public void Show(string id, bool instant = false)
        {
            Switch(id, instant, true);
        }

        public void Back(bool instant = false)
        {
            if (_history.Count == 0)
            {
                return;
            }

            int last = _history.Count - 1;
            string id = _history[last];
            _history.RemoveAt(last);
            Switch(id, instant, false);
        }

        public void SetInitial(string id)
        {
            Switch(id, true, false);
        }

        void Switch(string id, bool instant, bool pushHistory)
        {
            MenuPage next;
            if (!_pages.TryGetValue(id, out next))
            {
                Debug.LogWarning("[QuestMenu] Экран не найден: " + id);
                return;
            }

            if (next == _current)
            {
                return;
            }

            MenuPage previous = _current;

            if (pushHistory && previous != null)
            {
                _history.Add(_currentId);
            }

            _current = next;
            _currentId = id;

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (instant)
            {
                ApplyState(previous, false, 0f);
                ApplyState(next, true, 1f);
                next.Show();
                SelectDefault(next);
                return;
            }

            _routine = StartCoroutine(Transition(previous, next));
        }

        IEnumerator Transition(MenuPage previous, MenuPage next)
        {
            if (previous != null)
            {
                previous.Hide();
                previous.Group.interactable = false;
                previous.Group.blocksRaycasts = false;
            }

            ApplyState(next, true, 0f);
            next.Show();
            SelectDefault(next);

            float t = 0f;
            while (t < FadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / FadeDuration);
                if (previous != null)
                {
                    previous.Group.alpha = 1f - k;
                }
                next.Group.alpha = k;
                yield return null;
            }

            ApplyState(previous, false, 0f);
            ApplyState(next, true, 1f);
            _routine = null;
        }

        static void ApplyState(MenuPage page, bool active, float alpha)
        {
            if (page == null)
            {
                return;
            }

            page.Root.gameObject.SetActive(active);
            page.Group.alpha = alpha;
            page.Group.interactable = active;
            page.Group.blocksRaycasts = active;
        }

        static void SelectDefault(MenuPage page)
        {
            if (page == null || page.DefaultSelectable == null)
            {
                return;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(page.DefaultSelectable.gameObject);
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && _current != null)
            {
                _current.OnEscape();
            }
        }
    }
}
