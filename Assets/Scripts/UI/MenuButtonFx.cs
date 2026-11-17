using UnityEngine;
using UnityEngine.EventSystems;

namespace QuestMenu.UI
{
    /// <summary>Плавное увеличение кнопки при наведении, выборе и нажатии (цвет не меняется).</summary>
    public sealed class MenuButtonFx : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        bool _hovered;
        bool _pressed;
        bool _selected;

        void OnEnable()
        {
            _hovered = false;
            _pressed = false;
            _selected = false;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float scale = _pressed ? 0.985f : ((_hovered || _selected) ? 1.02f : 1f);
            float speed = Time.unscaledDeltaTime * 16f;
            transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(scale, scale, 1f), speed);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
        }
    }
}
