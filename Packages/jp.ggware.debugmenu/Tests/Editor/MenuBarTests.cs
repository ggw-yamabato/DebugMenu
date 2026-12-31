using NUnit.Framework;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class MenuBarTests
    {
        [Test]
        public void AddButton_RegistersButtonByNameAndAttachesItToMenu()
        {
            var menu = new MenuBar();
            var button = menu.AddButton("Run", _ => { });

            Assert.That(menu.FindItem("Run"), Is.SameAs(button));
            Assert.That(button.VisualElement.parent, Is.SameAs(menu.VisualElement));
        }

        [Test]
        public void FindItem_UsesCurrentNameAndReturnsNullForMissingItem()
        {
            var menu = new MenuBar();
            menu.AddButton("Run", null);
            var pause = menu.AddButton("Pause", null);
            pause.Name = "Stop";

            Assert.That(menu.FindItem("Stop"), Is.SameAs(pause));
            Assert.That(menu.FindItem("Pause"), Is.Null);
            Assert.That(pause.Label, Is.EqualTo("Pause"));
        }

        [Test]
        public void AddPanel_RejectsChildBeforeMenuIsAttached()
        {
            var menu = new MenuBar();
            var parent = new Panel("Tools");
            var child = new Panel("Network");
            parent.AddChildPanel("Open", child);

            Assert.Throws<System.InvalidOperationException>(() => menu.AddPanel(child));
            Assert.That(menu.VisualElement.childCount, Is.Zero);
            Assert.That(child.ParentPanel, Is.SameAs(parent));
        }

        [Test]
        public void AddChildPanel_RequiresRemovalFromEveryBarAndIgnoresDuplicateOperations()
        {
            var first = new MenuBar();
            var second = new MenuBar();
            var panel = first.AddPanel(new Panel("Network"));
            first.AddPanel(panel);
            second.AddPanel(panel);
            var parent = new Panel("Tools");

            first.RemovePanel(panel);
            first.RemovePanel(panel);
            second.Hide();
            Assert.Throws<System.InvalidOperationException>(() => parent.AddChildPanel("Open", panel));
            Assert.That(panel.ParentPanel, Is.Null);

            second.RemovePanel(panel);
            parent.AddChildPanel("Open", panel);
            Assert.That(panel.ParentPanel, Is.SameAs(parent));
        }

        [Test]
        public void HideAndShow_PreserveRegisteredItems()
        {
            var menu = new MenuBar();
            var button = menu.AddButton("Run", null);

            menu.Hide();
            Assert.That(menu.VisualElement.style.display.value, Is.EqualTo(DisplayStyle.None));
            menu.Show();

            Assert.That(menu.VisualElement.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(menu.FindItem("Run"), Is.SameAs(button));
            Assert.That(button.VisualElement.parent, Is.SameAs(menu.VisualElement));
        }
    }
}
