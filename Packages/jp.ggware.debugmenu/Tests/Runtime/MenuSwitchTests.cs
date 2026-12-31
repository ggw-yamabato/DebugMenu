using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class MenuSwitchTests : MenuTestFixture
    {
        private VisualElement Top => Root.Q(className: "screen-menu-container");
        private VisualElement Bottom => Root.Q(className: "global-menu-container");
        private VisualElement Panels => Root.Q(className: "panel-container");

        [UnityTest]
        public IEnumerator EmptyContent_CollapsesUntilTheFirstItemAndAfterRemovingTheLast()
        {
            yield return null;
            yield return null;
            Assert.That(Top.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Panels.worldBound.yMin, Is.EqualTo(Root.worldBound.yMin).Within(1));
            var panel = Menu.AddPanel(new Panel("Options"));
            yield return null;
            Assert.That(Top.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Panels.worldBound.yMin, Is.GreaterThan(Root.worldBound.yMin));
            Menu.RemovePanel(panel);
            yield return null;
            Assert.That(Top.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Panels.worldBound.yMin, Is.EqualTo(Root.worldBound.yMin).Within(1));
            Menu.AddButton("Run", null);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void ReplacingContent_DetachesAllLevelsAndSupportsReusingMenu()
        {
            var parent = OpenPanel();
            var child = new Panel("Child");
            var nested = new Panel("Nested");
            child.AddChildPanel("Next", nested);
            parent.AddChildPanel("More", child);
            Click(parent.VisualElement.Q("More"));
            Click(child.VisualElement.Q("Next"));
            Assert.That(nested.IsVisible, Is.True);

            var battle = new MenuBar();
            var enemies = battle.AddPanel(new Panel("Enemies"));
            Assert.That(enemies.VisualElement.parent, Is.Null);
            DebugMenuSystem.SetContentMenu(battle);
            Assert.That(Top.childCount, Is.EqualTo(1));
            Assert.That(Top[0], Is.SameAs(battle.VisualElement));
            Assert.That(Menu.VisualElement.parent, Is.Null);
            Assert.That(Panels.childCount, Is.EqualTo(1));
            foreach (var old in new[] { parent, child, nested })
            {
                Assert.That(old.IsVisible, Is.False);
                Assert.That(old.VisualElement.parent, Is.Null);
            }

            battle.TogglePanel(enemies);
            Menu.TogglePanel(parent);
            DebugMenuSystem.ShowPanel(nested);
            DebugMenuSystem.ClearContentMenu(Menu);
            Assert.That(enemies.IsVisible, Is.True);
            Assert.That(DebugMenuSystem.ContentMenu, Is.SameAs(battle));

            DebugMenuSystem.SetContentMenu(Menu);
            Assert.That(enemies.IsVisible, Is.False);
            Assert.That(Panels.childCount, Is.EqualTo(3));
            Menu.TogglePanel(parent);
            Click(parent.VisualElement.Q("More"));
            Click(child.VisualElement.Q("Next"));
            Assert.That(nested.IsVisible, Is.True);
        }

        [Test]
        public void SwitchingAndClearingContent_LeavesGlobalPanelOpenAndUsable()
        {
            var global = new MenuBar();
            var log = global.AddPanel(new Panel("Log"));
            DebugMenuSystem.SetGlobalMenu(global);
            global.TogglePanel(log);

            for (int i = 0; i < 4; i++)
            {
                var menu = new MenuBar();
                menu.AddPanel(new Panel("Tools"));
                DebugMenuSystem.SetContentMenu(menu);
                Assert.That(log.IsVisible, Is.True);
                Assert.That(Panels.childCount, Is.EqualTo(2));
            }

            DebugMenuSystem.ClearContentMenu();
            DebugMenuSystem.ClearContentMenu();
            Assert.That(DebugMenuSystem.ContentMenu, Is.Null);
            Assert.That(Top.childCount, Is.Zero);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(Bottom[0], Is.SameAs(global.VisualElement));
            Assert.That(log.IsVisible, Is.True);
            Assert.That(Panels.childCount, Is.EqualTo(1));
            Click(global.FindItem("Log").VisualElement);
            Assert.That(log.IsVisible, Is.False);
        }

        [Test]
        public void HidingAndShowingEachBar_IsIndependentAndClosesItsPanels()
        {
            var tools = OpenPanel();
            var global = new MenuBar();
            var log = global.AddPanel(new Panel("Log"));
            DebugMenuSystem.SetGlobalMenu(global);

            DebugMenuSystem.SetContentMenuVisible(false);
            Menu.TogglePanel(tools);
            Assert.That(tools.IsVisible, Is.False);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(Bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            global.TogglePanel(log);
            DebugMenuSystem.SetContentMenuVisible(true);
            Assert.That(log.IsVisible, Is.True);
            Assert.That(Top.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            DebugMenuSystem.SetGlobalMenuVisible(false);
            Assert.That(log.IsVisible, Is.False);
            Assert.That(Bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(global.VisualElement.style.display.value, Is.EqualTo(DisplayStyle.None));
            Menu.TogglePanel(tools);
            DebugMenuSystem.SetGlobalMenuVisible(true);
            Assert.That(tools.IsVisible, Is.True);
            Assert.That(Bottom.childCount, Is.EqualTo(1));
            Assert.That(Panels.childCount, Is.EqualTo(2));
        }

        [Test]
        public void LegacyShowMethods_ReplaceOnlyTheirOwnBar()
        {
            var global = new MenuBar();
            var oldPanel = global.AddPanel(new Panel("Old"));
            DebugMenuSystem.ShowGlobalMenu(global);
            global.TogglePanel(oldPanel);
            DebugMenuSystem.ShowScreenMenu(new MenuBar());
            Assert.That(Top.childCount, Is.EqualTo(1));
            Assert.That(oldPanel.IsVisible, Is.True);

            var replacement = new MenuBar();
            DebugMenuSystem.ShowGlobalMenu(replacement);
            Assert.That(Bottom.childCount, Is.EqualTo(1));
            Assert.That(Bottom[0], Is.SameAs(replacement.VisualElement));
            Assert.That(oldPanel.VisualElement.parent, Is.Null);
            Assert.That(oldPanel.IsVisible, Is.False);
            DebugMenuSystem.ClearGlobalMenu();
            Assert.That(Bottom.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Bottom.childCount, Is.EqualTo(1));
            Assert.That(Bottom[0], Is.SameAs(DebugMenuSystem.GlobalMenu.VisualElement));
            Assert.That(Bottom[0].childCount, Is.Zero);
            Assert.That(replacement.VisualElement.parent, Is.Null);
            Assert.That(Top.childCount, Is.EqualTo(1));
        }

        [Test]
        public void ReassigningSameMenu_DoesNotCloseItsPanelOrDuplicateButtons()
        {
            var panel = OpenPanel();
            DebugMenuSystem.SetContentMenu(Menu);
            DebugMenuSystem.ShowScreenMenu(Menu);

            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Top.childCount, Is.EqualTo(1));
            Assert.That(Menu.VisualElement.childCount, Is.EqualTo(1));
            Assert.That(Panels.childCount, Is.EqualTo(1));
        }

        [Test]
        public void ReusingOneBarInBothSlots_LeavesCurrentMenusIntact()
        {
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);
            Assert.Throws<System.ArgumentException>(() => DebugMenuSystem.SetContentMenu(global));
            Assert.Throws<System.ArgumentException>(() => DebugMenuSystem.SetGlobalMenu(Menu));
            Assert.That(Top[0], Is.SameAs(Menu.VisualElement));
            Assert.That(Bottom[0], Is.SameAs(global.VisualElement));
        }

        [Test]
        public void AddingChildToActiveBar_FailsWithoutChangingNavigation()
        {
            DebugMenuSystem.BeginNavigation();
            var parent = OpenPanel();
            var child = new Panel("Child");
            parent.AddChildPanel("More", child);
            var global = new MenuBar();
            DebugMenuSystem.SetGlobalMenu(global);

            Assert.Throws<System.InvalidOperationException>(() => global.AddPanel(child));
            Assert.That(global.FindItem("Child"), Is.Null);
            Assert.That(Panels.childCount, Is.EqualTo(2));
            Click(parent.VisualElement.Q("More"));
            Assert.That(child.IsVisible, Is.True);
            Submit(child.VisualElement.Q("BackButton"));
            Assert.That(parent.IsVisible, Is.True);
        }

        [Test]
        public void DetachedBar_KeepsPanelUntilExplicitlyRemoved()
        {
            var parent = OpenPanel();
            var global = new MenuBar();
            var tools = global.AddPanel(new Panel("Global Tools"));
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.ClearGlobalMenu();

            Assert.Throws<System.InvalidOperationException>(() => parent.AddChildPanel("More", tools));
            Assert.That(tools.ParentPanel, Is.Null);
            Assert.That(parent.VisualElement.Q("More"), Is.Null);

            global.RemovePanel(tools);
            parent.AddChildPanel("More", tools);
            Click(parent.VisualElement.Q("More"));
            Assert.That(tools.IsVisible, Is.True);
        }

        [Test]
        public void SharedRoot_KeepsChildrenUntilBothBarsAreCleared()
        {
            var parent = OpenPanel();
            var child = new Panel("Child");
            parent.AddChildPanel("More", child);
            var global = new MenuBar();
            global.AddPanel(parent);
            DebugMenuSystem.SetGlobalMenu(global);
            Click(parent.VisualElement.Q("More"));

            DebugMenuSystem.ClearContentMenu();
            Assert.That(child.IsVisible, Is.True);
            Assert.That(Panels.childCount, Is.EqualTo(2));
            DebugMenuSystem.ClearGlobalMenu();
            Assert.That(Panels.childCount, Is.Zero);
            Assert.That(child.IsVisible, Is.False);
        }

        [Test]
        public void SharedPanel_RemainsRegisteredUntilLastMenuIsCleared()
        {
            var panel = OpenPanel();
            var global = new MenuBar();
            global.AddPanel(panel);
            DebugMenuSystem.SetGlobalMenu(global);
            DebugMenuSystem.ClearContentMenu();
            Assert.That(panel.IsVisible, Is.True);
            Assert.That(Panels.childCount, Is.EqualTo(1));
            DebugMenuSystem.ClearGlobalMenu();
            Assert.That(panel.VisualElement.parent, Is.Null);
            Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator ClearingContent_RemovesOpenValuePopupFromRoot()
        {
            var value = new Value("Speed", 0f, 1f, 0.5f);
            OpenPanel().AddItem(value);
            yield return null;
            var display = value.VisualElement.Q(className: "value-display");
            var center = display.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = center }))
                Send(display, down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = center }))
                Send(display, up);
            Assert.That(Root.Q(className: "value-input-overlay"), Is.Not.Null);

            DebugMenuSystem.ClearContentMenu();

            Assert.That(Root.Q(className: "value-input-overlay"), Is.Null);
        }
    }
}
