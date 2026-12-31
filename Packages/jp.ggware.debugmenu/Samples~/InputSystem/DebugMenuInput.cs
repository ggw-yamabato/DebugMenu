using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using System.Collections.Generic;
using UnityEngine.InputSystem;
#endif

namespace ggw.DebugMenu.Samples
{
    // シーン内の GameObject に一つだけ追加する。UI の Navigate / Submit / Cancel は有効のままにする。
    public sealed class DebugMenuInput : MonoBehaviour
    {
#if ENABLE_INPUT_SYSTEM
        [Tooltip("メニュー操作中だけ止めるゲーム側のアクション（任意）")]
        [SerializeField] private InputActionReference[] _gameActions = System.Array.Empty<InputActionReference>();

        private readonly List<InputAction> _paused = new();
        private InputAction _shortcut;

        private void OnEnable()
        {
            if (!DebugMenuSystem.IsEnabled) return;
            _shortcut = new InputAction("Debug Menu", InputActionType.Button, "<Keyboard>/f1");
            _shortcut.AddBinding("<Gamepad>/select");
            _shortcut.performed += ToggleNavigation;
            _shortcut.Enable();
            DebugMenuSystem.OnNavigationChanged += SetGameInput;
            SetGameInput(DebugMenuSystem.IsNavigating);
        }

        private static void ToggleNavigation(InputAction.CallbackContext context)
        {
            if (DebugMenuSystem.IsNavigating) DebugMenuSystem.Close();
            else DebugMenuSystem.BeginNavigation();
        }

        private void SetGameInput(bool navigating)
        {
            if (navigating)
            {
                foreach (var reference in _gameActions)
                {
                    var action = reference != null ? reference.action : null;
                    if (action == null || !action.enabled) continue;
                    _paused.Add(action);
                    action.Disable();
                }
            }
            else
            {
                foreach (var action in _paused) action.Enable();
                _paused.Clear();
            }
        }

        private void OnDisable()
        {
            if (_shortcut == null) return;
            _shortcut.Dispose();
            _shortcut = null;
            DebugMenuSystem.OnNavigationChanged -= SetGameInput;
            SetGameInput(false);
            DebugMenuSystem.EndNavigation();
        }
#else
        private void OnEnable()
        {
            if (DebugMenuSystem.IsEnabled)
                Debug.LogWarning("Enable the Input System to use the DebugMenuInput sample.", this);
        }
#endif
    }
}
