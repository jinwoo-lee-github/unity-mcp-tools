using System;
using Unity.AI.MCP.Editor.ToolRegistry;
using UnityEditor;
using UnityEngine;

namespace UnityMcpTools.Editor
{
    public sealed class InspectPrefabParams
    {
        [McpDescription("Assets/ or Packages/ path to the prefab asset.", Required = true)]
        public string PrefabPath { get; set; }

        [McpDescription("Whether inactive child objects should be included.")]
        public bool IncludeInactive { get; set; } = true;

        [McpDescription("Maximum hierarchy depth to return. Use -1 for the package default depth limit.")]
        public int MaxDepth { get; set; } = 64;
    }

    public sealed class ValidatePrefabParams
    {
        [McpDescription("Assets/ or Packages/ path to the prefab asset.", Required = true)]
        public string PrefabPath { get; set; }
    }

    public sealed class SetRectTransformPresetParams
    {
        [McpDescription("Assets/ or Packages/ path to the prefab asset.", Required = true)]
        public string PrefabPath { get; set; }

        [McpDescription("Slash-separated object path inside the prefab. Empty targets the prefab root.")]
        public string ObjectPath { get; set; } = string.Empty;

        [McpDescription("Named anchor preset to apply.", Required = true, EnumType = typeof(AnchorPreset))]
        public string Preset { get; set; } = "MiddleCenter";

        [McpDescription("Optional anchored X position. Leave null to keep the current value.")]
        public float? X { get; set; }

        [McpDescription("Optional anchored Y position. Leave null to keep the current value.")]
        public float? Y { get; set; }

        [McpDescription("Optional RectTransform sizeDelta X. Leave null to keep the current value.")]
        public float? Width { get; set; }

        [McpDescription("Optional RectTransform sizeDelta Y. Leave null to keep the current value.")]
        public float? Height { get; set; }
    }

    public static class PrefabMcpTools
    {
        [McpTool(
            "UnityMcpTools_InspectPrefab",
            "Returns a prefab hierarchy, component list, and basic diagnostics.",
            "Inspect Prefab",
            Groups = new[] { "assets", "prefab", "ui" })]
        public static object InspectPrefab(InspectPrefabParams parameters)
        {
            if (parameters == null)
                parameters = new InspectPrefabParams();

            if (!AssetPathUtility.TryNormalizePrefabPath(parameters.PrefabPath, out var prefabPath, out var error))
                return Failure(error, parameters.PrefabPath);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return Failure("Prefab was not found.", prefabPath);

            var maxDepth = parameters.MaxDepth < 0 ? 64 : parameters.MaxDepth;
            var hierarchy = PrefabHierarchyUtility.BuildNode(prefab, parameters.IncludeInactive, maxDepth);

            return new
            {
                success = true,
                message = "Prefab inspected.",
                prefabPath,
                rootName = prefab.name,
                includeInactive = parameters.IncludeInactive,
                maxDepth,
                componentCount = PrefabHierarchyUtility.CountComponents(prefab),
                missingScriptCount = PrefabHierarchyUtility.CountMissingScripts(prefab),
                hierarchy
            };
        }

        [McpTool(
            "UnityMcpTools_ValidatePrefab",
            "Validates that a prefab exists and reports missing script diagnostics.",
            "Validate Prefab",
            Groups = new[] { "assets", "prefab", "validation" })]
        public static object ValidatePrefab(ValidatePrefabParams parameters)
        {
            if (parameters == null)
                parameters = new ValidatePrefabParams();

            if (!AssetPathUtility.TryNormalizePrefabPath(parameters.PrefabPath, out var prefabPath, out var error))
                return Failure(error, parameters.PrefabPath);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return Failure("Prefab was not found.", prefabPath);

            var missingScriptCount = PrefabHierarchyUtility.CountMissingScripts(prefab);

            return new
            {
                success = missingScriptCount == 0,
                message = missingScriptCount == 0
                    ? "Prefab validation passed."
                    : "Prefab contains missing scripts.",
                prefabPath,
                rootName = prefab.name,
                componentCount = PrefabHierarchyUtility.CountComponents(prefab),
                missingScriptCount
            };
        }

        [McpTool(
            "UnityMcpTools_SetRectTransformPreset",
            "Applies a named RectTransform anchor preset and optional position or size values to an object inside a prefab.",
            "Set RectTransform Preset",
            Groups = new[] { "assets", "prefab", "ui" })]
        public static object SetRectTransformPreset(SetRectTransformPresetParams parameters)
        {
            if (parameters == null)
                parameters = new SetRectTransformPresetParams();

            if (!AssetPathUtility.TryNormalizePrefabPath(parameters.PrefabPath, out var prefabPath, out var error))
                return Failure(error, parameters.PrefabPath);

            if (!RectTransformPresetUtility.TryParse(parameters.Preset, out var preset, out error))
                return Failure(error, prefabPath);

            GameObject prefabRoot = null;

            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot == null)
                    return Failure("Prefab contents could not be loaded.", prefabPath);

                var target = PrefabHierarchyUtility.FindTransformByPath(prefabRoot.transform, parameters.ObjectPath);
                if (target == null)
                    return Failure("Object path was not found inside the prefab.", prefabPath);

                var rectTransform = target.GetComponent<RectTransform>();
                if (rectTransform == null)
                    return Failure("Target object does not have a RectTransform component.", prefabPath);

                var before = RectTransformPresetUtility.Capture(rectTransform);

                RectTransformPresetUtility.Apply(rectTransform, preset);
                ApplyOptionalValues(rectTransform, parameters);

                var after = RectTransformPresetUtility.Capture(rectTransform);
                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                AssetDatabase.ImportAsset(prefabPath);

                var saved = savedPrefab != null;
                return new
                {
                    success = saved,
                    message = saved ? "RectTransform preset applied." : "RectTransform preset was applied in memory, but prefab save failed.",
                    prefabPath,
                    objectPath = string.IsNullOrWhiteSpace(parameters.ObjectPath) ? prefabRoot.name : parameters.ObjectPath,
                    targetName = target.name,
                    preset = preset.ToString(),
                    before,
                    after
                };
            }
            catch (Exception exception)
            {
                return Failure(exception.Message, prefabPath);
            }
            finally
            {
                if (prefabRoot != null)
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ApplyOptionalValues(RectTransform rectTransform, SetRectTransformPresetParams parameters)
        {
            if (parameters.X.HasValue || parameters.Y.HasValue)
            {
                var position = rectTransform.anchoredPosition;
                if (parameters.X.HasValue)
                    position.x = parameters.X.Value;
                if (parameters.Y.HasValue)
                    position.y = parameters.Y.Value;
                rectTransform.anchoredPosition = position;
            }

            if (parameters.Width.HasValue || parameters.Height.HasValue)
            {
                var size = rectTransform.sizeDelta;
                if (parameters.Width.HasValue)
                    size.x = parameters.Width.Value;
                if (parameters.Height.HasValue)
                    size.y = parameters.Height.Value;
                rectTransform.sizeDelta = size;
            }
        }

        private static object Failure(string message, string path)
        {
            return new
            {
                success = false,
                message,
                path
            };
        }
    }
}
