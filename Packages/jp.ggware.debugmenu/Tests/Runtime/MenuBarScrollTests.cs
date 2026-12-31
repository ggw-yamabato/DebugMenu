using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ggw.DebugMenu.Tests
{
    public class MenuBarScrollTests : MenuTestFixture
    {
        private ScrollView Top => (ScrollView)Menu.VisualElement;
        private ScrollView Bottom => (ScrollView)DebugMenuSystem.GlobalMenu.VisualElement;
        private int _clicks;

        private IEnumerator PopulateBars()
        {
            Root.style.position = Position.Absolute;
            Root.style.width = 320;
            Root.style.height = 360;
            _clicks = 0;
            for (int i = 0; i < 12; i++)
            {
                Menu.AddButton($"Content {i}", _ => _clicks++);
                DebugMenuSystem.GlobalMenu.AddButton($"Global {i}", _ => _clicks++);
            }
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Drag_ScrollsOnlyTheSelectedBarAndDoesNotClick()
        {
            yield return PopulateBars();
            var hide = Root.Q("HideMenu");
            var original = hide.worldBound;
            Swipe(Top[2], -60, false);
            Assert.That(Top.scrollOffset.x, Is.EqualTo(60).Within(1));
            Assert.That(Bottom.scrollOffset, Is.EqualTo(Vector2.zero));
            Swipe(Bottom[2], -40, true);
            yield return null;

            Assert.That(Bottom.scrollOffset.x, Is.EqualTo(40).Within(1));
            Assert.That(Top.scrollOffset.x, Is.EqualTo(60).Within(1));
            Assert.That(hide.worldBound, Is.EqualTo(original));
            Assert.That(_clicks, Is.Zero);

            Swipe(Top[2], 2, false);
            Swipe(Bottom[2], 2, true);
            Assert.That(_clicks, Is.EqualTo(2));
            Swipe(Top[2], 80, false);
            Assert.That(Top.scrollOffset.x, Is.Zero);
            Assert.That(_clicks, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Navigation_ScrollsToTheLastItemAndBackToTheFirst()
        {
            yield return PopulateBars();
            DebugMenuSystem.BeginNavigation();
            yield return null;
            yield return null;
            Move(Vector2.left);
            yield return null;
            AssertVisibleAndFocused(Top, Top.childCount - 1);
            Move(Vector2.right);
            yield return null;
            AssertVisibleAndFocused(Top, 0);
            Move(Vector2.down);
            for (int i = 1; i < Bottom.childCount; i++) Move(Vector2.right);
            yield return null;
            AssertVisibleAndFocused(Bottom, Bottom.childCount - 1);
        }

        private void Move(Vector2 direction)
        {
            using var move = NavigationMoveEvent.GetPooled(direction);
            Send((VisualElement)Root.focusController.focusedElement, move);
        }

        private static void AssertVisibleAndFocused(ScrollView bar, int index)
        {
            var item = bar[index];
            Assert.That(bar.focusController.focusedElement, Is.SameAs(item));
            var viewport = bar.contentViewport.worldBound;
            Assert.That(item.worldBound.xMin, Is.GreaterThanOrEqualTo(viewport.xMin - 1));
            Assert.That(item.worldBound.xMax, Is.LessThanOrEqualTo(viewport.xMax + 1));
        }

        private static void Swipe(VisualElement item, float distance, bool touch)
        {
            var label = item.Q<UnityEngine.UIElements.Label>();
            Vector2 start = label.worldBound.center;
            var finger = new UnityEngine.Touch { fingerId = 0, position = start, phase = UnityEngine.TouchPhase.Began, tapCount = 1 };
            using (var down = touch ? PointerDownEvent.GetPooled(finger, EventModifiers.None)
                       : PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = start }))
                Send(label, down);

            finger.phase = UnityEngine.TouchPhase.Moved;
            finger.deltaPosition = Vector2.right * (distance / 2);
            for (int i = 0; i < 2; i++)
            {
                finger.position += finger.deltaPosition;
                using var move = touch ? PointerMoveEvent.GetPooled(finger, EventModifiers.None)
                    : PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = finger.position });
                Send(label, move);
            }

            finger.phase = UnityEngine.TouchPhase.Ended;
            using var up = touch ? PointerUpEvent.GetPooled(finger, EventModifiers.None)
                : PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = finger.position });
            Send(label, up);
        }
    }
}
