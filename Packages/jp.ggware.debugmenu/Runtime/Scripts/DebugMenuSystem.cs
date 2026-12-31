using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace ggw.DebugMenu
{
    /// <summary>
    /// シーンに配置したドキュメント、または実行時に生成したドキュメントでメニューを管理する。
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class DebugMenuSystem : MonoBehaviour
    {
        private static DebugMenuSystem _instance;

        /// <summary>現在の環境でメニューを使用できるか。表示用のオブジェクトは作成しない。</summary>
        public static bool IsEnabled => _instance != null || TryResolveSettings(out _, out _);

        private static bool TryResolveSettings(out DebugMenuSystem host, out DebugMenuSetting setting)
        {
            static bool Allows(DebugMenuSetting asset) => DebugMenuSetting.IsEnabledForBuild(
                asset != null ? asset.BuildMode : DebugMenuBuildMode.EditorAndDevelopment,
                Application.isEditor, Debug.isDebugBuild);

            var project = Resources.Load<DebugMenuSetting>(DebugMenuSetting.ResourcePath);
            // シーン固有の設定で、プロジェクトが禁止したビルドを有効にしない。
            if (project != null && !Allows(project))
            {
                host = null;
                setting = null;
                return false;
            }
            host = FindAnyObjectByType<DebugMenuSystem>();
            setting = host != null && host._setting != null ? host._setting : project;
            return Allows(setting);
        }

        public static void Initialize() => GetOrCreate();

        private static DebugMenuSystem GetOrCreate()
        {
            if (_instance != null) return _instance;
            if (!TryResolveSettings(out var host, out var setting)) return null;
            if (host == null)
            {
                var go = new GameObject("DebugMenu");
                DontDestroyOnLoad(go);
                host = go.AddComponent<DebugMenuSystem>();
            }
            host._setting = setting;
            _closed ??= host._setting != null && host._setting.StartHidden;
            host.InitializeDocument();
            _instance = host;
            GlobalMenu ??= new MenuBar();
            GlobalMenu.Attach(host._globalMenuContainer);
            host._bottomBar.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            host.UpdateTrigger();
            return host;
        }

        // 全体の開閉と各バーの表示希望を分け、シーンをまたぐグローバルメニューと一緒に引き継ぐ。
        private static bool? _closed;
        private static (TriggerGesture gesture, TriggerCorner corner)? _triggerOverride;
        private MenuTrigger _trigger;

        /// <summary>メニュー全体の表示状態。各バーの登録・表示設定は独立している。</summary>
        public static bool IsOpen => _instance != null && _closed == false;
        public static event System.Action OnOpened;
        public static event System.Action OnClosed;

        private MenuNavigation _navigation;
        private VisualElement _inputRoot;

        /// <summary>キーボード・ゲームパッド操作のためにフォーカスを管理している間だけ true。</summary>
        public static bool IsNavigating => _instance != null && _instance._navigation != null;
        public static event System.Action<bool> OnNavigationChanged;

        public static void BeginNavigation()
        {
            Open();
            if (!IsOpen || IsNavigating) return;
            var host = _instance;
            host._navigation = new MenuNavigation(host._uiDocument.rootVisualElement, host._panels, host._bottomBar);
            OnNavigationChanged?.Invoke(true);
        }

        /// <summary>表示を保ったままゲーム操作に戻す。</summary>
        public static void EndNavigation()
        {
            if (!IsNavigating) return;
            _instance._popup?.Dismiss(false);
            var navigation = _instance._navigation;
            _instance._navigation = null;
            navigation.Release();
            OnNavigationChanged?.Invoke(false);
        }

        private void LateUpdate() => _navigation?.UpdateFocus();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            ResetGlobalMenu();
            OnOpened = null;
            OnClosed = null;
            OnNavigationChanged = null;
        }

        private static void ResetGlobalMenu()
        {
            SceneManager.sceneUnloaded -= RestoreGlobalMenu;
            GlobalMenu = null;
            _closed = null;
            _triggerOverride = null;
        }

        /// <summary>非表示中の画面操作を設定する。Disabled なら API からのみ開ける。</summary>
        public static void ConfigureTrigger(TriggerGesture gesture, TriggerCorner corner = TriggerCorner.TopLeft,
            bool mobileOnly = false)
        {
            if (!IsEnabled) return;
            _triggerOverride = (mobileOnly && !Application.isMobilePlatform ? TriggerGesture.Disabled : gesture, corner);
            if (_instance == null) return;
            _instance.RemoveTrigger();
            _instance.UpdateTrigger();
        }

        public static void Open()
        {
            if (IsOpen) return;
            var system = GetOrCreate();
            if (system == null) return;
            _closed = false;
            system.RefreshVisibility();
            OnOpened?.Invoke();
        }

        public static void Close()
        {
            if (_closed == true || !IsEnabled) return;
            bool wasOpen = IsOpen;
            _closed = true;
            if (_instance != null)
            {
                _instance._popup?.Dismiss(false);
                EndNavigation();
                _instance.RefreshVisibility();
            }
            if (wasOpen) OnClosed?.Invoke();
        }

        public static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        private MenuPopup _popup;

        /// <summary>数値入力を含めたポップアップの表示状態。</summary>
        public static bool IsPopupOpen => _instance != null && _instance._popup != null;

        /// <summary>OK を押したときだけ onOk を実行する。表示できなければ false。</summary>
        public static bool ShowAlert(string title, string message, System.Action onOk = null, string okText = "OK")
        {
            if (!IsOpen || IsPopupOpen) return false;
            return ShowPopup(MenuPopup.Message(title, message, onOk, null, okText, null));
        }

        /// <summary>明示的な決定・キャンセルに応じて一方を実行する。表示できなければ false。</summary>
        public static bool ShowConfirm(string title, string message, System.Action onConfirm,
            System.Action onCancel = null, string confirmText = "OK", string cancelText = "Cancel")
        {
            if (!IsOpen || IsPopupOpen) return false;
            return ShowPopup(MenuPopup.Message(title, message, onConfirm, onCancel, confirmText, cancelText ?? "Cancel"));
        }

        internal static bool ShowPopup(MenuPopup popup)
        {
            if (!IsOpen || IsPopupOpen || !TryGetRootVisualElement(out var root)) return false;
            var host = _instance;
            host._popup = popup;
            popup.Present(root, () => host._popup = null, host._contentMenuContainer,
                host._panelContainer, host._bottomBar);
            return true;
        }

        internal static void DismissPanelPopup(VisualElement panel)
        {
            if (_instance != null) _instance._popup?.DismissIfAnchoredIn(panel);
        }

        private void RefreshVisibility()
        {
            _bottomBar.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _contentMenu?.UpdateVisibility();
            GlobalMenu.UpdateVisibility();
            if (_closed == true)
            {
                // バーを経由せず RegisterPanel で直接登録したパネルも閉じる。
                foreach (var panel in _panels) panel.Hide();
            }
            UpdateTrigger();
        }

        private void UpdateTrigger()
        {
            var gesture = _triggerOverride?.gesture ?? _setting?.Gesture ?? TriggerGesture.TripleTap;
            bool mobileOnly = !_triggerOverride.HasValue && _setting != null && _setting.MobileOnly;
            if (_closed != true || gesture == TriggerGesture.Disabled || (mobileOnly && !Application.isMobilePlatform))
            {
                RemoveTrigger();
                return;
            }
            if (_trigger != null || _inputRoot == null) return;
            var corner = _triggerOverride?.corner ?? _setting?.Corner ?? TriggerCorner.TopLeft;
            _trigger = new MenuTrigger(gesture, corner, _setting);
            _uiDocument.rootVisualElement.Add(_trigger);
        }

        private void RemoveTrigger()
        {
            _trigger?.RemoveFromHierarchy();
            _trigger = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) _trigger?.ResetGesture();
        }

        public static DebugMenuSetting Setting => GetOrCreate()?._setting;
        public static bool TryGetSetting(out DebugMenuSetting setting)
        {
            if (_instance == null)
            {
                setting = null;
                return false;
            }

            setting = _instance._setting;
            return setting != null;
        }

        public static bool TryGetRootVisualElement(out VisualElement root)
        {
            if (_instance == null || _instance._uiDocument == null)
            {
                root = null;
                return false;
            }

            root = _instance._uiDocument.rootVisualElement;
            return root != null;
        }

        /// <summary>
        /// 登録済みのメニューと非表示のパネルを含め、必要な文字を収録できる最初の OS フォントを適用する。
        /// 候補が使えない場合は現在のフォントを維持する。
        /// </summary>
        public static bool TrySetSystemFont(params (string Family, string Style)[] candidates)
        {
            var system = GetOrCreate();
            if (system == null) return false;
            var text = new StringBuilder();
            system._uiDocument.rootVisualElement.Query<TextElement>().ForEach(element => text.Append(element.text));
            string characters = text.Replace("\n", "").Replace("\r", "").Replace("\t", "").ToString();
            foreach (var (family, style) in candidates)
            {
                var font = FontAsset.CreateFontAsset(family, style, 48);
                if (font == null)
                {
                    continue;
                }
                if (characters.Length > 0 && font.TryAddCharacters(characters) == false)
                {
                    DestroyFont(font);
                    continue;
                }
                system.ApplyFont(font, true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 利用側が所有するフォントを適用する。null でスタイルシートの指定に戻す。
        /// </summary>
        public static void SetFont(FontAsset font) => GetOrCreate()?.ApplyFont(font, false);

        /// <summary>現在の画面に対応する上部メニュー。未登録の場合は null。</summary>
        public static MenuBase ContentMenu => _instance == null ? null : _instance._contentMenu;

        /// <summary>初期化後は、項目がなくても常に存在する下部メニュー。初期化前と無効時は null。</summary>
        public static MenuBase GlobalMenu { get; private set; }

        public static void SetContentMenu(MenuBase menu)
        {
            if (ContentMenu == menu) return;
            if (menu != null && menu == GlobalMenu)
                throw new System.ArgumentException("Use separate menu instances for the two bars.", nameof(menu));

            var system = GetOrCreate();
            if (system == null) return;
            system._popup?.Dismiss(false);
            system._contentMenu?.Detach();
            system._contentMenu = menu;
            menu?.Attach(system._contentMenuContainer);
        }

        public static void SetGlobalMenu(MenuBase menu)
        {
            if (GlobalMenu == menu) return;
            if (menu != null && menu == ContentMenu)
                throw new System.ArgumentException("Use separate menu instances for the two bars.", nameof(menu));

            var system = menu == null ? _instance : GetOrCreate();
            if (system == null) return;
            system._popup?.Dismiss(false);
            GlobalMenu.Detach();
            GlobalMenu = menu ?? new MenuBar();
            GlobalMenu.Attach(system._globalMenuContainer);
        }

        // シーンのアンロード中はホストを生成できないので、完了後に一度だけ付け直す。
        private static void RestoreGlobalMenu(Scene scene)
        {
            SceneManager.sceneUnloaded -= RestoreGlobalMenu;
            if (GetOrCreate() == null) ResetGlobalMenu();
        }

        public static void ClearContentMenu() => SetContentMenu(null);

        /// <summary>下部バーを空のメニューに戻す。左下の閉じるボタンは残す。</summary>
        public static void ClearGlobalMenu() => SetGlobalMenu(null);

        /// <summary>古い画面の終了処理で次の画面のメニューを消さないよう、登録元を照合する。</summary>
        public static void ClearContentMenu(MenuBase menu)
        {
            if (ContentMenu == menu) ClearContentMenu();
        }

        public static void SetContentMenuVisible(bool visible)
        {
            if (visible) ContentMenu?.Show();
            else ContentMenu?.Hide();
        }

        /// <summary>グローバルメニューの項目だけを表示・非表示にする。</summary>
        public static void SetGlobalMenuVisible(bool visible)
        {
            if (visible) GlobalMenu?.Show();
            else GlobalMenu?.Hide();
        }

        // 旧 API でも同じ枠にメニューを積み重ねず、現在のメニューを差し替える。
        public static void ShowScreenMenu(MenuBase menu) => SetContentMenu(menu);
        public static void ShowGlobalMenu(MenuBase menu) => SetGlobalMenu(menu);

        public static void RegisterPanel(Panel panel) => GetOrCreate()?._RegisterPanel(panel);
        internal static bool IsRegistered(Panel panel) => _instance != null && _instance._panels.Contains(panel);

        internal static void ReleaseMenuPanel(Panel panel)
        {
            // もう一方のバーでも使用中のパネルは残す。
            if (ContentMenu?.IsActive == true && ContentMenu.Panels.Contains(panel)) return;
            if (GlobalMenu?.IsActive == true && GlobalMenu.Panels.Contains(panel)) return;
            RemovePanel(panel);
        }

        public static void RemovePanel(Panel panel)
        {
            if (_instance == null || !_instance._panels.Remove(panel)) return;
            _instance._navigation?.Forget(panel);
            foreach (var child in panel.Children) RemovePanel(child);
            panel.Hide();
            panel.VisualElement.RemoveFromHierarchy();
        }

        public static void ShowPanel(Panel panel) => ShowPanel(panel, null);

        internal static void ShowPanel(Panel panel, VisualElement opener)
        {
            if (!IsOpen || !IsRegistered(panel)) return;
            _instance._panels.ForEach(p => p.Hide());
            panel.Show();
            _instance._navigation?.Enter(panel, opener);
        }

        internal static void Back(Panel panel)
        {
            if (!panel.IsVisible) return;
            panel.Hide();
            panel.ParentPanel?.Show();
            if (_instance != null) _instance._navigation?.Leave(panel);
        }

        public static void HidePanel(Panel panel)
        {
            if (!panel.IsVisible) return;
            panel.Hide();
            while (panel.ParentPanel != null) panel = panel.ParentPanel;
            if (_instance != null) _instance._navigation?.Leave(panel);
        }

        [SerializeField]
        private UIDocument _uiDocument;

        [SerializeField]
        private DebugMenuSetting _setting;

        [SerializeField]
        private StyleSheet _styleSheet;

        private MenuBase _contentMenu;
        private VisualElement _contentMenuContainer;
        private VisualElement _panelContainer;
        private VisualElement _bottomBar;
        private VisualElement _globalMenuContainer;
        private PanelSettings _runtimeSettings;
        private FontAsset _runtimeFont;
        private FontAsset _appliedFont;
        private string _fontSizeClass;
        private StyleEnum<TextGeneratorType> _previousTextGenerator;

        private readonly List<Panel> _panels = new();

        private bool _quitting;
        private void OnApplicationQuit() => _quitting = true;

        private void OnDisable()
        {
            if (_instance != this) return;
            _popup?.Dismiss(false);
            EndNavigation();
            RemoveTrigger();
            UnbindInput();
        }

        private void UnbindInput()
        {
            _inputRoot?.UnregisterCallback<NavigationMoveEvent>(BlockGameNavigation, TrickleDown.TrickleDown);
            _inputRoot?.UnregisterCallback<NavigationSubmitEvent>(BlockGameNavigation, TrickleDown.TrickleDown);
            _inputRoot = null;
        }

        private void OnEnable()
        {
            // UIDocument は再有効化時にルートを作り直す。バーとパネルは同じものを再利用する。
            if (_instance != this || _uiDocument.rootVisualElement == null) return;
            BindDocument();
            UpdateTrigger();
        }

        private void OnDestroy()
        {
            Release();
        }

        private void Release()
        {
            _popup?.Dismiss(false);
            if (_instance == this)
            {
                EndNavigation();
                _contentMenu?.Detach();
                GlobalMenu.Detach();
                _instance = null;
                if (!_quitting && !gameObject.scene.isLoaded)
                    SceneManager.sceneUnloaded += RestoreGlobalMenu;
                else
                    ResetGlobalMenu();
            }
            RemoveTrigger();
            UnbindInput();
            _contentMenuContainer?.RemoveFromHierarchy();
            _panelContainer?.RemoveFromHierarchy();
            _bottomBar?.RemoveFromHierarchy();
            foreach (var panel in _panels)
            {
                panel.Hide();
                panel.VisualElement.RemoveFromHierarchy();
            }
            _panels.Clear();
            if (_uiDocument != null && _uiDocument.rootVisualElement != null && _runtimeFont != null)
            {
                _uiDocument.rootVisualElement.style.unityFontDefinition = StyleKeyword.Null;
                _uiDocument.rootVisualElement.style.unityTextGenerator = _previousTextGenerator;
            }
            if (_fontSizeClass != null && _uiDocument != null)
                _uiDocument.rootVisualElement?.RemoveFromClassList(_fontSizeClass);
            DestroyFont(_runtimeFont);
            if (_runtimeSettings != null)
            {
                Destroy(_runtimeSettings);
            }
        }

        private void ApplyFont(FontAsset font, bool ownsFont)
        {
            var root = _uiDocument.rootVisualElement;
            // Unity 6.7 の Advanced では OS フォントの再生成時に日本語の文字幅が崩れることがある。
            if (ownsFont && _runtimeFont == null)
            {
                _previousTextGenerator = root.style.unityTextGenerator;
                root.style.unityTextGenerator = TextGeneratorType.Standard;
            }
            else if (ownsFont == false && _runtimeFont != null && _runtimeFont != font)
            {
                root.style.unityTextGenerator = _previousTextGenerator;
            }
            _appliedFont = font;
            root.style.unityFontDefinition = font == null
                ? StyleKeyword.Null
                : FontDefinition.FromSDFFont(font);
            if (_runtimeFont != font)
            {
                DestroyFont(_runtimeFont);
                _runtimeFont = ownsFont ? font : null;
            }
        }

        private static void DestroyFont(FontAsset font)
        {
            if (font == null)
            {
                return;
            }
            foreach (var texture in font.atlasTextures)
            {
                Destroy(texture);
            }
            Destroy(font.material);
            Destroy(font);
        }

        // ポインターで表示しただけのバーやパネルがゲームの移動・決定に反応しないようにする。
        private void BlockGameNavigation(EventBase evt)
        {
            if (_navigation != null || _popup != null) return;
            _inputRoot.focusController.IgnoreEvent(evt);
            if (evt.target != _inputRoot) evt.StopPropagation();
        }

        private void InitializeDocument()
        {
            if (_uiDocument == null && TryGetComponent(out _uiDocument) == false)
            {
                _uiDocument = gameObject.AddComponent<UIDocument>();
            }
            if (_uiDocument.panelSettings == null)
            {
                _runtimeSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _runtimeSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>(DebugMenuSetting.ThemeResourcePath);
                _runtimeSettings.sortingOrder = 1000;
                _uiDocument.panelSettings = _runtimeSettings;
            }
            _contentMenuContainer = new VisualElement();
            _contentMenuContainer.style.display = DisplayStyle.None;
            _contentMenuContainer.pickingMode = PickingMode.Ignore;
            _contentMenuContainer.AddToClassList("screen-menu-container"); // 既存 USS と互換性を維持

            _panelContainer = new VisualElement();
            _panelContainer.pickingMode = PickingMode.Ignore;
            _panelContainer.AddToClassList("panel-container"); // クラスを追加

            _bottomBar = new VisualElement { pickingMode = PickingMode.Ignore };
            _bottomBar.style.display = DisplayStyle.None;
            _bottomBar.AddToClassList("bottom-bar");
            _bottomBar.Add(new MenuHideButton());

            _globalMenuContainer = new VisualElement();
            _globalMenuContainer.style.display = DisplayStyle.None;
            _globalMenuContainer.pickingMode = PickingMode.Ignore;
            _globalMenuContainer.AddToClassList("global-menu-container"); // クラスを追加
            _bottomBar.Add(_globalMenuContainer);
            BindDocument();
        }

        private void BindDocument()
        {
            if (_styleSheet != null)
            {
                _uiDocument.rootVisualElement.styleSheets.Add(_styleSheet);
            }

            // ルート要素に flex レイアウトを設定
            var root = _uiDocument.rootVisualElement;
            root.style.flexDirection = FlexDirection.Column;
            root.pickingMode = PickingMode.Ignore;
            root.AddToClassList("debug-menu-root");
            // 標準サイズは独自 USS での上書きも含め、従来の設定をそのまま使う。
            if (_setting != null && _setting.FontSizePreset != MenuFontSize.Size12)
            {
                _fontSizeClass = $"debug-menu-font-{(int)_setting.FontSizePreset}";
                root.AddToClassList(_fontSizeClass);
            }
            // 専用パネルでは、フォーカスがないときに最初の移動入力で選択されるのも防ぐ。
            // 既存の PanelSettings を共有する場合はこのドキュメントだけを対象にする。
            _inputRoot = _runtimeSettings == null ? root : root.panel?.visualTree ?? root;
            _inputRoot.RegisterCallback<NavigationMoveEvent>(BlockGameNavigation, TrickleDown.TrickleDown);
            _inputRoot.RegisterCallback<NavigationSubmitEvent>(BlockGameNavigation, TrickleDown.TrickleDown);

            if (_appliedFont != null)
            {
                if (_runtimeFont != null)
                {
                    _previousTextGenerator = root.style.unityTextGenerator;
                    root.style.unityTextGenerator = TextGeneratorType.Standard;
                }
                root.style.unityFontDefinition = FontDefinition.FromSDFFont(_appliedFont);
            }
            root.Add(_contentMenuContainer);
            root.Add(_panelContainer);
            root.Add(_bottomBar);
        }

        private void _RegisterPanel(Panel panel)
        {
            if (_panels.Contains(panel))
            {
                return;
            }
            panel.Hide();
            _panels.Add(panel);
            _panelContainer.Add(panel.VisualElement);
            foreach (var child in panel.Children) _RegisterPanel(child);
        }
    }
}
