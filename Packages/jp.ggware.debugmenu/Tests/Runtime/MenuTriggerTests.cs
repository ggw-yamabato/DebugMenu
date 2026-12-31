using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class MenuTriggerTests : MenuTestFixture
    {
        [SetUp]
        public void UseTestGesture()
        {
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.TripleTap);
        }

        private VisualElement Trigger => Root.Q(className: "menu-trigger");
        private VisualElement Top => Root.Q(className: "screen-menu-container");
        private VisualElement Bottom => Root.Q(className: "global-menu-container");

        [UnityTest]
        public IEnumerator EmptyGlobalBar_ClosesAndReopensWithoutContent()
        {
            var panel = OpenPanel();
            yield return null;
            yield return null;
            DebugMenuSystem.ClearContentMenu();
            yield return null;
            var hide = Root.Q(className: "menu-hide");
            Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
            Assert.That(DebugMenuSystem.GlobalMenu.VisualElement.childCount, Is.Zero);
            Assert.That(Top.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(hide.parent.worldBound.width, Is.EqualTo(Root.worldBound.width).Within(1));
            Assert.That(Bottom.worldBound.xMax, Is.EqualTo(Root.worldBound.xMax).Within(1));
            Assert.That(Root.panel.Pick(hide.worldBound.center), Is.SameAs(hide));
            Assert.That(hide.worldBound.xMin, Is.EqualTo(Root.worldBound.xMin).Within(1));
            Assert.That(hide.worldBound.yMax, Is.EqualTo(Root.worldBound.yMax).Within(1));
            Tap(hide, 1);
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
            Tap(hide);
            yield return null;
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Assert.That(panel.IsVisible, Is.False);
            Assert.That(hide.parent.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Tap(Trigger);
            Tap(Trigger);
            Tap(Trigger);
            yield return null;
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
            Assert.That(Root.Q(className: "menu-hide"), Is.SameAs(hide));
            Assert.That(hide.parent.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
        }

        [UnityTest]
        public IEnumerator SystemHide_StaysVisibleWithHiddenItemsAndBlocksInputDuringPopups()
        {
            var hide = Root.Q(className: "menu-hide");
            var bar = hide.parent;
            Menu.Hide();
            Assert.That(bar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            DebugMenuSystem.SetGlobalMenu(new MenuBar());
            Assert.That(bar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            DebugMenuSystem.SetGlobalMenu(new MenuBar());
            DebugMenuSystem.SetGlobalMenuVisible(false);
            Assert.That(bar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Menu.Show();
            DebugMenuSystem.ClearGlobalMenu();
            Assert.That(bar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Root.Query(className: "menu-hide").ToList(), Has.Count.EqualTo(1));
            yield return null;
            DebugMenuSystem.ShowAlert("Info", "Ready");
            yield return null;
            Assert.That(hide.enabledInHierarchy, Is.False);
            Assert.That(Root.panel.Pick(hide.worldBound.center), Is.Not.SameAs(hide));
            Submit(Root.Q(className: "popup-confirm"));
            Assert.That(hide.enabledInHierarchy, Is.True);
            DebugMenuSystem.ClearContentMenu();
            Assert.That(bar.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void Close_PreservesBarPreferencesAndUsesLatestScreenOnOpen()
        {
            var panel = OpenPanel();
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.SetGlobalMenuVisible(false);
            DebugMenuSystem.Close();

            Assert.That(panel.IsVisible, Is.False);
            Assert.That(panel.VisualElement.parent, Is.Null);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.None));
            var battle = new MenuBar();
            DebugMenuSystem.SetContentMenu(battle);
            var enemies = battle.AddPanel(new Panel("Enemies"));
            battle.TogglePanel(enemies);
            Assert.That(enemies.IsVisible, Is.False);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.None));

            DebugMenuSystem.Open();
            Assert.That(Trigger, Is.Null);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Top[0], Is.SameAs(battle.VisualElement));
            Assert.That(Bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(global.VisualElement.style.display.value, Is.EqualTo(DisplayStyle.None));
            battle.TogglePanel(enemies);
            Assert.That(enemies.IsVisible, Is.True);
            DebugMenuSystem.SetGlobalMenuVisible(true);
            Assert.That(Bottom[0], Is.SameAs(global.VisualElement));
        }

        [Test]
        public void OpenCloseAndToggle_NotifyOnlyOnTransitions()
        {
            int opened = 0, closed = 0;
            void OnOpen() => opened++;
            void OnClose() => closed++;
            DebugMenuSystem.OnOpened += OnOpen;
            DebugMenuSystem.OnClosed += OnClose;
            try
            {
                DebugMenuSystem.Close();
                DebugMenuSystem.Close();
                DebugMenuSystem.Toggle();
                DebugMenuSystem.Open();
                DebugMenuSystem.Toggle();
                Assert.That(opened, Is.EqualTo(1));
                Assert.That(closed, Is.EqualTo(2));
                Assert.That(DebugMenuSystem.IsOpen, Is.False);
                Assert.That(Root.Query(className: "menu-trigger").ToList(), Has.Count.EqualTo(1));
                DebugMenuSystem.ClearContentMenu();
                Assert.That(Trigger, Is.Not.Null);
            }
            finally
            {
                DebugMenuSystem.OnOpened -= OnOpen;
                DebugMenuSystem.OnClosed -= OnClose;
            }
        }

        [UnityTest]
        public IEnumerator TripleTap_PicksOnlyTheCornerAndReopensAfterClosing()
        {
            Menu.AddButton("Tools", null);
            DebugMenuSystem.SetGlobalMenu(new MenuBar());
            DebugMenuSystem.Close();
            yield return null;
            yield return null;
            Assert.That(Root.panel.Pick(Root.LocalToWorld(new Vector2(8, 8))), Is.SameAs(Trigger));
            Assert.That(Root.panel.Pick(Root.worldBound.center), Is.Not.SameAs(Trigger));

            Tap(Trigger);
            Tap(Trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Tap(Trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
            Assert.That(Trigger, Is.Null);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            DebugMenuSystem.Close();
            yield return null;
            Tap(Trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator DoubleTap_IgnoresSecondaryClicksAndResetsAfterDragOrTimeout()
        {
            DebugMenuSystem.Close();
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap, TriggerCorner.BottomRight);
            yield return null;
            yield return null;
            var trigger = Trigger;
            Assert.That(trigger.worldBound.xMax, Is.EqualTo(Root.worldBound.xMax).Within(1));
            Assert.That(trigger.worldBound.yMax, Is.EqualTo(Root.worldBound.yMax).Within(1));
            Tap(trigger, 1);
            Tap(trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Down(trigger);
            using (var drag = PointerMoveEvent.GetPooled(new Event
                { type = EventType.MouseDrag, mousePosition = trigger.worldBound.center + Vector2.left * 25 }))
                Send(trigger, drag);
            Up(trigger);
            Tap(trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            yield return new WaitForSecondsRealtime((DebugMenuSystem.Setting?.TapInterval ?? 0.4f) + 0.15f);
            Tap(trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);
            Tap(trigger);
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator LongPress_CancelsWhenDisabledAndWorksWhilePaused()
        {
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.LongPress);
            DebugMenuSystem.Close();
            yield return null;
            Down(Trigger);
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.Disabled);
            Assert.That(Trigger, Is.Null);
            yield return new WaitForSecondsRealtime((DebugMenuSystem.Setting?.LongPressSeconds ?? 0.6f) + 0.2f);
            Assert.That(DebugMenuSystem.IsOpen, Is.False);

            DebugMenuSystem.ConfigureTrigger(TriggerGesture.LongPress);
            yield return null;
            var speed = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                Down(Trigger);
                yield return new WaitForSecondsRealtime((DebugMenuSystem.Setting?.LongPressSeconds ?? 0.6f) + 0.2f);
                Assert.That(DebugMenuSystem.IsOpen, Is.True);
                Assert.That(Trigger, Is.Null);
            }
            finally
            {
                Time.timeScale = speed;
            }
        }

        [UnityTest]
        public IEnumerator Close_DismissesValuePopupAndReopensWithoutPanel()
        {
            var panel = OpenPanel();
            panel.AddValue("Speed", 0, 10, 5, null);
            yield return null;
            Tap(panel.VisualElement.Q(className: "value-display"));
            Assert.That(Root.Q(className: "value-input-overlay"), Is.Not.Null);
            DebugMenuSystem.Close();
            Assert.That(Root.Q(className: "value-input-overlay"), Is.Null);
            DebugMenuSystem.Open();
            Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator Close_DismissesInputFromDirectlyRegisteredPanel()
        {
            var panel = new Panel("Standalone");
            panel.AddValue("Count", 0, 10, 5, null);
            DebugMenuSystem.RegisterPanel(panel);
            DebugMenuSystem.ShowPanel(panel);
            yield return null;
            Tap(panel.VisualElement.Q(className: "value-display"));
            Assert.That(Root.Q(className: "value-input-overlay"), Is.Not.Null);
            DebugMenuSystem.Close();
            Assert.That(Root.Q(className: "value-input-overlay"), Is.Null);
            DebugMenuSystem.Open();
            Assert.That(panel.IsVisible, Is.False);
            DebugMenuSystem.ShowPanel(panel);
            Assert.That(panel.IsVisible, Is.True);
        }

        [Test]
        public void MobileOnly_SkipsGestureOnDesktopButAllowsExplicitOpen()
        {
            DebugMenuSystem.ConfigureTrigger(TriggerGesture.DoubleTap, mobileOnly: true);
            DebugMenuSystem.Close();
            Assert.That(Trigger != null, Is.EqualTo(Application.isMobilePlatform));
            DebugMenuSystem.Open();
            Assert.That(DebugMenuSystem.IsOpen, Is.True);
        }

        private static void Tap(VisualElement target, int button = 0)
        {
            Down(target, button);
            Up(target, button);
        }

        private static void Down(VisualElement target, int button = 0)
        {
            using var down = PointerDownEvent.GetPooled(new Event
                { type = EventType.MouseDown, button = button, mousePosition = target.worldBound.center });
            Send(target, down);
        }

        private static void Up(VisualElement target, int button = 0)
        {
            using var up = PointerUpEvent.GetPooled(new Event
                { type = EventType.MouseUp, button = button, mousePosition = target.worldBound.center });
            Send(target, up);
        }
    }
}
