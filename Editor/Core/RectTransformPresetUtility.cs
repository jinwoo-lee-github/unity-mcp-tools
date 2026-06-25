using System;
using UnityEngine;

namespace UnityMcpTools.Editor
{
    public enum AnchorPreset
    {
        MiddleCenter,
        TopCenter,
        BottomCenter,
        LeftMiddle,
        RightMiddle,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        StretchFull,
        StretchHorizontalTop,
        StretchHorizontalBottom,
        StretchVerticalLeft,
        StretchVerticalRight
    }

    internal static class RectTransformPresetUtility
    {
        public static bool TryParse(string value, out AnchorPreset preset, out string error)
        {
            error = string.Empty;
            preset = AnchorPreset.MiddleCenter;

            if (string.IsNullOrWhiteSpace(value))
            {
                error = "Preset is required.";
                return false;
            }

            if (Enum.TryParse(value, true, out preset))
                return true;

            var normalized = value.Replace("_", string.Empty)
                .Replace("-", string.Empty)
                .Replace(" ", string.Empty)
                .ToLowerInvariant();

            switch (normalized)
            {
                case "middlecenter":
                case "centermiddle":
                    preset = AnchorPreset.MiddleCenter;
                    return true;
                case "topcenter":
                case "centertop":
                    preset = AnchorPreset.TopCenter;
                    return true;
                case "bottomcenter":
                case "centerbottom":
                    preset = AnchorPreset.BottomCenter;
                    return true;
                case "leftmiddle":
                case "middleleft":
                    preset = AnchorPreset.LeftMiddle;
                    return true;
                case "rightmiddle":
                case "middleright":
                    preset = AnchorPreset.RightMiddle;
                    return true;
                case "stretch":
                case "stretchfull":
                case "fullstretch":
                    preset = AnchorPreset.StretchFull;
                    return true;
            }

            error = "Unsupported preset. Supported presets: " + GetSupportedPresets();
            return false;
        }

        public static void Apply(RectTransform rectTransform, AnchorPreset preset)
        {
            switch (preset)
            {
                case AnchorPreset.MiddleCenter:
                    Set(rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f);
                    break;
                case AnchorPreset.TopCenter:
                    Set(rectTransform, 0.5f, 1f, 0.5f, 1f, 0.5f, 1f);
                    break;
                case AnchorPreset.BottomCenter:
                    Set(rectTransform, 0.5f, 0f, 0.5f, 0f, 0.5f, 0f);
                    break;
                case AnchorPreset.LeftMiddle:
                    Set(rectTransform, 0f, 0.5f, 0f, 0.5f, 0f, 0.5f);
                    break;
                case AnchorPreset.RightMiddle:
                    Set(rectTransform, 1f, 0.5f, 1f, 0.5f, 1f, 0.5f);
                    break;
                case AnchorPreset.TopLeft:
                    Set(rectTransform, 0f, 1f, 0f, 1f, 0f, 1f);
                    break;
                case AnchorPreset.TopRight:
                    Set(rectTransform, 1f, 1f, 1f, 1f, 1f, 1f);
                    break;
                case AnchorPreset.BottomLeft:
                    Set(rectTransform, 0f, 0f, 0f, 0f, 0f, 0f);
                    break;
                case AnchorPreset.BottomRight:
                    Set(rectTransform, 1f, 0f, 1f, 0f, 1f, 0f);
                    break;
                case AnchorPreset.StretchFull:
                    Set(rectTransform, 0f, 0f, 1f, 1f, 0.5f, 0.5f);
                    break;
                case AnchorPreset.StretchHorizontalTop:
                    Set(rectTransform, 0f, 1f, 1f, 1f, 0.5f, 1f);
                    break;
                case AnchorPreset.StretchHorizontalBottom:
                    Set(rectTransform, 0f, 0f, 1f, 0f, 0.5f, 0f);
                    break;
                case AnchorPreset.StretchVerticalLeft:
                    Set(rectTransform, 0f, 0f, 0f, 1f, 0f, 0.5f);
                    break;
                case AnchorPreset.StretchVerticalRight:
                    Set(rectTransform, 1f, 0f, 1f, 1f, 1f, 0.5f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException("preset", preset, null);
            }
        }

        public static RectTransformState Capture(RectTransform rectTransform)
        {
            return new RectTransformState
            {
                AnchorMinX = rectTransform.anchorMin.x,
                AnchorMinY = rectTransform.anchorMin.y,
                AnchorMaxX = rectTransform.anchorMax.x,
                AnchorMaxY = rectTransform.anchorMax.y,
                PivotX = rectTransform.pivot.x,
                PivotY = rectTransform.pivot.y,
                AnchoredPositionX = rectTransform.anchoredPosition.x,
                AnchoredPositionY = rectTransform.anchoredPosition.y,
                SizeDeltaX = rectTransform.sizeDelta.x,
                SizeDeltaY = rectTransform.sizeDelta.y
            };
        }

        public static string GetSupportedPresets()
        {
            return string.Join(", ", Enum.GetNames(typeof(AnchorPreset)));
        }

        private static void Set(
            RectTransform rectTransform,
            float anchorMinX,
            float anchorMinY,
            float anchorMaxX,
            float anchorMaxY,
            float pivotX,
            float pivotY)
        {
            rectTransform.anchorMin = new Vector2(anchorMinX, anchorMinY);
            rectTransform.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
            rectTransform.pivot = new Vector2(pivotX, pivotY);
        }
    }

    public sealed class RectTransformState
    {
        public float AnchorMinX { get; set; }
        public float AnchorMinY { get; set; }
        public float AnchorMaxX { get; set; }
        public float AnchorMaxY { get; set; }
        public float PivotX { get; set; }
        public float PivotY { get; set; }
        public float AnchoredPositionX { get; set; }
        public float AnchoredPositionY { get; set; }
        public float SizeDeltaX { get; set; }
        public float SizeDeltaY { get; set; }
    }
}
