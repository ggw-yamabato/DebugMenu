using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public class Group : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _groupView;
        private readonly GroupView _groupView;
        private readonly PartsContainer _partsContainer;
        internal PartsContainer Parts => _partsContainer;
        internal GroupView GroupView => _groupView;

        public Group(string groupName)
        {
            _groupView = new GroupView(groupName);
            _partsContainer = new PartsContainer(_groupView);
        }

        public void AddItem(IDebugMenuParts item)
        {
            _partsContainer.AddParts(item);
        }

        public Button AddButton(string text, Action<Button> onClick)
        {
            return _partsContainer.AddButton(text, onClick);
        }

        public CheckBox AddCheckBox(string text, bool value, Action<bool> onValueChanged = null)
        {
            return _partsContainer.AddCheckBox(text, value, onValueChanged);
        }

        public ColorPicker AddColorPicker(string label, UnityEngine.Color initialValue,
            Action<UnityEngine.Color> onValueChanged = null) =>
            _partsContainer.AddColorPicker(label, initialValue, onValueChanged);

        public Selection<int> AddListBox(string label, IReadOnlyList<string> options, int initialIndex = 0,
            Action<int> onValueChanged = null) =>
            _partsContainer.AddListBox(label, options, initialIndex, onValueChanged);

        public Selection<int> AddComboBox(string label, IReadOnlyList<string> options, int initialIndex = 0,
            Action<int> onValueChanged = null) =>
            _partsContainer.AddComboBox(label, options, initialIndex, onValueChanged);

        public Selection<TEnum> AddEnumListBox<TEnum>(string label, TEnum initialValue,
            Action<TEnum> onValueChanged = null) where TEnum : struct, Enum =>
            _partsContainer.AddEnumListBox(label, initialValue, onValueChanged);

        public Selection<TEnum> AddEnumComboBox<TEnum>(string label, TEnum initialValue,
            Action<TEnum> onValueChanged = null) where TEnum : struct, Enum =>
            _partsContainer.AddEnumComboBox(label, initialValue, onValueChanged);

        public void AddLabel(string text)
        {
            _partsContainer.AddLabel(text);
        }

        public void AddSeparator()
        {
            _partsContainer.AddSeparator();
        }

        public Value<float> AddValue(string labelText, float min, float max, float initialValue,
            Action<float> onValueChanged = null) =>
            _partsContainer.AddValue(labelText, min, max, initialValue, onValueChanged);

        public Value<int> AddValue(string labelText, int min, int max, int initialValue,
            Action<int> onValueChanged = null) =>
            _partsContainer.AddValue(labelText, min, max, initialValue, onValueChanged);

        public Value<long> AddValue(string labelText, long min, long max, long initialValue,
            Action<long> onValueChanged = null) =>
            _partsContainer.AddValue(labelText, min, max, initialValue, onValueChanged);
    }
}
