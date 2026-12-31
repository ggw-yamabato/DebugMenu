using System;
using System.Collections.Generic;
using System.Linq;

namespace ggw.DebugMenu
{
    public class PartsContainer
    {
        private readonly List<IDebugMenuParts> _items = new();
        internal IReadOnlyList<IDebugMenuParts> Items => _items;
        internal event Action ItemsChanged;
        private readonly IPartsContainerView _view;

        public PartsContainer(IPartsContainerView view)
        {
            _view = view;
        }

        public void AddParts(IDebugMenuParts item)
        {
            _view.AddElement(item.VisualElement);
            _items.Add(item);
            if (item.View is DebugMenuPartsViewBase view) view.FilterTextChanged += NotifyItemsChanged;
            if (item is Group group) group.Parts.ItemsChanged += NotifyItemsChanged;
            NotifyItemsChanged();
        }

        private void NotifyItemsChanged() => ItemsChanged?.Invoke();

        public Button AddButton(string text, Action<Button> onClick)
        {
            var button = new Button(text, onClick);
            AddParts(button);
            return button;
        }

        public CheckBox AddCheckBox(string text, bool value, Action<bool> onValueChanged = null)
        {
            var checkBox = new CheckBox(text, value, onValueChanged);
            AddParts(checkBox);
            return checkBox;
        }

        public ColorPicker AddColorPicker(string label, UnityEngine.Color initialValue,
            Action<UnityEngine.Color> onValueChanged = null)
        {
            var picker = new ColorPicker(label, initialValue, onValueChanged);
            AddParts(picker);
            return picker;
        }

        public Selection<int> AddListBox(string label, IReadOnlyList<string> options, int initialIndex = 0,
            Action<int> onValueChanged = null) =>
            AddSelection(label, options, initialIndex, onValueChanged, searchable: false);

        public Selection<int> AddComboBox(string label, IReadOnlyList<string> options, int initialIndex = 0,
            Action<int> onValueChanged = null) =>
            AddSelection(label, options, initialIndex, onValueChanged, searchable: true);

        public Selection<TEnum> AddEnumListBox<TEnum>(string label, TEnum initialValue,
            Action<TEnum> onValueChanged = null) where TEnum : struct, Enum =>
            AddEnumSelection(label, initialValue, onValueChanged, searchable: false);

        public Selection<TEnum> AddEnumComboBox<TEnum>(string label, TEnum initialValue,
            Action<TEnum> onValueChanged = null) where TEnum : struct, Enum =>
            AddEnumSelection(label, initialValue, onValueChanged, searchable: true);

        private Selection<int> AddSelection(string label, IReadOnlyList<string> options, int initialIndex,
            Action<int> onValueChanged, bool searchable)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (options.Count == 0 || options.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Provide at least one option and a name for each option.", nameof(options));
            if (initialIndex < 0 || initialIndex >= options.Count)
                throw new ArgumentOutOfRangeException(nameof(initialIndex));

            var item = new Selection<int>(label, options.ToArray(), Enumerable.Range(0, options.Count).ToArray(),
                initialIndex, onValueChanged, searchable);
            AddParts(item);
            return item;
        }

        private Selection<TEnum> AddEnumSelection<TEnum>(string label, TEnum initialValue,
            Action<TEnum> onValueChanged, bool searchable) where TEnum : struct, Enum
        {
            // 数値が連続しない enum に対応し、同じ値の別名は一つにまとめる。
            var values = Enum.GetValues(typeof(TEnum)).Cast<TEnum>().Distinct().ToArray();
            int index = Array.IndexOf(values, initialValue);
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(initialValue));
            var names = Array.ConvertAll(values, value => value.ToString());
            var item = new Selection<TEnum>(label, names, values, index, onValueChanged, searchable);
            AddParts(item);
            return item;
        }

        public void AddLabel(string text)
        {
            var label = new Label(text);
            AddParts(label);
        }

        public void AddSeparator()
        {
            var separator = new Separator();
            AddParts(separator);
        }

        public Value<float> AddValue(string labelText, float min, float max, float initialValue,
            Action<float> onValueChanged = null) =>
            AddSlider(labelText, min, max, initialValue, onValueChanged);

        public Value<int> AddValue(string labelText, int min, int max, int initialValue,
            Action<int> onValueChanged = null) =>
            AddSlider(labelText, min, max, initialValue, onValueChanged);

        public Value<long> AddValue(string labelText, long min, long max, long initialValue,
            Action<long> onValueChanged = null) =>
            AddSlider(labelText, min, max, initialValue, onValueChanged);

        private Value<T> AddSlider<T>(string labelText, T min, T max, T initialValue, Action<T> onValueChanged)
            where T : struct, IComparable<T>
        {
            var item = new Value<T>(labelText, min, max, initialValue, onValueChanged);
            AddParts(item);
            return item;
        }
    }
}
