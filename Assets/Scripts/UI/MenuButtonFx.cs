using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Плавная подсветка кнопки при наведении, выборе и нажатии.</summary>
    public sealed class MenuButtonFx : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        MenuButton _owner;
        bool _hovered;
        bool _pressed;
        bool _selected;
        Vector3 _targetScale = Vector3.one;

        public void Init(MenuButton owner)
        {
            _owner = owner;
        }

        void OnEnable()
        {
            _hovered = false;
            _pressed = false;
            _selected = false;
            _targetScale = Vector3.one;
            transform.localScale = Vector3.one;
            if (_owner != null && _owner.Background != null)
            {
                _owner.Background.color = _owner.NormalColor;
            }
        }

        void Update()
        {
            if (_owner == null || _owner.Background == null)
            {
                return;
            }

            Color target = _pressed ? _owner.PressedColor : ((_hovered || _selected) ? _owner.HoverColor : _owner.NormalColor);
            float speed = Time.unscaledDeltaTime * 16f;
            _owner.Background.color = Color.Lerp(_owner.Background.color, target, speed);

            Vector3 scale = _pressed ? new Vector3(0.985f, 0.985f, 1f) : _targetScale;
            transform.localScale = Vector3.Lerp(transform.localScale, scale, speed);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _targetScale = new Vector3(1.02f, 1.02f, 1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            _targetScale = Vector3.one;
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
