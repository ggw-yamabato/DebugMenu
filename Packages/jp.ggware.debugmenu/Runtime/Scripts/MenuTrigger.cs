using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    public enum TriggerGesture
    {
        Disabled = 0,
        TripleTap = 1,
        DoubleTap = 2,
        LongPress = 3
    }

    public enum TriggerCorner
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3
    }

    // 非表示中だけルートに置く。入力を受け取るのは指定した隅の領域だけ。
    internal sealed class MenuTrigger : VisualElement
    {
        private const float MaxMovement = 16f;
        private readonly float _tapInterval;
        private readonly long _holdMilliseconds;

        private readonly TriggerGesture _gesture;
        private int _pointer = -1;
        private Vector2 _start;
        private double _downTime;
        private double _lastTap;
        private int _taps;
        private IVisualElementScheduledItem _hold;

        internal MenuTrigger(TriggerGesture gesture, TriggerCorner corner, DebugMenuSetting setting)
        {
            _gesture = gesture;
            int size = setting != null ? Mathf.Clamp(setting.TriggerSize, 24, 160) : 64;
            _tapInterval = setting != null ? Mathf.Clamp(setting.TapInterval, 0.15f, 1f) : 0.4f;
            _holdMilliseconds = setting != null ? Mathf.RoundToInt(Mathf.Clamp(setting.LongPressSeconds, 0.3f, 2f) * 1000) : 600;
            AddToClassList("menu-trigger");
            style.position = Position.Absolute;
            style.width = size;
            style.height = size;
            if (corner == TriggerCorner.TopLeft || corner == TriggerCorner.BottomLeft)
                style.left = 0;
            else
                style.right = 0;
            if (corner == TriggerCorner.TopLeft || corner == TriggerCorner.TopRight)
                style.top = 0;
            else
                style.bottom = 0;

            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<PointerCancelEvent>(evt => Cancel(evt.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(evt => Cancel(evt.pointerId));
            RegisterCallback<DetachFromPanelEvent>(_ => ResetGesture());
        }

        private void OnDown(PointerDownEvent evt)
        {
            if (!evt.isPrimary || evt.button != 0 || _pointer != -1) return;
            _pointer = evt.pointerId;
            _start = evt.position;
            _downTime = Time.realtimeSinceStartupAsDouble;
            if (_downTime - _lastTap > _tapInterval) _taps = 0;
            this.CapturePointer(_pointer);
            if (_gesture == TriggerGesture.LongPress)
                _hold = schedule.Execute(OpenMenu).StartingIn(_holdMilliseconds);
        }

        private bool IsTapPosition(Vector2 position)
        {
            return worldBound.Contains(position) && (position - _start).sqrMagnitude <= MaxMovement * MaxMovement;
        }

        private void OnMove(PointerMoveEvent evt)
        {
            if (_pointer == evt.pointerId && !IsTapPosition(evt.position)) ResetGesture();
        }

        private void OnUp(PointerUpEvent evt)
        {
            if (_pointer != evt.pointerId || evt.button != 0) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (_gesture == TriggerGesture.LongPress || now - _downTime > _tapInterval || !IsTapPosition(evt.position))
            {
                ResetGesture();
                return;
            }

            ReleasePress();
            _lastTap = now;
            if (++_taps == (_gesture == TriggerGesture.DoubleTap ? 2 : 3)) OpenMenu();
        }

        private void OpenMenu()
        {
            ResetGesture();
            DebugMenuSystem.Open();
        }

        private void Cancel(int pointerId)
        {
            if (_pointer == pointerId) ResetGesture();
        }

        internal void ResetGesture()
        {
            _taps = 0;
            ReleasePress();
        }

        private void ReleasePress()
        {
            _hold?.Pause();
            _hold = null;
            int pointer = _pointer;
            _pointer = -1;
            if (pointer >= 0 && this.HasPointerCapture(pointer)) this.ReleasePointer(pointer);
        }
    }
}
