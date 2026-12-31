using System;
using UnityEngine;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu
{
    /// <summary>0～1 の RGBA 値を保持し、色の確定時だけ変更を通知する。</summary>
    public sealed class ColorPicker : DebugMenuPartsBase
    {
        private readonly ColorPickerView _view;
        private Color _value;
        public override IDebugMenuPartsView View => _view;
        public event Action<Color> OnValueChanged;

        public Color Value
        {
            get => _value;
            set
            {
                var next = Clamp(value);
                if (_value.Equals(next)) return;
                _value = next;
                _view.Refresh();
                OnValueChanged?.Invoke(next);
            }
        }

        public ColorPicker(string label, Color initialValue, Action<Color> onValueChanged = null)
        {
            _value = Clamp(initialValue);
            _view = new ColorPickerView(label, this);
            OnValueChanged += onValueChanged;
        }

        private static Color Clamp(Color color) => new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g),
            Mathf.Clamp01(color.b), Mathf.Clamp01(color.a));

        internal static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);
    }

    internal sealed class ColorPickerView : DebugMenuPartsViewBase
    {
        public override VisualElement RootVisualElement { get; } = new VisualElement();
        private readonly ColorPicker _picker;
        private readonly ButtonView _button;
        private readonly VisualElement _swatch;

        internal ColorPickerView(string label, ColorPicker picker)
        {
            _picker = picker;
            RootVisualElement.name = label;
            RootVisualElement.AddToClassList("color-picker");
            var heading = new UILabel(label) { enableRichText = false };
            heading.AddToClassList("color-caption");
            RootVisualElement.Add(heading);

            _button = new ButtonView(ColorPicker.Hex(picker.Value)) { Name = "ColorTrigger" };
            var trigger = _button.RootVisualElement;
            trigger.AddToClassList("color-trigger");
            _swatch = ColorGradients.Swatch(() => picker.Value);
            trigger.Insert(0, _swatch);
            _button.OnClicked += () =>
            {
                if (!DebugMenuSystem.IsOpen || DebugMenuSystem.IsPopupOpen || trigger.panel == null) return;
                var editor = new ColorPickerEditor(picker.Value);
                editor.Open(label, trigger, color => picker.Value = color);
            };
            RootVisualElement.Add(trigger);
        }

        internal void Refresh()
        {
            _button.Text = ColorPicker.Hex(_picker.Value);
            _swatch.MarkDirtyRepaint();
        }
    }
}
