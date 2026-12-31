using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    /// <summary>左下に固定し、メニュー全体を閉じる。</summary>
    internal sealed class MenuHideButton : UnityEngine.UIElements.Button
    {
        internal MenuHideButton() : base(DebugMenuSystem.Close)
        {
            name = "HideMenu";
            tooltip = "Close debug menu";
            AddToClassList("menu-control");
            AddToClassList("menu-hide");
            generateVisualContent += DrawIcon;
        }

        private void DrawIcon(MeshGenerationContext context)
        {
            var pen = context.painter2D;
            var center = contentRect.center;
            var diagonal = new Vector2(6f, 6f);
            var opposite = new Vector2(6f, -6f);
            pen.strokeColor = resolvedStyle.color;
            pen.lineWidth = 2.2f;
            pen.lineCap = LineCap.Round;
            pen.BeginPath();
            pen.MoveTo(center - diagonal);
            pen.LineTo(center + diagonal);
            pen.MoveTo(center - opposite);
            pen.LineTo(center + opposite);
            pen.Stroke();
        }
    }
}
