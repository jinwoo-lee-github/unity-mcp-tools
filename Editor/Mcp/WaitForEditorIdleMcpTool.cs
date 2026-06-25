using System;
using System.Threading.Tasks;
using Unity.AI.MCP.Editor.ToolRegistry;
using UnityEditor;

namespace UnityMcpTools.Editor
{
    public sealed class WaitForEditorIdleParams
    {
        [McpDescription("Timeout in seconds before returning failure.")]
        public double TimeoutSeconds { get; set; } = 60.0;

        [McpDescription("How long Unity must stay idle before the tool returns success.")]
        public int StableMilliseconds { get; set; } = 500;

        [McpDescription("Optional Assets/ or Packages/ asset path to verify after Unity becomes idle.")]
        public string AssetPath { get; set; } = string.Empty;
    }

    [McpTool(
        "WaitForEditorIdle",
        "Waits until Unity finishes asset updates and script compilation.",
        "Wait For Editor Idle",
        Groups = new[] { "editor", "assets", "automation" },
        EnabledByDefault = true)]
    public sealed class WaitForEditorIdleMcpTool : IUnityMcpTool<WaitForEditorIdleParams>
    {
        private const double DefaultTimeoutSeconds = 60.0;
        private const int DefaultStableMilliseconds = 500;

        public Task<object> ExecuteAsync(WaitForEditorIdleParams parameters)
        {
            if (parameters == null)
                parameters = new WaitForEditorIdleParams();

            var timeoutSeconds = parameters.TimeoutSeconds > 0.0
                ? parameters.TimeoutSeconds
                : DefaultTimeoutSeconds;
            var stableMilliseconds = parameters.StableMilliseconds > 0
                ? parameters.StableMilliseconds
                : DefaultStableMilliseconds;

            var startedAt = EditorApplication.timeSinceStartup;
            double? stableStartedAt = null;
            var completion = new TaskCompletionSource<object>();

            void Complete(bool timedOut)
            {
                EditorApplication.update -= Tick;

                var elapsedSeconds = EditorApplication.timeSinceStartup - startedAt;
                var assetPath = NormalizeAssetPath(parameters.AssetPath);
                var hasAssetPath = !string.IsNullOrEmpty(assetPath);
                var assetGuid = hasAssetPath ? AssetDatabase.AssetPathToGUID(assetPath) : string.Empty;
                var assetExists = !hasAssetPath || !string.IsNullOrEmpty(assetGuid);
                var success = !timedOut && assetExists;

                completion.TrySetResult(new
                {
                    success,
                    message = BuildMessage(success, timedOut, hasAssetPath, assetExists),
                    timedOut,
                    elapsedSeconds = Math.Round(elapsedSeconds, 3),
                    stableMilliseconds,
                    isUpdating = EditorApplication.isUpdating,
                    isCompiling = EditorApplication.isCompiling,
                    assetPath,
                    assetExists = hasAssetPath ? assetExists : (bool?)null,
                    assetGuid = string.IsNullOrEmpty(assetGuid) ? null : assetGuid
                });
            }

            void Tick()
            {
                try
                {
                    var now = EditorApplication.timeSinceStartup;
                    if (now - startedAt >= timeoutSeconds)
                    {
                        Complete(true);
                        return;
                    }

                    if (EditorApplication.isUpdating || EditorApplication.isCompiling)
                    {
                        stableStartedAt = null;
                        return;
                    }

                    if (!stableStartedAt.HasValue)
                        stableStartedAt = now;

                    if ((now - stableStartedAt.Value) * 1000.0 >= stableMilliseconds)
                        Complete(false);
                }
                catch (Exception exception)
                {
                    EditorApplication.update -= Tick;
                    completion.TrySetResult(new
                    {
                        success = false,
                        message = exception.Message,
                        timedOut = false,
                        elapsedSeconds = Math.Round(EditorApplication.timeSinceStartup - startedAt, 3),
                        stableMilliseconds,
                        isUpdating = EditorApplication.isUpdating,
                        isCompiling = EditorApplication.isCompiling
                    });
                }
            }

            EditorApplication.update += Tick;
            Tick();
            return completion.Task;
        }

        private static string NormalizeAssetPath(string assetPath)
        {
            return string.IsNullOrWhiteSpace(assetPath)
                ? string.Empty
                : assetPath.Replace('\\', '/').Trim();
        }

        private static string BuildMessage(bool success, bool timedOut, bool hasAssetPath, bool assetExists)
        {
            if (success)
                return "Unity editor is idle.";
            if (timedOut)
                return "Timed out waiting for Unity editor to become idle.";
            if (hasAssetPath && !assetExists)
                return "Unity editor is idle, but the requested asset path was not found.";

            return "Unity editor is not ready.";
        }
    }
}
