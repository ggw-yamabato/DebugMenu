using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    // Slider はつまみの位置を扱う。表示・入力・通知には確定した T の値を使う。
    internal abstract class SliderValue
    {
        internal Slider Slider { get; private protected set; }
        internal abstract string Text { get; }
        internal abstract float FloatValue { get; set; }
        internal abstract bool TryParse(string text, out Action commit);
        internal abstract void Bind(VisualElement root, UnityEngine.UIElements.Label label);
    }

    internal abstract class SliderValue<T> : SliderValue where T : struct, IComparable<T>
    {
        private readonly T _min;
        private readonly T _max;
        private Func<T, T> _validator;
        private T _current;
        private VisualElement _root;
        private UnityEngine.UIElements.Label _label;

        protected SliderValue(T min, T max)
        {
            _min = min;
            _max = max;
        }

        internal static SliderValue<T> Create(T min, T max, T initial, Func<T, T> validator)
        {
            SliderValue model;
            if (min is int intMin && max is int intMax)
                model = new IntegerSliderValue<int>(intMin, intMax, v => v, v => (int)v);
            else if (min is long longMin && max is long longMax)
                model = new IntegerSliderValue<long>(longMin, longMax, v => v, v => (long)v);
            else if (min is float floatMin && max is float floatMax)
                model = new FloatSliderValue(floatMin, floatMax);
            else
                throw new NotSupportedException("Value<T> supports int, long and float.");

            var typed = (SliderValue<T>)model;
            typed._validator = validator;
            typed.Current = initial;
            return typed;
        }

        internal override string Text => _current.ToString();
        protected abstract float Position(T value);
        protected abstract T FromPosition(float position);

        internal T Current
        {
            get => _current;
            set
            {
                var next = _validator == null ? value : _validator(value);
                if (next.CompareTo(_min) < 0) next = _min;
                if (next.CompareTo(_max) > 0) next = _max;

                var previous = _current;
                _current = next;
                Slider.SetValueWithoutNotify(Position(next));
                if (_label == null || next.CompareTo(previous) == 0) return;
                _label.text = Text;
                using var change = ChangeEvent<T>.GetPooled(previous, next);
                change.target = _root;
                _root.SendEvent(change);
            }
        }

        internal override void Bind(VisualElement root, UnityEngine.UIElements.Label label)
        {
            _root = root;
            _label = label;
            Slider.RegisterValueChangedCallback(evt =>
            {
                evt.StopPropagation();
                Current = FromPosition(evt.newValue);
            });
        }
    }

    internal sealed class FloatSliderValue : SliderValue<float>
    {
        internal FloatSliderValue(float min, float max) : base(min, max) => Slider = new Slider(min, max);
        internal override float FloatValue { get => Current; set => Current = value; }
        protected override float Position(float value) => value;
        protected override float FromPosition(float position) => position;

        internal override bool TryParse(string text, out Action commit)
        {
            commit = null;
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
                || float.IsNaN(value) || float.IsInfinity(value)) return false;
            commit = () => Current = value;
            return true;
        }
    }

    internal sealed class IntegerSliderValue<T> : SliderValue<T> where T : struct, IComparable<T>
    {
        private readonly Func<T, decimal> _toNumber;
        private readonly Func<decimal, T> _toInteger;
        private readonly decimal _min;
        private readonly decimal _max;
        private readonly bool _normalized;

        internal IntegerSliderValue(T min, T max, Func<T, decimal> toNumber, Func<decimal, T> toInteger)
            : base(min, max)
        {
            _toNumber = toNumber;
            _toInteger = toInteger;
            _min = toNumber(min);
            _max = toNumber(max);

            // 2^24 を超えると隣り合う整数が同じ float になる。大きな範囲では位置だけを正規化する。
            const int exactLimit = 1 << 24;
            _normalized = _min < -exactLimit || _max > exactLimit;
            Slider = _normalized ? new Slider(0, 1) : new Slider((float)_min, (float)_max);
            Slider.RegisterCallback<NavigationMoveEvent>(Step, TrickleDown.TrickleDown);
        }

        private T RoundAndClamp(decimal value) =>
            _toInteger(Math.Min(_max, Math.Max(_min, decimal.Round(value))));

        protected override float Position(T value)
        {
            var number = _toNumber(value);
            if (!_normalized) return (float)number;
            return _min == _max ? 0f : (float)((number - _min) / (_max - _min));
        }

        protected override T FromPosition(float position)
        {
            var p = (decimal)(double)position;
            return RoundAndClamp(_normalized ? _min + p * (_max - _min) : p);
        }

        private void Step(NavigationMoveEvent evt)
        {
            if (evt.direction != NavigationMoveEvent.Direction.Left &&
                evt.direction != NavigationMoveEvent.Direction.Right) return;
            Slider.focusController.IgnoreEvent(evt);
            evt.StopPropagation();
            // 加算前に decimal に変換するので long の両端でもオーバーフローしない。
            Current = RoundAndClamp(_toNumber(Current) + (evt.direction == NavigationMoveEvent.Direction.Right ? 1m : -1m));
        }

        internal override bool TryParse(string text, out Action commit)
        {
            commit = null;
            if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)) return false;
            commit = () => Current = RoundAndClamp(number);
            return true;
        }

        // 従来の Value.CurrentValue からの読み書き用。
        internal override float FloatValue
        {
            get => (float)_toNumber(Current);
            set
            {
                if (float.IsNaN(value)) return;
                double number = Math.Min((double)_max, Math.Max((double)_min, value));
                Current = RoundAndClamp((decimal)number);
            }
        }
    }
}
