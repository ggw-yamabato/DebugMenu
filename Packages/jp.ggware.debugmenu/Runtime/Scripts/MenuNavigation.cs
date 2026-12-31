using System.Collections.Generic;
using UnityEngine.UIElements;
using Direction = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace ggw.DebugMenu
{
    // 入力デバイスやゲーム側のアクション設定には触れず、操作中だけフォーカスを管理する。
    internal sealed class MenuNavigation
    {
        private readonly VisualElement _root;
        private readonly VisualElement _bottomBar;
        private readonly List<Panel> _panels;
        private readonly Dictionary<Panel, VisualElement> _openers = new();
        private readonly List<VisualElement> _controls = new();
        private VisualElement _returnTo;
        private bool _resetFocus;
        private bool _waitingForLayout;

        private VisualElement Focused => _root.focusController?.focusedElement as VisualElement;
        private Panel VisiblePanel => _panels.Find(panel => panel.IsVisible);

        internal MenuNavigation(VisualElement root, List<Panel> panels, VisualElement bottomBar)
        {
            _root = root;
            _bottomBar = bottomBar;
            _panels = panels;
            root.RegisterCallback<NavigationMoveEvent>(Move, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationCancelEvent>(Cancel);
            _resetFocus = true;
        }

        internal void Release()
        {
            _root.UnregisterCallback<NavigationMoveEvent>(Move, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationCancelEvent>(Cancel);
            var focused = Focused;
            if (focused != null && _root.Contains(focused)) focused.Blur();
        }

        internal void Enter(Panel panel, VisualElement opener)
        {
            if (panel.ParentPanel == null) _openers.Clear();
            _openers[panel] = opener;
            _returnTo = null;
            _resetFocus = true;
        }

        internal void Leave(Panel panel)
        {
            _openers.Remove(panel, out _returnTo);
            _resetFocus = true;
        }

        internal void Forget(Panel panel) => _openers.Remove(panel);

        private static bool Available(VisualElement item)
        {
            if (item?.panel == null || !item.canGrabFocus || !item.enabledInHierarchy || !item.visible) return false;
            for (var p = item; p != null; p = p.parent)
                if (p.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        private static VisualElement First(VisualElement scope) =>
            scope?.Query(className: "menu-control").Where(Available).First();

        private static VisualElement Content => DebugMenuSystem.ContentMenu?.VisualElement;
        // 上下移動でいきなり閉じる操作を選ばず、利用側の先頭項目を優先する。
        private VisualElement FirstBottom() => First(DebugMenuSystem.GlobalMenu?.VisualElement) ?? First(_bottomBar);

        // 表示ツリーの差し替えとレイアウト更新の後に、失われたフォーカスも補う。
        internal void UpdateFocus()
        {
            if (DebugMenuSystem.IsPopupOpen) return;
            var current = Focused;
            if (!_resetFocus && current != null && _root.Contains(current) && Available(current)) return;

            var panel = VisiblePanel?.VisualElement;
            var target = Available(_returnTo) ? _returnTo :
                panel != null ? First(panel.Q("ScrollViewContent")) ?? First(panel) : First(Content) ?? FirstBottom();
            if (target == null)
            {
                // 表示変更直後はレイアウトを待ち、項目が一つもなければゲーム入力を返す。
                if (_waitingForLayout) DebugMenuSystem.EndNavigation();
                _waitingForLayout = true;
                return;
            }
            _waitingForLayout = false;
            _returnTo = null;
            _resetFocus = false;
            Focus(target);
        }

        private static void Focus(VisualElement target)
        {
            target.Focus();
            target.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(target);
        }

        private void Cancel(NavigationCancelEvent evt)
        {
            if (DebugMenuSystem.IsPopupOpen) return;
            evt.StopPropagation();
            var panel = VisiblePanel;
            if (panel == null) DebugMenuSystem.Close();
            else DebugMenuSystem.Back(panel);
        }

        private void Move(NavigationMoveEvent evt)
        {
            // Toggle や Slider のイベント送信先は、フォーカスを持つ部品の内部要素になる。
            var current = Focused;
            if (DebugMenuSystem.IsPopupOpen || current == null) return;
            bool vertical = evt.direction == Direction.Down || evt.direction == Direction.Up;
            if (!vertical && evt.direction != Direction.Left && evt.direction != Direction.Right) return;

            var scope = Content?.Contains(current) == true ? Content :
                _bottomBar.Contains(current) ? _bottomBar : null;
            if (scope != null && vertical)
            {
                _root.focusController.IgnoreEvent(evt);
                evt.StopPropagation();
                var destination = scope == Content ? FirstBottom() : First(Content);
                if (destination != null) Focus(destination);
                return;
            }

            if (scope == null)
            {
                // スライダーの左右操作は UI Toolkit に任せる。
                if (!vertical) return;
                scope = VisiblePanel?.VisualElement;
                if (scope == null || !scope.Contains(current)) return;
            }

            MoveInScope(scope, evt, _controls);
        }

        internal static void MoveInScope(VisualElement scope, NavigationMoveEvent evt, List<VisualElement> controls)
        {
            var current = scope.focusController.focusedElement as VisualElement;
            scope.focusController.IgnoreEvent(evt);
            evt.StopPropagation();
            scope.Query(className: "menu-control").Where(Available).ToList(controls);
            int index = controls.IndexOf(current);
            int step = evt.direction == Direction.Down || evt.direction == Direction.Right ? 1 : -1;
            var next = index < 0 ? null : controls[(index + step + controls.Count) % controls.Count];
            controls.Clear();
            if (next != null) Focus(next);
        }
    }
}
