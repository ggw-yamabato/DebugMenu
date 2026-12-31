using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace ggw.DebugMenu.Tests
{
    public class DebugMenuSystemTests
    {
        private GameObject _host;
        private PanelSettings _settings;
        private DebugMenuSetting _menuSetting;
        private Scene _scene;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            DebugMenuSystem.ClearGlobalMenu();
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
            if (_host != null) Object.Destroy(_host);
            if (_settings != null) Object.Destroy(_settings);
            if (_menuSetting != null) Object.Destroy(_menuSetting);
            yield return null;
        }

        [Test]
        public void ClearingAndHidingEmptyBars_DoesNotCreateHost()
        {
            DebugMenuSystem.ClearContentMenu();
            DebugMenuSystem.ClearGlobalMenu();
            DebugMenuSystem.SetContentMenuVisible(false);
            DebugMenuSystem.SetGlobalMenuVisible(false);

            Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
            Assert.That(DebugMenuSystem.GlobalMenu, Is.Null);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out _), Is.False);
        }

        [UnityTest]
        public IEnumerator UnloadingSceneHost_RestoresGlobalBarOnly()
        {
            _scene = SceneManager.CreateScene("Menu handover");
            _host = new GameObject("Scene host");
            SceneManager.MoveGameObjectToScene(_host, _scene);
            _host.AddComponent<DebugMenuSystem>();

            var global = new MenuBar();
            var log = global.AddPanel(new Panel("Log"));
            DebugMenuSystem.Open();
            DebugMenuSystem.SetGlobalMenu(global);
            var content = new MenuBar();
            var tools = content.AddPanel(new Panel("Tools"));
            DebugMenuSystem.SetContentMenu(content);
            content.TogglePanel(tools);

            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return null;
            var restored = Object.FindAnyObjectByType<DebugMenuSystem>();
            Assert.That(restored != null, Is.True);
            _host = restored.gameObject;
            Assert.That(DebugMenuSystem.GlobalMenu, Is.SameAs(global));
            Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
            Assert.That(content.VisualElement.parent, Is.Null);
            Assert.That(tools.IsVisible, Is.False);
            Assert.That(tools.VisualElement.parent, Is.Null);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(root.Contains(global.VisualElement), Is.True);
            Assert.That(root.Query(className: "menu-hide").ToList(), Has.Count.EqualTo(1));
            global.TogglePanel(log);
            Assert.That(log.IsVisible, Is.True);
            Assert.That(root.Contains(log.VisualElement), Is.True);
        }

        [UnityTest]
        public IEnumerator CloseBeforeSetup_StaysClosedWhenGlobalMenuMovesToNewHost()
        {
            DebugMenuSystem.Close();
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out _), Is.False);
            _scene = SceneManager.CreateScene("Hidden menu");
            _host = new GameObject("Scene host");
            SceneManager.MoveGameObjectToScene(_host, _scene);
            _host.AddComponent<DebugMenuSystem>();
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.Disabled);
            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return null;
            _host = Object.FindAnyObjectByType<DebugMenuSystem>().gameObject;
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(root.Q(className: "menu-trigger"), Is.Null);
            Assert.That(global.VisualElement.parent.style.display.value, Is.EqualTo(DisplayStyle.None));
            DebugMenuSystem.Open();
            Assert.That(global.VisualElement.parent.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void AutoHost_UsesProjectSettingsAndRuntimeOverrideDoesNotModifyAsset()
        {
            Assert.That(DebugMenuSetting.ResourcePath, Is.EqualTo("ggw/DebugMenu/DebugMenuSetting"));
            var settings = Resources.Load<DebugMenuSetting>(DebugMenuSetting.ResourcePath);
            DebugMenuSystem.SetContentMenu(new MenuBar());
            _host = Object.FindAnyObjectByType<DebugMenuSystem>().gameObject;

            Assert.That(DebugMenuSystem.Setting, Is.SameAs(settings));
            Assert.That(DebugMenuSystem.IsOpen, Is.EqualTo(settings == null || !settings.StartHidden));
            var initial = settings?.Gesture;
            DebugMenuSystem.Close();
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.Disabled);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(root.Q(className: "menu-trigger"), Is.Null);
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap, TriggerCorner.TopRight);
            Assert.That(root.Q(className: "menu-trigger"), Is.Not.Null);
            Assert.That(settings?.Gesture, Is.EqualTo(initial));
        }

        private void CreateCursorHost()
        {
            _menuSetting = ScriptableObject.CreateInstance<DebugMenuSetting>();
            _menuSetting.PointerCursorTexture = Texture2D.whiteTexture;
            _menuSetting.PointerCursorHotspot = new Vector2(1, 1);
            _host = new GameObject("Cursor test");
            var host = _host.AddComponent<DebugMenuSystem>();
            typeof(DebugMenuSystem).GetField("_setting", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(host, _menuSetting);
        }

        private static void AssertGroupCursor(Group group, Texture2D texture, Vector2 hotspot)
        {
            foreach (var name in new[] { "group-toggle-container", "group-toggle-button" })
            {
                var header = group.VisualElement.Q(className: name);
                Assert.That(header.panel, Is.Not.Null);
                Assert.That(header.style.cursor.value.texture, Is.SameAs(texture), name);
                Assert.That(header.style.cursor.value.hotspot, Is.EqualTo(hotspot), name);
            }
        }

        [Test]
        public void GroupCursor_UsesSceneSettingsForGroupsCreatedBeforeAndAfterRegistration()
        {
            var menu = new MenuBar();
            var panel = menu.AddPanel(new Panel("Tools"));
            var early = panel.AddGroup("Before");
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out _), Is.False);

            CreateCursorHost();
            _menuSetting.StartHidden = true;
            DebugMenuSystem.SetContentMenu(menu);
            DebugMenuSystem.Open();
            var late = panel.AddGroup("After");

            AssertGroupCursor(early, _menuSetting.PointerCursorTexture, _menuSetting.PointerCursorHotspot);
            AssertGroupCursor(late, _menuSetting.PointerCursorTexture, _menuSetting.PointerCursorHotspot);
        }

        [Test]
        public void GroupCursor_ReattachingUsesCurrentSettingsAndClearsPreviousCursor()
        {
            CreateCursorHost();
            DebugMenuSystem.Open();
            var menu = new MenuBar();
            var group = menu.AddPanel(new Panel("Tools")).AddGroup("Options");
            DebugMenuSystem.SetGlobalMenu(menu);
            AssertGroupCursor(group, Texture2D.whiteTexture, Vector2.one);

            DebugMenuSystem.ClearGlobalMenu();
            _menuSetting.PointerCursorTexture = Texture2D.blackTexture;
            _menuSetting.PointerCursorHotspot = Vector2.right;
            DebugMenuSystem.SetGlobalMenu(menu);
            AssertGroupCursor(group, Texture2D.blackTexture, Vector2.right);

            DebugMenuSystem.ClearGlobalMenu();
            _menuSetting.PointerCursorTexture = null;
            DebugMenuSystem.SetGlobalMenu(menu);
            AssertGroupCursor(group, null, Vector2.zero);
        }

        [Test]
        public void QueriesBeforeInitialization_DoNotCreateHost()
        {
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.False);
            Assert.That(root, Is.Null);
            Assert.That(DebugMenuSystem.TryGetSetting(out var setting), Is.False);
            Assert.That(setting, Is.Null);
            Assert.That(Object.FindAnyObjectByType<DebugMenuSystem>() == null, Is.True);
        }

        [UnityTest]
        public IEnumerator Open_CreatesOnlyTheDefaultGlobalBarUntilContentIsRegistered()
        {
            DebugMenuSystem.Open();
            _host = Object.FindAnyObjectByType<DebugMenuSystem>().gameObject;
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            var global = DebugMenuSystem.GlobalMenu;
            Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
            Assert.That(global, Is.InstanceOf<MenuBar>());
            Assert.That(global.VisualElement.childCount, Is.Zero);
            yield return null;
            yield return null;
            var bottom = root.Q(className: "bottom-bar");
            Assert.That(bottom.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(bottom.Contains(global.VisualElement), Is.True);
            Assert.That(root.Q(className: "screen-menu-container").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Q(className: "menu-hide").worldBound.width, Is.Positive);
            DebugMenuSystem.Close();
            Assert.That(bottom.style.display.value, Is.EqualTo(DisplayStyle.None));
            DebugMenuSystem.Open();
            Assert.That(DebugMenuSystem.GlobalMenu, Is.SameAs(global));
            Assert.That(bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void Initialize_ReusesSceneHostAndDoesNotDuplicateContainers()
        {
            _host = new GameObject("Scene host");
            _host.AddComponent<DebugMenuSystem>();
            DebugMenuSystem.Initialize();
            var document = _host.GetComponent<UIDocument>();
            var theme = Resources.Load<ThemeStyleSheet>("ggw/DebugMenu/DebugMenuTheme");
            Assert.That(theme, Is.Not.Null);
            Assert.That(document.panelSettings.themeStyleSheet, Is.SameAs(theme));

            DebugMenuSystem.Initialize();
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(root, Is.SameAs(document.rootVisualElement));
            Assert.That(root.pickingMode, Is.EqualTo(PickingMode.Ignore));
            foreach (var name in new[] { "screen-menu-container", "panel-container", "global-menu-container" })
            {
                var matches = root.Query(className: name).ToList();
                Assert.That(matches, Has.Count.EqualTo(1), name);
                Assert.That(matches[0].pickingMode, Is.EqualTo(PickingMode.Ignore), name);
            }
        }

        [UnityTest]
        public IEnumerator ReactivatingHost_RestoresBothBarsAndOpenPanelWithoutDuplicates()
        {
            _host = new GameObject("Scene host");
            _host.AddComponent<DebugMenuSystem>();
            var menu = new MenuBar();
            var panel = menu.AddPanel(new Panel("Tools"));
            DebugMenuSystem.SetContentMenu(menu);
            DebugMenuSystem.Open();
            menu.TogglePanel(panel);
            var global = DebugMenuSystem.GlobalMenu;
            var document = _host.GetComponent<UIDocument>();
            var settings = document.panelSettings;
            DebugMenuSystem.BeginNavigation();
            yield return null;

            for (int i = 0; i < 2; i++)
            {
                _host.SetActive(false);
                yield return null;
                _host.SetActive(true);
                yield return null;

                var root = document.rootVisualElement;
                Assert.That(DebugMenuSystem.IsOpen, Is.True);
                Assert.That(document.panelSettings, Is.SameAs(settings));
                Assert.That(root.Contains(menu.VisualElement), Is.True);
                Assert.That(root.Contains(global.VisualElement), Is.True);
                Assert.That(root.Contains(panel.VisualElement), Is.True);
                Assert.That(root.Query(className: "menu-hide").ToList(), Has.Count.EqualTo(1));
                Assert.That(panel.IsVisible, Is.True);
                Assert.That(DebugMenuSystem.IsNavigating, Is.False);
            }

            menu.TogglePanel(panel);
            Assert.That(panel.IsVisible, Is.False);
            DebugMenuSystem.BeginNavigation();
            Assert.That(DebugMenuSystem.IsNavigating, Is.True);
        }

        [UnityTest]
        public IEnumerator ReactivatingHiddenHost_RestoresTriggerOnExistingDocument()
        {
            _host = new GameObject("Custom document");
            var document = _host.AddComponent<UIDocument>();
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ggw/DebugMenu/DebugMenuTheme");
            document.panelSettings = _settings;
            _host.AddComponent<DebugMenuSystem>();
            DebugMenuSystem.Initialize();
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap);
            DebugMenuSystem.Close();

            _host.SetActive(false);
            yield return null;
            _host.SetActive(true);
            yield return null;

            var root = document.rootVisualElement;
            Assert.That(document.panelSettings, Is.SameAs(_settings));
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Assert.That(root.Query(className: "menu-trigger").ToList(), Has.Count.EqualTo(1));
            DebugMenuSystem.Open();
            Assert.That(root.Q(className: "menu-trigger"), Is.Null);
            Assert.That(root.Contains(DebugMenuSystem.GlobalMenu.VisualElement), Is.True);
        }

        [UnityTest]
        public IEnumerator ExistingDocument_PreservesCallerOwnedPanelSettings()
        {
            _host = new GameObject("Custom document");
            var document = _host.AddComponent<UIDocument>();
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ggw/DebugMenu/DebugMenuTheme");
            _settings.sortingOrder = 42;
            document.panelSettings = _settings;
            _host.AddComponent<DebugMenuSystem>();

            DebugMenuSystem.Initialize();
            Assert.That(document.panelSettings, Is.SameAs(_settings));
            Assert.That(_settings.sortingOrder, Is.EqualTo(42));
            Object.Destroy(_host);
            yield return null;
            yield return null;
            Assert.That(_settings != null, Is.True);
        }

        [UnityTest]
        public IEnumerator UnloadingScene_ReleasesGeneratedSettingsAndRestoresDefaultGlobalBar()
        {
            _scene = SceneManager.CreateScene("DebugMenu lifecycle test");
            _host = new GameObject("Temporary scene host");
            SceneManager.MoveGameObjectToScene(_host, _scene);
            _host.AddComponent<DebugMenuSystem>();
            DebugMenuSystem.Initialize();
            var document = _host.GetComponent<UIDocument>();
            var originalRoot = document.rootVisualElement;
            var settings = document.panelSettings;
            var global = DebugMenuSystem.GlobalMenu;
            Assert.That(global.VisualElement.childCount, Is.Zero);
            global.AddButton("Always", null);
            Assert.That(settings != null, Is.True);

            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return null;
            Assert.That(settings == null, Is.True, "Runtime-created PanelSettings should be destroyed.");
            _host = Object.FindAnyObjectByType<DebugMenuSystem>().gameObject;
            Assert.That(DebugMenuSystem.GlobalMenu, Is.SameAs(global));
            Assert.That(global.FindItem("Always"), Is.Not.Null);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var newRoot), Is.True);
            Assert.That(newRoot, Is.Not.SameAs(originalRoot));
            Assert.That(newRoot.Contains(global.VisualElement), Is.True);
        }

        [UnityTest]
        public IEnumerator FontFallbackAndReset_PreserveCallerOwnedFont()
        {
            _host = new GameObject("Font test host");
            _host.AddComponent<DebugMenuSystem>();
            DebugMenuSystem.Initialize();
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            // 参照の保持と解放を検証するため、グリフ生成や組み込みフォントには依存しない。
            var font = ScriptableObject.CreateInstance<FontAsset>();
            Assert.That(font, Is.Not.Null);
            try
            {
                DebugMenuSystem.SetFont(font);
                Assert.That(root.style.unityFontDefinition.value.fontAsset, Is.SameAs(font));
                Assert.That(DebugMenuSystem.TrySetSystemFont(), Is.False);
                Assert.That(root.style.unityFontDefinition.value.fontAsset, Is.SameAs(font));

                DebugMenuSystem.SetFont(null);
                Assert.That(root.style.unityFontDefinition.value.fontAsset, Is.Null);
                yield return null;
                Assert.That(font != null, Is.True);
            }
            finally
            {
                if (font != null) Object.Destroy(font);
            }
        }

        [Test]
        public void WithoutSceneHost_CreatesPersistentHostAndSeparatesMenuBars()
        {
            var screen = new MenuBar();
            var global = new MenuBar();
            DebugMenuSystem.ShowScreenMenu(screen);
            _host = Object.FindAnyObjectByType<DebugMenuSystem>().gameObject;
            DebugMenuSystem.ShowGlobalMenu(global);

            Assert.That(_host.scene, Is.Not.EqualTo(SceneManager.GetActiveScene()));
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out var root), Is.True);
            Assert.That(screen.VisualElement.parent, Is.SameAs(root.Q(className: "screen-menu-container")));
            Assert.That(global.VisualElement.parent, Is.SameAs(root.Q(className: "global-menu-container")));
        }
    }
}
