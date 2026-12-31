using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class PanelWidthTests : MenuTestFixture
    {
        private Panel OpenAt(int width)
        {
            Root.style.position = Position.Absolute;
            Root.style.width = width;
            Root.style.height = 360;
            return OpenPanel();
        }

        private static void Drag(VisualElement handle, float delta, int button = 0)
        {
            var pos = handle.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = pos, button = button }))
                Send(handle, down);
            pos.x += delta;
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = pos, button = button }))
                Send(handle, move);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = pos, button = button }))
                Send(handle, up);
        }

        [UnityTest]
        public IEnumerator AutoWidth_FollowsVisibleItemsAndFitsTheScreen()
        {
            var panel = OpenAt(720);
            var view = panel.VisualElement;
            panel.AddButton("Save", null);
            var label = panel.AddButton(new string('W', 32), null).VisualElement.Q<UnityEngine.UIElements.Label>();
            yield return null;
            yield return null;
            float expanded = view.layout.width;
            Assert.That(expanded, Is.InRange(250f, 719f));
            Assert.That(label.isElided, Is.False);

            var filter = view.Q<TextField>(className: "panel-filter-field");
            filter.value = "Save";
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(240).Within(1));
            filter.value = "";
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(expanded).Within(1));

            label.text = new string('W', 200);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(720).Within(1));
            label.text = "OK";
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(240).Within(1));
        }

        [UnityTest]
        public IEnumerator Drag_OverridesOnlyThisPanelUntilDoubleClick()
        {
            var panel = OpenAt(1000);
            var view = panel.VisualElement;
            var handle = view.Q(className: "panel-resize");
            var child = new Panel("Child");
            panel.AddChildPanel("Open", child);
            for (int i = 0; i < 30; i++) panel.AddButton($"Item {i}", null);
            yield return null;
            yield return null;
            var scroll = view.Q<ScrollView>();
            Assert.That(handle.worldBound.xMin, Is.GreaterThanOrEqualTo(scroll.worldBound.xMax - 0.5f));
            Assert.That(Root.panel.Pick(handle.worldBound.center), Is.SameAs(handle));
            Drag(handle, 90, 1);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(240).Within(1));
            Drag(handle, 90);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(330).Within(1));
            Assert.That(scroll.scrollOffset.y, Is.Zero);
            DebugMenuSystem.ShowPanel(child);
            yield return null;
            Assert.That(child.VisualElement.layout.width, Is.EqualTo(240).Within(1));
            DebugMenuSystem.ShowPanel(panel);
            panel.AddButton(new string('W', 200), null);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(330).Within(1));

            Drag(handle, 0);
            Drag(handle, 0);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(1000).Within(1));
        }

        [UnityTest]
        public IEnumerator DoubleTap_RestoresAutoWidthWithoutNativeClickCount()
        {
            var view = OpenAt(1280).VisualElement;
            var handle = view.Q(className: "panel-resize");
            yield return null;
            yield return null;
            Drag(handle, 80);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(320).Within(1));

            for (int i = 0; i < 2; i++)
            {
                var touch = new Touch { fingerId = 0, position = handle.worldBound.center, phase = TouchPhase.Began, tapCount = 1 };
                using (var down = PointerDownEvent.GetPooled(touch, EventModifiers.None)) Send(handle, down);
                touch.phase = TouchPhase.Ended;
                using (var up = PointerUpEvent.GetPooled(touch, EventModifiers.None)) Send(handle, up);
            }
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(240).Within(1));
        }

        [UnityTest]
        public IEnumerator Drag_ClampsToAvailableSpaceAndRestoresWidthAfterResize()
        {
            var view = OpenAt(1000).VisualElement;
            var handle = view.Q(className: "panel-resize");
            yield return null;
            yield return null;
            Drag(handle, -800);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(200).Within(1));
            Drag(handle, 1200);
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(1000).Within(1));
            Root.style.width = 180;
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(180).Within(1));
            Root.style.width = 1250;
            yield return null;
            Assert.That(view.layout.width, Is.EqualTo(1000).Within(1));
        }
    }
}
