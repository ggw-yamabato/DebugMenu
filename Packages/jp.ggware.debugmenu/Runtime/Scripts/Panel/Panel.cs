using System;
using System.Collections.Generic;

namespace ggw.DebugMenu
{
    /// <summary>
    /// パネルの基底クラス
    /// </summary>
    public class Panel : DebugMenuPartsBase
    {
        public override IDebugMenuPartsView View => _panelView;
        public bool IsVisible { get; private set; }
        private readonly PartsContainer _partsContainer;
        private readonly PanelView _panelView;
        private readonly PanelFilter _filter;

        /// <summary>タイトル直下の絞り込み欄を表示する。非表示にすると絞り込みも解除する。</summary>
        public bool FilterEnabled
        {
            get => _filter.Enabled;
            set => _filter.Enabled = value;
        }

        private readonly List<Panel> _children = new();
        internal IReadOnlyList<Panel> Children => _children;
        public Panel ParentPanel { get; private set; }
        // バーの表示や画面の切り替えに関係なく、AddPanel から RemovePanel までを数える。
        internal int MenuBarCount { get; set; }

        public Panel() : this("") { }

        public Panel(string title)
        {
            _panelView = new PanelView(title);
            if (string.IsNullOrEmpty(title) == false)
            {
                Name = title;
            }
            _panelView.BackButtonClicked += OnBackButtonClicked;
            _panelView.CloseButtonClicked += OnCloseButtonClicked;

            _partsContainer = new PartsContainer(_panelView);
            _filter = _panelView.AddFilter(_partsContainer);
        }

        #region Add Parts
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

        public Group AddGroup(string groupName)
        {
            var group = new Group(groupName);
            AddItem(group);
            return group;
        }
        #endregion

        #region SubPanel
        public void AddChildPanel(string text, Panel childPanel)
        {
            if (childPanel == null) throw new ArgumentNullException(nameof(childPanel));
            if (childPanel.MenuBarCount > 0)
                throw new InvalidOperationException("Remove the panel from all menu bars before adding it as a child.");
            if (childPanel.ParentPanel != null)
                throw new InvalidOperationException("The child panel already has a parent.");
            for (var ancestor = this; ancestor != null; ancestor = ancestor.ParentPanel)
            {
                if (ancestor == childPanel)
                    throw new InvalidOperationException("A panel cannot contain itself.");
            }

            childPanel.ParentPanel = this;
            _children.Add(childPanel);
            if (DebugMenuSystem.IsRegistered(this)) DebugMenuSystem.RegisterPanel(childPanel);
            AddButton(text, button => DebugMenuSystem.ShowPanel(childPanel, button.VisualElement));
        }
        #endregion

        internal void Show()
        {
            _panelView.SetBackVisible(ParentPanel != null);
            _panelView.Show();
            IsVisible = true;
        }

        internal void Hide()
        {
            if (IsVisible) DebugMenuSystem.DismissPanelPopup(VisualElement);
            _panelView.Hide();
            IsVisible = false;
        }

        #region Event Handlers
        private void OnBackButtonClicked()
        {
            DebugMenuSystem.Back(this);
        }

        private void OnCloseButtonClicked()
        {
            DebugMenuSystem.HidePanel(this);
        }
        #endregion
    }
}
