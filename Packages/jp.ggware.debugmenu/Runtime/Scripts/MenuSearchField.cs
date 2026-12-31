using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>パネルとコンボボックスで共通の検索欄。</summary>
    internal sealed class MenuSearchField : TextField
    {
        internal MenuSearchField(string placeholder)
        {
            AddToClassList("menu-control");
            AddToClassList("menu-search");
            textEdition.placeholder = placeholder;
            textEdition.hidePlaceholderOnFocus = false;
            // アイコンを入力欄に直接描画し、左端をタップしても文字を入力できるようにする。
            generateVisualContent += DrawSearchIcon;
        }

        private void DrawSearchIcon(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var center = new Vector2(12f, contentRect.center.y - 1.5f);
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = 1.6f;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.Arc(center, 4.5f, Angle.Degrees(0), Angle.Degrees(360));
            painter.Stroke();
            painter.BeginPath();
            painter.MoveTo(center + Vector2.one * 3.2f);
            painter.LineTo(center + Vector2.one * 7.5f);
            painter.Stroke();
        }
    }
}
