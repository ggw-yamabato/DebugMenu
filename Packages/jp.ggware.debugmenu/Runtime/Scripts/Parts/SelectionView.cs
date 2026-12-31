using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu
{
    internal sealed class SelectionView : DebugMenuPartsViewBase
    {
        private readonly VisualElement _root = new();
        private readonly string _label;
        private readonly string[] _options;
        private readonly Action<int> _select;
        private readonly ButtonView _trigger;
        private readonly bool _searchable;
        private VisualElement[] _rows;

        public override VisualElement RootVisualElement => _root;
        internal int SelectedIndex { get; private set; }
        internal string SelectedText => _options[SelectedIndex];

        internal SelectionView(string label, string[] options, int initialIndex, Action<int> select, bool searchable)
        {
            _label = label;
            _options = options;
            _select = select;
            SelectedIndex = initialIndex;
            _root.name = label;
            _root.AddToClassList(searchable ? "combo-box" : "list-box");
            var heading = new UILabel(label) { enableRichText = false };
            heading.AddToClassList("selection-label");
            _root.Add(heading);

            _searchable = searchable;
            _trigger = CreateButton(SelectedText, "combo-trigger", Open);
            _trigger.Name = "ComboTrigger";
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("combo-arrow");
            _trigger.RootVisualElement.Add(arrow);
            _root.Add(_trigger.RootVisualElement);
        }

        internal void Select(int index)
        {
            _rows?[SelectedIndex].RemoveFromClassList("selected");
            SelectedIndex = index;
            _rows?[index].AddToClassList("selected");
            _trigger.Text = SelectedText;
        }

        private static ButtonView CreateButton(string text, string className, Action clicked)
        {
            var button = new ButtonView(text);
            button.RootVisualElement.Q<UILabel>().enableRichText = false;
            button.RootVisualElement.AddToClassList(className);
            button.OnClicked += clicked;
            return button;
        }

        private void AddRows(VisualElement container, Action<int> choose)
        {
            _rows = new VisualElement[_options.Length];
            for (int i = 0; i < _options.Length; i++)
            {
                int index = i;
                var row = CreateButton(_options[i], "selection-option", () => choose(index)).RootVisualElement;
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("selection-mark");
                row.Insert(0, mark);
                row.EnableInClassList("selected", i == SelectedIndex);
                container.Add(row);
                _rows[i] = row;
            }
        }

        private void Open()
        {
            var anchor = _trigger.RootVisualElement;
            if (!DebugMenuSystem.IsOpen || DebugMenuSystem.IsPopupOpen || anchor.panel == null) return;

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("popup-scroll");
            scroll.AddManipulator(new ScrollDragManipulator(scroll));
            var body = new VisualElement();
            body.AddToClassList("selection-body");
            int pending = SelectedIndex;
            MenuPopup popup = null;
            void Choose(int index)
            {
                pending = index;
                popup.Confirm();
            }
            AddRows(scroll, Choose);
            var search = _searchable ? AddSearch(body, scroll, Choose) : null;
            body.Add(scroll);

            var initial = _rows[SelectedIndex];
            popup = new MenuPopup(_label, body, () => _select(pending), cancelText: "Cancel",
                anchor: anchor, initialFocus: initial, showConfirmButton: false);
            popup.Card.AddToClassList("combo-popup");
            popup.RegisterCallback<DetachFromPanelEvent>(_ => _rows = null);

            if (search != null)
            {
                // 候補にフォーカスがあるときも、入力を始めると検索欄に移る。
                popup.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.target is not VisualElement target || search == target || search.Contains(target)
                        || evt.ctrlKey || evt.commandKey || evt.altKey || char.IsControl(evt.character)) return;
                    evt.StopPropagation();
                    search.Focus();
                    search.value = evt.character.ToString();
                    search.SelectRange(search.value.Length, search.value.Length);
                }, TrickleDown.TrickleDown);
            }

            var controls = new List<VisualElement>();
            popup.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                if (evt.direction != NavigationMoveEvent.Direction.Up &&
                    evt.direction != NavigationMoveEvent.Direction.Down) return;
                MenuNavigation.MoveInScope(popup, evt, controls);
            }, TrickleDown.TrickleDown);

            if (DebugMenuSystem.ShowPopup(popup))
            {
                // スクロール範囲が確定したら、末尾の候補が選ばれていても見える位置にする。
                scroll.schedule.Execute(() =>
                {
                    if (initial.resolvedStyle.display != DisplayStyle.None) scroll.ScrollTo(initial);
                });
            }
            else _rows = null;
        }

        private TextField AddSearch(VisualElement body, ScrollView scroll, Action<int> choose)
        {
            var field = new MenuSearchField("Filter...");
            field.AddToClassList("combo-search");
            // 最初のキーでフォーカスを移した直後に、次のキーで先頭文字が置換されるのを防ぐ。
            field.textSelection.selectAllOnFocus = false;
            body.Add(field);

            var empty = new UILabel("No matches");
            empty.AddToClassList("combo-empty");
            empty.style.display = DisplayStyle.None;
            body.Add(empty);

            // 候補は元の位置に保持し、絞り込んだ後も元のインデックスを通知する。
            var rows = _rows;
            int first = SelectedIndex;
            field.RegisterValueChangedCallback(evt =>
            {
                string query = evt.newValue?.Trim() ?? string.Empty;
                first = -1;
                for (int i = 0; i < rows.Length; i++)
                {
                    bool match = _options[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    rows[i].style.display = match ? DisplayStyle.Flex : DisplayStyle.None;
                    if (match && first < 0) first = i;
                }
                if (query.Length == 0) first = SelectedIndex;
                empty.style.display = first < 0 ? DisplayStyle.Flex : DisplayStyle.None;
                scroll.scrollOffset = Vector2.zero;
            });

            field.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                evt.StopPropagation();
                if (first >= 0) choose(first);
            }, TrickleDown.TrickleDown);
            return field;
        }
    }
}
