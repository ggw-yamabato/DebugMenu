using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu
{
    /// <summary>OK が押されるまで元の項目には書き込まない。</summary>
    internal sealed class ColorPickerEditor : ScrollView
    {
        private readonly TextField _hex = new();
        private readonly UILabel _error = new("Use #RRGGBB or #RRGGBBAA");
        private readonly VisualElement _preview;
        private readonly VisualElement _plane = new();
        private readonly VisualElement _cursor = new() { pickingMode = PickingMode.Ignore };
        private readonly Slider _hue, _saturation, _brightness, _alpha;
        private Color _draft;
        private int _pointer = -1;
        private bool _valid = true;

        internal ColorPickerEditor(Color initial) : base(ScrollViewMode.Vertical)
        {
            _draft = initial;
            AddToClassList("popup-scroll");
            var row = new VisualElement();
            row.AddToClassList("color-code-row");
            var original = ColorGradients.Swatch(() => initial);
            original.name = "Original";
            row.Add(original);
            _preview = ColorGradients.Swatch(() => _draft);
            _preview.name = "Preview";
            row.Add(_preview);
            _hex.AddToClassList("color-hex");
            _hex.AddToClassList("menu-control");
            row.Add(_hex);
            Add(row);
            _error.AddToClassList("color-error");
            Add(_error);

            _plane.AddToClassList("color-plane");
            _plane.generateVisualContent += ctx => ColorGradients.Plane(ctx, _plane.contentRect, _hue.value);
            _cursor.AddToClassList("color-cursor");
            _cursor.Add(new VisualElement { pickingMode = PickingMode.Ignore });
            _plane.Add(_cursor);
            Add(_plane);
            RegisterPlaneEvents();

            _hue = AddChannel("Hue", "H", t => Color.HSVToRGB(t, 1, 1));
            _saturation = AddChannel("Saturation", "S", t => Color.HSVToRGB(_hue.value, t, _brightness.value));
            _brightness = AddChannel("Brightness", "V", t => Color.HSVToRGB(_hue.value, _saturation.value, t));
            _alpha = AddChannel("Alpha", "A", null);
            SetFromColor(initial);
            _hex.SetValueWithoutNotify(ColorPicker.Hex(initial));
            _hex.RegisterValueChangedCallback(evt => ReadHex(evt.newValue));
        }

        internal void Open(string label, VisualElement anchor, Action<Color> commit)
        {
            var popup = new MenuPopup(label, this, () => commit(_draft), cancelText: "Cancel",
                anchor: anchor, initialFocus: _hue, validate: Validate);
            popup.Card.AddToClassList("color-popup");
            var controls = new List<VisualElement>();
            popup.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                if (evt.direction == NavigationMoveEvent.Direction.Up ||
                    evt.direction == NavigationMoveEvent.Direction.Down)
                    MenuNavigation.MoveInScope(popup, evt, controls);
            }, TrickleDown.TrickleDown);
            _hex.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                evt.StopPropagation();
                popup.Confirm();
            }, TrickleDown.TrickleDown);
            _hex.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                evt.StopPropagation();
                popup.Confirm();
            }, TrickleDown.TrickleDown);
            DebugMenuSystem.ShowPopup(popup);
        }

        private Slider AddChannel(string name, string caption, Func<float, Color> gradient)
        {
            var row = new VisualElement();
            row.AddToClassList("color-channel");
            row.Add(new UILabel(caption));
            var slider = new Slider(0, 1) { name = name };
            slider.AddToClassList("menu-control");
            slider.AddToClassList("color-slider");
            var track = slider.Q(className: Slider.trackerUssClassName);
            track.generateVisualContent += ctx =>
            {
                if (gradient == null) ColorGradients.Checker(ctx, track.contentRect, _draft, true);
                else ColorGradients.Ramp(ctx, track.contentRect, gradient, slider == _hue ? 6 : 1);
            };
            slider.RegisterValueChangedCallback(_ => SetFromSliders(slider == _alpha));
            row.Add(slider);
            var number = new UILabel();
            number.AddToClassList("color-number");
            row.Add(number);
            Add(row);
            return slider;
        }

        private void SetFromColor(Color color)
        {
            _draft = color;
            Color.RGBToHSV(color, out float h, out float s, out float v);
            // 無彩色では直前の色相を保持し、彩度を戻したときに赤へ飛ばないようにする。
            if (s > 0) _hue.SetValueWithoutNotify(h);
            _saturation.SetValueWithoutNotify(s);
            _brightness.SetValueWithoutNotify(v);
            _alpha.SetValueWithoutNotify(color.a);
            Refresh();
        }

        private void SetFromSliders(bool alphaOnly)
        {
            if (!alphaOnly) _draft = Color.HSVToRGB(_hue.value, _saturation.value, _brightness.value);
            _draft.a = _alpha.value;
            _hex.SetValueWithoutNotify(ColorPicker.Hex(_draft));
            Refresh();
        }

        private void Refresh()
        {
            _valid = true;
            _error.style.display = DisplayStyle.None;
            _cursor.style.left = Length.Percent(_saturation.value * 100);
            _cursor.style.top = Length.Percent((1 - _brightness.value) * 100);
            _plane.MarkDirtyRepaint();
            _preview.MarkDirtyRepaint();
            UpdateChannel(_hue, 360, "°");
            UpdateChannel(_saturation, 100, "%");
            UpdateChannel(_brightness, 100, "%");
            UpdateChannel(_alpha, 100, "%");
        }

        private static void UpdateChannel(Slider slider, int scale, string suffix)
        {
            slider.parent.Q<UILabel>(className: "color-number").text = Mathf.RoundToInt(slider.value * scale) + suffix;
            slider.Q(className: Slider.trackerUssClassName).MarkDirtyRepaint();
        }

        private void ReadHex(string text)
        {
            string code = (text ?? "").Trim();
            if (!code.StartsWith("#")) code = "#" + code;
            if ((code.Length != 7 && code.Length != 9) || !ColorUtility.TryParseHtmlString(code, out var color))
            {
                _valid = false;
                _error.style.display = DisplayStyle.Flex;
                return;
            }
            if (code.Length == 7) color.a = _draft.a;
            SetFromColor(color);
        }

        private bool Validate()
        {
            if (_valid) return true;
            _hex.Focus();
            _hex.SelectAll();
            ScrollTo(_hex);
            return false;
        }

        private void RegisterPlaneEvents()
        {
            _plane.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (!evt.isPrimary || evt.button != 0 || _pointer != -1) return;
                evt.StopPropagation();
                _pointer = evt.pointerId;
                _plane.CapturePointer(_pointer);
                Pick(evt.localPosition);
            });
            _plane.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (evt.pointerId != _pointer) return;
                evt.StopPropagation();
                Pick(evt.localPosition);
            });
            _plane.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.pointerId != _pointer) return;
                evt.StopPropagation();
                Pick(evt.localPosition);
                _plane.ReleasePointer(_pointer);
                _pointer = -1;
            });
            _plane.RegisterCallback<PointerCancelEvent>(evt =>
            {
                if (evt.pointerId != _pointer) return;
                _plane.ReleasePointer(_pointer);
                _pointer = -1;
            });
            _plane.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.pointerId == _pointer) _pointer = -1;
            });
        }

        private void Pick(Vector2 position)
        {
            var rect = _plane.contentRect;
            if (rect.width <= 0 || rect.height <= 0) return;
            _saturation.SetValueWithoutNotify(Mathf.Clamp01((position.x - rect.x) / rect.width));
            _brightness.SetValueWithoutNotify(1 - Mathf.Clamp01((position.y - rect.y) / rect.height));
            SetFromSliders(false);
        }
    }
}
