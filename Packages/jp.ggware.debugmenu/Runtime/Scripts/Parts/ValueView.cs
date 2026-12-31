using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class ValueView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement => _container;
        private readonly VisualElement _container;
        private readonly SliderValue _model;
        private readonly VisualElement _valueDisplay;
        private readonly UnityEngine.UIElements.Label _valueLabel;
        private readonly UnityEngine.UIElements.Label _label;

        public float Value
        {
            get => _model.FloatValue;
            set => _model.FloatValue = value;
        }

        public string LabelText
        {
            get => _label.text;
            set => SetFilterText(_label, value);
        }

        public ValueView(float min, float max, float initialValue, string labelText = "", Func<float, float> validateValue = null)
            : this(labelText, SliderValue<float>.Create(min, max, initialValue, validateValue)) { }

        internal ValueView(string labelText, SliderValue model)
        {
            _model = model;
            _container = new VisualElement();
            _container.AddToClassList("value-container");

            var labelContainer = new VisualElement();
            labelContainer.AddToClassList("value-label-container");

            _label = new UnityEngine.UIElements.Label(labelText);
            _label.AddToClassList("value-label");

            labelContainer.Add(_label);

            var inputContainer = new VisualElement();
            inputContainer.AddToClassList("value-input-container");

            var slider = model.Slider;
            slider.AddToClassList("menu-control");
            slider.AddToClassList("value-slider");
            if (model is not FloatSliderValue) inputContainer.AddToClassList("value-integer");

            // 数値の枠だけを小さくし、行の高さ全体でタップを受け付ける。
            _valueDisplay = new VisualElement { focusable = true };
            _valueDisplay.AddToClassList("menu-control");
            _valueDisplay.AddToClassList("value-display");
            _valueLabel = new UnityEngine.UIElements.Label(model.Text)
            {
                pickingMode = PickingMode.Ignore
            };
            _valueLabel.AddToClassList("value-text");
            _valueDisplay.Add(_valueLabel);
            _valueDisplay.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                evt.StopPropagation();
                ShowValueInputPopup();
            });
            _valueDisplay.AddManipulator(new Clickable(ShowValueInputPopup));

            model.Bind(_container, _valueLabel);
            inputContainer.Add(slider);
            inputContainer.Add(_valueDisplay);

            _container.Add(labelContainer);
            _container.Add(inputContainer);
        }

        private void ShowValueInputPopup()
        {
            if (!DebugMenuSystem.IsOpen || DebugMenuSystem.IsPopupOpen || _valueDisplay.panel == null) return;

            var body = new VisualElement();
            var field = new TextField { value = _model.Text };
            field.AddToClassList("value-input-popup-field");
            var error = new UnityEngine.UIElements.Label("Enter a valid number.");
            error.AddToClassList("value-input-error");
            error.style.display = DisplayStyle.None;
            field.RegisterValueChangedCallback(_ => error.style.display = DisplayStyle.None);
            body.Add(field);
            body.Add(error);

            Action commit = null;
            bool Validate()
            {
                if (_model.TryParse(field.value, out commit)) return true;
                error.style.display = DisplayStyle.Flex;
                field.Focus();
                field.SelectAll();
                return false;
            }

            // 丸めや範囲制限はスライダーと同じ変更処理を通す。
            var title = string.IsNullOrWhiteSpace(LabelText) ? "Value" : LabelText;
            var popup = new MenuPopup(title, body, () => commit(),
                cancelText: "Cancel", anchor: _valueDisplay, initialFocus: field, validate: Validate);
            popup.AddToClassList("value-input-overlay");
            popup.Card.AddToClassList("value-input-popup");
            // 高さが限られる画面では文字を縮めず、数値欄の上に収まるよう余白を減らす。
            popup.RegisterCallback<GeometryChangedEvent>(evt =>
                popup.Card.EnableInClassList("value-input-compact", evt.newRect.height <= 240));
            field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                evt.StopPropagation();
                popup.Confirm();
            }, TrickleDown.TrickleDown);
            // TextField 内部の TextElement が Submit を処理する前に確定する。
            field.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                evt.StopPropagation();
                popup.Confirm();
            }, TrickleDown.TrickleDown);
            if (DebugMenuSystem.ShowPopup(popup)) field.SelectAll();
        }
    }
}
