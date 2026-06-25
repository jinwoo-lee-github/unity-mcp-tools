using System;
using System.IO;

namespace UnityMcpTools.Editor
{
    internal static class AssetPathUtility
    {
        public static bool TryNormalizePrefabPath(string path, out string assetPath, out string error)
        {
            if (!TryNormalizeAssetPath(path, out assetPath, out error))
                return false;

            if (!assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                error = "Path must point to a .prefab asset.";
                return false;
            }

            return true;
        }

        public static bool TryNormalizeAssetPath(string path, out string assetPath, out string error)
        {
            assetPath = string.Empty;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Asset path is required.";
                return false;
            }

            var normalized = path.Replace('\\', '/').Trim();
            var projectRoot = Directory.GetCurrentDirectory().Replace('\\', '/').TrimEnd('/');

            if (Path.IsPathRooted(normalized))
            {
                var fullPath = Path.GetFullPath(normalized).Replace('\\', '/');
                if (!fullPath.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
                {
                    error = "Absolute paths must be inside the current Unity project.";
                    return false;
                }

                normalized = fullPath.Substring(projectRoot.Length + 1);
            }

            normalized = normalized.TrimStart('/');

            if (normalized.Contains("/../") ||
                normalized.StartsWith("../", StringComparison.Ordinal) ||
                normalized.EndsWith("/..", StringComparison.Ordinal))
            {
                error = "Asset path cannot navigate outside the project.";
                return false;
            }

            if (!normalized.StartsWith("Assets/", StringComparison.Ordinal) &&
                !normalized.StartsWith("Packages/", StringComparison.Ordinal))
            {
                error = "Asset path must start with Assets/ or Packages/.";
                return false;
            }

            assetPath = normalized;
            return true;
        }
    }
}
