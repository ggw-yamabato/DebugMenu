using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ggw.DebugMenu
{
    // 頂点色で描き、ダイアログを開くたびにテクスチャを生成しない。
    internal static class ColorGradients
    {
        internal static VisualElement Swatch(Func<Color> readColor)
        {
            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("color-swatch");
            swatch.generateVisualContent += ctx => Checker(ctx, swatch.contentRect, readColor(), false);
            return swatch;
        }

        internal static void Plane(MeshGenerationContext ctx, Rect rect, float hue)
        {
            var pure = Color.HSVToRGB(hue, 1, 1);
            // 三角形の対角で明度がずれないよう、白から純色までを細い帯に分割する。
            const int count = 48;
            var mesh = ctx.Allocate(count * 4, count * 6);
            for (int i = 0; i < count; i++)
            {
                float a = (float)i / count, b = (float)(i + 1) / count;
                var band = Rect.MinMaxRect(rect.x + rect.width * a, rect.y, rect.x + rect.width * b, rect.yMax);
                Quad(mesh, i, band, Color.Lerp(Color.white, pure, a), Color.Lerp(Color.white, pure, b),
                    Color.black, Color.black);
            }
        }

        internal static void Ramp(MeshGenerationContext ctx, Rect rect, Func<float, Color> sample, int count = 1)
        {
            var mesh = ctx.Allocate(count * 4, count * 6);
            for (int i = 0; i < count; i++)
            {
                float a = (float)i / count, b = (float)(i + 1) / count;
                var band = Rect.MinMaxRect(rect.x + rect.width * a, rect.y, rect.x + rect.width * b, rect.yMax);
                Color left = sample(a), right = sample(b);
                Quad(mesh, i, band, left, right, right, left);
            }
        }

        internal static void Checker(MeshGenerationContext ctx, Rect rect, Color color, bool fade)
        {
            int columns = Mathf.Clamp(Mathf.CeilToInt(rect.width / 6), 1, 128);
            int rows = Mathf.Clamp(Mathf.CeilToInt(rect.height / 6), 1, 16);
            var mesh = ctx.Allocate(columns * rows * 4, columns * rows * 6);
            float width = rect.width / columns, height = rect.height / rows;
            float alpha = color.a;
            color.a = 1;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                float shade = (x + y) % 2 == 0 ? 0.72f : 0.46f;
                var background = new Color(shade, shade, shade);
                var left = Color.Lerp(background, color, fade ? (float)x / columns : alpha);
                var right = Color.Lerp(background, color, fade ? (float)(x + 1) / columns : alpha);
                var cell = new Rect(rect.x + x * width, rect.y + y * height, width, height);
                Quad(mesh, y * columns + x, cell, left, right, right, left);
            }
        }

        private static void Quad(MeshWriteData mesh, int index, Rect rect, Color tl, Color tr, Color br, Color bl)
        {
            WriteVertex(mesh, rect.xMin, rect.yMin, tl);
            WriteVertex(mesh, rect.xMax, rect.yMin, tr);
            WriteVertex(mesh, rect.xMax, rect.yMax, br);
            WriteVertex(mesh, rect.xMin, rect.yMax, bl);
            int start = index * 4;
            mesh.SetNextIndex((ushort)start);
            mesh.SetNextIndex((ushort)(start + 1));
            mesh.SetNextIndex((ushort)(start + 2));
            mesh.SetNextIndex((ushort)start);
            mesh.SetNextIndex((ushort)(start + 2));
            mesh.SetNextIndex((ushort)(start + 3));
        }

        private static void WriteVertex(MeshWriteData mesh, float x, float y, Color color) =>
            mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = color });
    }
}
