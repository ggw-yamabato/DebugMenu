using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>パネル右端をドラッグして幅を固定し、ダブルクリックで自動幅に戻す。</summary>
    internal sealed class PanelResizeHandle : VisualElement
    {
        private const float MinWidth = 200f;
        private int _pointerId = -1;
        private Vector2 _start;
        private Vector2 _tapPosition;
        private long _lastTap = -1000;
        private float _startWidth;
        private bool _dragging;

        internal PanelResizeHandle()
        {
            AddToClassList("panel-resize");
            var grip = new VisualElement { pickingMode = PickingMode.Ignore };
            grip.AddToClassList("panel-resize-grip");
            Add(grip);

            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<PointerCancelEvent>(evt => EndDrag(evt.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(evt => EndDrag(evt.pointerId));
            RegisterCallback<DetachFromPanelEvent>(_ => EndDrag(_pointerId));
            RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (evt.newRect.width == 0) EndDrag(_pointerId);
            });
        }

        private void OnDown(PointerDownEvent evt)
        {
            if (_pointerId >= 0 || evt.button != 0 || !evt.isPrimary || DebugMenuSystem.IsPopupOpen) return;
            evt.StopPropagation();
            _pointerId = evt.pointerId;
            _start = parent.parent.WorldToLocal(evt.position);
            _startWidth = parent.layout.width;
            this.CapturePointer(_pointerId);
        }

        private void OnMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != _pointerId) return;
            evt.StopPropagation();
            var container = parent.parent;
            if (container.contentRect.width <= MinWidth) return;
            var offset = container.WorldToLocal(evt.position).x - _start.x;
            if (!_dragging)
            {
                if (Mathf.Abs(offset) < 3f) return;
                _dragging = true;
                _lastTap = -1000;
                AddToClassList("dragging");
            }
            parent.style.width = Mathf.Min(container.contentRect.width, Mathf.Max(MinWidth, _startWidth + offset));
        }

        private void OnUp(PointerUpEvent evt)
        {
            if (evt.pointerId != _pointerId) return;
            evt.StopPropagation();
            var position = parent.parent.WorldToLocal(evt.position);
            if (!_dragging && Vector2.Distance(position, _start) < 12f)
            {
                // タッチ入力では clickCount が増えない環境もある。
                if (evt.clickCount == 2 || (evt.timestamp - _lastTap <= 400 && Vector2.Distance(position, _tapPosition) < 16f))
                {
                    parent.style.width = StyleKeyword.Null;
                    _lastTap = -1000;
                }
                else
                {
                    _lastTap = evt.timestamp;
                    _tapPosition = position;
                }
            }
            EndDrag(evt.pointerId);
        }

        private void EndDrag(int id)
        {
            if (id < 0 || id != _pointerId) return;
            _pointerId = -1;
            _dragging = false;
            RemoveFromClassList("dragging");
            if (this.HasPointerCapture(id)) this.ReleasePointer(id);
        }
    }
}
