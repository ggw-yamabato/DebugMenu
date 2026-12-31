using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    internal sealed class ScrollDragManipulator : PointerManipulator
    {
        private const float DragThreshold = 5f;
        private readonly ScrollView _scrollView;
        private int _pointerId = -1;
        private int _draggedPointerId = -1;
        private Vector2 _lastPosition;

        internal ScrollDragManipulator(ScrollView scrollView)
        {
            _scrollView = scrollView;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        // 横バーでは ScrollView がタッチイベントを処理する前にドラッグを判定する。
        private TrickleDown Phase => _scrollView.mode == ScrollViewMode.Horizontal
            ? TrickleDown.TrickleDown : TrickleDown.NoTrickleDown;

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, Phase);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, Phase);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, Phase);
            target.RegisterCallback<PointerCancelEvent>(OnPointerCancel, Phase);
            target.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            target.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, Phase);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, Phase);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, Phase);
            target.UnregisterCallback<PointerCancelEvent>(OnPointerCancel, Phase);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            target.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!evt.isPrimary || evt.button != (int)MouseButton.LeftMouse) return;

            _draggedPointerId = -1;
            _pointerId = evt.pointerId;
            _lastPosition = evt.position;
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != _pointerId) return;

            var delta = (Vector2)evt.position - _lastPosition;
            bool horizontal = _scrollView.mode == ScrollViewMode.Horizontal;
            bool nativeScroll = horizontal && evt.pointerId != PointerId.mousePointerId;
            if (horizontal)
            {
                if (_scrollView.horizontalScroller.highValue <= 0) return;
                delta.y = 0;
            }

            if (_draggedPointerId != _pointerId)
            {
                if (delta.sqrMagnitude <= DragThreshold * DragThreshold) return;
                _draggedPointerId = _pointerId;
                if (!nativeScroll) target.CapturePointer(_pointerId);
            }

            // ScrollView 自身がタッチによるスクロールを処理する。
            if (nativeScroll) return;
            _lastPosition = evt.position;
            _scrollView.scrollOffset -= delta;
        }

        private void OnPointerUp(PointerUpEvent evt) => EndDrag(evt.pointerId);
        private void OnPointerCancel(PointerCancelEvent evt) => EndDrag(evt.pointerId);

        private void OnCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.target == target) EndDrag(evt.pointerId);
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            _pointerId = _draggedPointerId = -1;
        }

        private void EndDrag(int pointerId)
        {
            if (pointerId != _pointerId) return;
            _pointerId = -1;
            if (target.HasPointerCapture(pointerId)) target.ReleasePointer(pointerId);
        }

        private void OnClick(ClickEvent evt)
        {
            // 項目が指に追従すると、ドラッグ後も同じボタンに ClickEvent が届く。
            if (evt.pointerId != _draggedPointerId) return;
            _draggedPointerId = -1;
            evt.StopPropagation();
        }
    }
}
