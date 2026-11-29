using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace SearchEverything
{
    // Shared NGUI layout helpers for placing a search box around existing panel widgets.
    internal static class UiPlace
    {
        internal const int Gap = 8;
        // used for backpack / container margins (top, title gap, column edge)
        internal const int Margin = 10;

        internal static float ScaleTo(Transform space, Transform guide)
        {
            if (space == null || guide == null)
                return 1f;
            float parentScale = space.lossyScale.x;
            if (parentScale <= 0.00001f)
                return 1f;
            float k = guide.lossyScale.x / parentScale;
            return k > 0.00001f ? k : 1f;
        }

        internal static bool TryGetRect(Transform t, Transform space, out Rect rect)
        {
            rect = new Rect();
            if (t == null || space == null)
                return false;
            var bounds = NGUIMath.CalculateAbsoluteWidgetBounds(t);
            if (bounds.size.sqrMagnitude <= 0f)
                return false;
            var a = space.InverseTransformPoint(bounds.min);
            var b = space.InverseTransformPoint(bounds.max);
            float xMin = Mathf.Min(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y);
            float xMax = Mathf.Max(a.x, b.x);
            float yMax = Mathf.Max(a.y, b.y);
            rect = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
            return true;
        }

        internal static bool TryAdd(Transform t, Transform space, List<Rect> dest)
        {
            if (t == null || !t.gameObject.activeInHierarchy || !TryGetRect(t, space, out var rect))
                return false;
            dest.Add(rect);
            return true;
        }

        internal static Rect Union(Rect a, Rect b)
        {
            float xMin = Mathf.Min(a.xMin, b.xMin);
            float yMin = Mathf.Min(a.yMin, b.yMin);
            float xMax = Mathf.Max(a.xMax, b.xMax);
            float yMax = Mathf.Max(a.yMax, b.yMax);
            return new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        internal static bool UnionAll(List<Rect> parts, out Rect union)
        {
            union = new Rect();
            if (parts == null || parts.Count == 0)
                return false;
            union = parts[0];
            for (int i = 1; i < parts.Count; i++)
                union = Union(union, parts[i]);
            return true;
        }

        internal static bool Fits(Rect box, List<Rect> obstacles, Transform space)
        {
            if (obstacles != null)
            {
                foreach (var obstacle in obstacles)
                {
                    if (box.xMin < obstacle.xMax && box.xMax > obstacle.xMin && box.yMin < obstacle.yMax && box.yMax > obstacle.yMin)
                        return false;
                }
            }

            var camera = UICamera.mainCamera;
            if (camera != null && space != null)
            {
                var low = camera.WorldToViewportPoint(space.TransformPoint(new Vector3(box.xMin, box.yMin, 0f)));
                var high = camera.WorldToViewportPoint(space.TransformPoint(new Vector3(box.xMax, box.yMax, 0f)));
                if (low.x < 0.01f || low.y < 0.01f || high.x > 0.99f || high.y > 0.99f)
                    return false;
            }
            return true;
        }

        // the visible UI area in the search box parent's local space
        internal static bool TryGetViewport(Transform space, out Rect view)
        {
            view = new Rect();
            var camera = UICamera.mainCamera;
            if (camera == null || space == null)
                return false;

            float z = camera.WorldToViewportPoint(space.position).z;
            var a = space.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(0f, 0f, z)));
            var b = space.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1f, 1f, z)));
            float xMin = Mathf.Min(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y);
            float xMax = Mathf.Max(a.x, b.x);
            float yMax = Mathf.Max(a.y, b.y);
            view = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
            return view.width > 1f && view.height > 1f;
        }

        // the printed text of a label, so we can line up with a word rather than the widget's padding
        internal static bool TryGetLabelText(UILabel label, Transform space, out Rect rect)
        {
            rect = new Rect();
            if (label == null || !label.gameObject.activeInHierarchy || !TryGetRect(label.transform, space, out var widget))
                return false;

            float textW = widget.width;
            float textH = widget.height;
            try
            {
                var printed = label.printedSize;
                if (printed.x > 1f)
                    textW = printed.x;
                if (printed.y > 1f)
                    textH = printed.y;
            }
            catch { }

            int xAlign = 0;
            try
            {
                var alignment = label.alignment;
                if (alignment == NGUIText.Alignment.Left)
                    xAlign = -1;
                else if (alignment == NGUIText.Alignment.Right)
                    xAlign = 1;
            }
            catch { }

            int yAlign = 0;
            try
            {
                var pivot = label.pivot;
                if (pivot == UIWidget.Pivot.TopLeft || pivot == UIWidget.Pivot.Top || pivot == UIWidget.Pivot.TopRight)
                    yAlign = 1;
                else if (pivot == UIWidget.Pivot.BottomLeft || pivot == UIWidget.Pivot.Bottom || pivot == UIWidget.Pivot.BottomRight)
                    yAlign = -1;
            }
            catch { }

            float xMin = xAlign < 0 ? widget.xMin : xAlign > 0 ? widget.xMax - textW : widget.center.x - textW * 0.5f;
            float yMin = yAlign < 0 ? widget.yMin : yAlign > 0 ? widget.yMax - textH : widget.center.y - textH * 0.5f;
            rect = new Rect(xMin, yMin, textW, textH);
            return true;
        }

        internal static string Describe(Rect r) => $"[x {r.xMin:0.#}..{r.xMax:0.#}, y {r.yMin:0.#}..{r.yMax:0.#}]";
    }
}
