using NUnit.Framework;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class PanelTests : MenuTestFixture
    {
        [Test]
        public void TogglePanel_OpensAndClosesRegisteredPanel()
        {
            var panel = Menu.AddPanel(new Panel("Tools"));
            AssertVisible(panel, false);

            Menu.TogglePanel(panel);
            AssertVisible(panel, true);
            Menu.TogglePanel(panel);
            AssertVisible(panel, false);
        }

        [Test]
        public void AddPanel_TwiceKeepsSingleButtonAndPreservesOpenPanel()
        {
            var panel = OpenPanel();
            var button = Menu.FindItem("Tools");
            Menu.AddPanel(panel);
            DebugMenuSystem.RegisterPanel(panel);

            Assert.That(Menu.FindItem("Tools"), Is.SameAs(button));
            Assert.That(Menu.VisualElement.childCount, Is.EqualTo(1));
            Assert.That(panel.VisualElement.parent.childCount, Is.EqualTo(1));
            AssertVisible(panel, true);
        }

        [Test]
        public void OpeningGlobalPanel_ClosesScreenPanelAndViceVersa()
        {
            var screenPanel = OpenPanel();
            var global = new MenuBar();
            DebugMenuSystem.ShowGlobalMenu(global);
            var globalPanel = global.AddPanel(new Panel("Global"));

            global.TogglePanel(globalPanel);
            AssertVisible(screenPanel, false);
            AssertVisible(globalPanel, true);

            Menu.TogglePanel(screenPanel);
            AssertVisible(screenPanel, true);
            AssertVisible(globalPanel, false);
        }

        [Test]
        public void RemovePanel_DetachesButtonAndPanelAndAllowsReregistration()
        {
            var panel = OpenPanel();
            var button = Menu.FindItem("Tools");
            Menu.RemovePanel(panel);
            Menu.RemovePanel(panel);
            Menu.TogglePanel(panel);

            AssertVisible(panel, false);
            Assert.That(panel.VisualElement.parent, Is.Null);
            Assert.That(button.VisualElement.parent, Is.Null);
            Assert.That(Menu.FindItem("Tools"), Is.Null);

            Menu.AddPanel(panel);
            Click(Menu.FindItem("Tools").VisualElement);
            AssertVisible(panel, true);
        }

        [Test]
        public void UnregisteredPanel_CannotBeToggledOrRemovedByAnotherMenu()
        {
            var panel = OpenPanel();
            var otherMenu = new MenuBar();
            otherMenu.TogglePanel(panel);
            otherMenu.RemovePanel(panel);

            AssertVisible(panel, true);
            Assert.That(Root.Contains(panel.VisualElement), Is.True);
        }

        [Test]
        public void PanelButtonAndShortcut_ShareToggleState()
        {
            var panel = Menu.AddPanel(new Panel("Tools"));
            var button = Menu.FindItem("Tools").VisualElement;

            Click(button);
            AssertVisible(panel, true);
            Menu.TogglePanel(panel);
            AssertVisible(panel, false);
            Menu.TogglePanel(panel);
            Click(button);
            AssertVisible(panel, false);
        }

        [Test]
        public void ChildPanel_BackReturnsToParentAndCloseDismissesIt()
        {
            DebugMenuSystem.BeginNavigation();
            var parent = OpenPanel();
            var child = new Panel("Details");
            parent.AddChildPanel("More", child);
            Assert.That(child.ParentPanel, Is.SameAs(parent));
            AssertVisible(child, false);

            Click(parent.VisualElement.Q("More"));
            AssertVisible(parent, false);
            AssertVisible(child, true);
            Submit(child.VisualElement.Q("BackButton"));
            AssertVisible(parent, true);
            AssertVisible(child, false);

            Click(parent.VisualElement.Q("More"));
            Submit(child.VisualElement.Q("CloseButton"));
            AssertVisible(parent, false);
            AssertVisible(child, false);
        }

        private static void AssertVisible(Panel panel, bool expected)
        {
            Assert.That(panel.IsVisible, Is.EqualTo(expected), panel.Name);
            Assert.That(panel.VisualElement.style.display.value,
                Is.EqualTo(expected ? DisplayStyle.Flex : DisplayStyle.None), panel.Name);
        }
    }
}
