using System;

namespace ggw.DebugMenu
{
    /// <summary>単一選択の項目。通常の候補では値がインデックス、enum では値が列挙型のメンバーになる。</summary>
    public sealed class Selection<T> : DebugMenuPartsBase
    {
        private readonly T[] _values;
        private readonly SelectionView _view;
        public override IDebugMenuPartsView View => _view;

        public int SelectedIndex
        {
            get => _view.SelectedIndex;
            set
            {
                if (value < 0 || value >= _values.Length)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (value == SelectedIndex) return;
                _view.Select(value);
                OnValueChanged?.Invoke(_values[value]);
            }
        }

        public T SelectedValue
        {
            get => _values[SelectedIndex];
            set
            {
                int index = Array.IndexOf(_values, value);
                if (index < 0) throw new ArgumentOutOfRangeException(nameof(value));
                SelectedIndex = index;
            }
        }

        public string SelectedText => _view.SelectedText;
        public event Action<T> OnValueChanged;

        internal Selection(string label, string[] options, T[] values, int initialIndex,
            Action<T> onValueChanged, bool searchable)
        {
            _values = values;
            _view = new SelectionView(label, options, initialIndex, index => SelectedIndex = index, searchable);
            OnValueChanged += onValueChanged;
        }
    }
}
