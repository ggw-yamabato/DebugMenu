using System;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>値と変更通知を int、long または float で扱うスライダー。</summary>
    public class Value<T> : DebugMenuPartsBase where T : struct, IComparable<T>
    {
        private readonly SliderValue<T> _model;
        public override IDebugMenuPartsView View { get; }
        public T CurrentValue
        {
            get => _model.Current;
            set => _model.Current = value;
        }

        public event Action<T> OnValueChanged;

        public Value(string labelText, T min, T max, T initialValue, Action<T> onValueChanged = null,
            Func<T, T> validator = null)
        {
            _model = SliderValue<T>.Create(min, max, initialValue, validator);
            View = new ValueView(labelText, _model);
            OnValueChanged += onValueChanged;
            View.RootVisualElement.RegisterCallback<ChangeEvent<T>>(evt => OnValueChanged?.Invoke(evt.newValue));
        }
    }

    /// <summary>従来の float プロパティを維持する。整数を正確に読み書きする場合は Value&lt;int&gt; を使う。</summary>
    public class Value : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View { get; }

        public float CurrentValue
        {
            get => ((ValueView)View).Value;
            set => ((ValueView)View).Value = value;
        }

        public event Action<float> OnValueChanged;

        public Value(string labelText, float min, float max, float initialValue, Action<float> onValueChanged = null,
            Func<float, float> validator = null)
        {
            OnValueChanged += onValueChanged;
            View = new Value<float>(labelText, min, max, initialValue, v => OnValueChanged?.Invoke(v), validator).View;
        }

        public Value(string labelText, int min, int max, int initialValue, Action<int> onValueChanged = null,
            Func<float, float> validator = null)
        {
            // 旧 API の validator だけは float を受け取るため、補正なしなら元の整数を保つ。
            int Validate(int value)
            {
                float result = validator(value);
                if (result == value) return value;
                return (int)Math.Max(min, Math.Min(max, Math.Round(result)));
            }

            View = new Value<int>(labelText, min, max, initialValue, v =>
            {
                onValueChanged?.Invoke(v);
                OnValueChanged?.Invoke(v);
            }, validator == null ? null : Validate).View;
        }
    }
}
