using NUnit.Framework;
using UnityEngine.UIElements;
using TextLabel = UnityEngine.UIElements.Label;

namespace ggw.DebugMenu.Tests
{
    public class PanelContentTests
    {
        [Test]
        public void PreparingNextScreen_DoesNotCreateAHostOrAttachPanels()
        {
            var menu = new MenuBar();
            var parent = menu.AddPanel(new Panel("Tools"));
            var child = new Panel("Details");
            parent.AddChildPanel("More", child);

            Assert.That(parent.VisualElement.parent, Is.Null);
            Assert.That(child.VisualElement.parent, Is.Null);
            Assert.That(DebugMenuSystem.TryGetRootVisualElement(out _), Is.False);
        }

        [Test]
        public void AddChildPanel_RejectsCyclesBeforeRegistration()
        {
            var parent = new Panel("Root");
            var child = new Panel("Child");
            parent.AddChildPanel("More", child);

            Assert.Throws<System.InvalidOperationException>(() => child.AddChildPanel("Loop", parent));
            Assert.That(parent.ParentPanel, Is.Null);
            Assert.That(child.ParentPanel, Is.SameAs(parent));
        }

        [Test]
        public void Panel_PreservesTitleAndItemOrderInScrollView()
        {
            var panel = new Panel("設定");
            var label = new Label("速度");
            panel.AddItem(label);
            panel.AddSeparator();
            var button = panel.AddButton("リセット", null);

            Assert.That(panel.VisualElement.Q<TextLabel>("Title").text, Is.EqualTo("設定"));
            var content = panel.VisualElement.Q<ScrollView>().Q("ScrollViewContent");
            Assert.That(content.childCount, Is.EqualTo(3));
            Assert.That(content[0], Is.SameAs(label.VisualElement));
            Assert.That(content[1].ClassListContains("separator"), Is.True);
            Assert.That(content[2], Is.SameAs(button.VisualElement));
        }

        [Test]
        public void Group_AddsItemsToInitiallyCollapsedContent()
        {
            var panel = new Panel("Tools");
            var group = panel.AddGroup("Options");
            var check = group.AddCheckBox("Enabled", true, null);
            var content = group.VisualElement.Q(className: "group-content-container");

            Assert.That(content.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(check.VisualElement.parent, Is.SameAs(content));
            Assert.That(check.IsChecked, Is.True);
            check.Text = "Active";
            Assert.That(((Toggle)check.VisualElement).text, Is.EqualTo("Active"));
        }
    }
}
