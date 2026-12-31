using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UILabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu
{
    /// <summary>スクロール領域の外に置き、パネル内の項目を作り直さずに絞り込む。</summary>
    internal sealed class PanelFilter : VisualElement
    {
        private readonly MenuSearchField _field = new("Filter items...");
        private readonly UILabel _empty = new("No matches");
        private readonly Dictionary<VisualElement, StyleEnum<DisplayStyle>> _hidden = new();
        private readonly PartsContainer _items;
        private string _query = string.Empty;

        internal bool Enabled
        {
            get => style.display.value != DisplayStyle.None;
            set
            {
                if (!value && !string.IsNullOrEmpty(_field.value))
                {
                    // 非表示のバーから外されている間は ChangeEvent が届かない。
                    _field.SetValueWithoutNotify(string.Empty);
                    Refresh();
                }
                style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        internal PanelFilter(VisualElement panelRoot, ScrollView scroll, PartsContainer items)
        {
            _items = items;
            AddToClassList("panel-filter");

            _field.AddToClassList("panel-filter-field");
            Add(_field);

            _empty.AddToClassList("panel-filter-empty");
            _empty.style.display = DisplayStyle.None;
            scroll.Add(_empty);

            _field.RegisterValueChangedCallback(_ =>
            {
                Refresh();
                scroll.scrollOffset = Vector2.zero;
            });
            items.ItemsChanged += () =>
            {
                if (_query.Length > 0) Refresh();
            };

            panelRoot.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (!Enabled || DebugMenuSystem.IsPopupOpen) return;
                if ((evt.ctrlKey || evt.commandKey) && evt.keyCode == KeyCode.F)
                {
                    evt.StopPropagation();
                    _field.Focus();
                    _field.SelectAll();
                }
            }, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                if (DebugMenuSystem.IsPopupOpen || string.IsNullOrEmpty(_field.value)) return;
                evt.StopPropagation();
                _field.value = string.Empty;
                _field.Focus();
            }, TrickleDown.TrickleDown);
        }

        private void Refresh()
        {
            _query = _field.value?.Trim() ?? string.Empty;
            bool found = Apply(_items, false);
            _empty.style.display = _query.Length > 0 && !found ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private bool Apply(PartsContainer container, bool includeAll)
        {
            bool filtering = _query.Length > 0;
            bool found = false;
            foreach (var item in container.Items)
            {
                bool match = !filtering || includeAll || Matches(item);
                if (item is Group group)
                {
                    // 見出しの一致なら全項目、子の一致ならその項目までの階層を表示する。
                    bool childMatch = Apply(group.Parts, match);
                    match |= childMatch;
                    group.GroupView.SetFiltering(filtering && match);
                }
                var element = item.VisualElement;
                if (match)
                {
                    if (_hidden.Remove(element, out var display)) element.style.display = display;
                    if (element.style.display.value != DisplayStyle.None) found = true;
                }
                else if (element.style.display.value != DisplayStyle.None)
                {
                    _hidden[element] = element.style.display;
                    element.style.display = DisplayStyle.None;
                }
            }
            return found;
        }

        private bool Matches(IDebugMenuParts item)
        {
            string label = item.View switch
            {
                ButtonView button => button.Text,
                CheckBoxView check => check.Text,
                LabelView caption => caption.Text,
                ValueView value => value.LabelText,
                GroupView group => group.Title,
                SeparatorView => null,
                _ => item.Name
            };
            return label?.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
