using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityMcpTools.Editor
{
    internal static class PrefabHierarchyUtility
    {
        public static PrefabNode BuildNode(GameObject root, bool includeInactive, int maxDepth)
        {
            var depthLimit = maxDepth < 0 ? 64 : maxDepth;
            return BuildNode(root.transform, root.name, includeInactive, 0, depthLimit);
        }

        public static Transform FindTransformByPath(Transform root, string objectPath)
        {
            if (root == null)
                return null;

            if (string.IsNullOrWhiteSpace(objectPath))
                return root;

            var normalized = objectPath.Replace('\\', '/').Trim('/');
            if (string.IsNullOrEmpty(normalized) || normalized == root.name)
                return root;

            var parts = normalized.Split('/');
            var index = parts.Length > 0 && parts[0] == root.name ? 1 : 0;
            var current = root;

            for (var i = index; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i]))
                    continue;

                current = current.Find(parts[i]);
                if (current == null)
                    return null;
            }

            return current;
        }

        public static int CountMissingScripts(GameObject root)
        {
            if (root == null)
                return 0;

            var count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            foreach (Transform child in root.transform)
                count += CountMissingScripts(child.gameObject);

            return count;
        }

        public static int CountComponents(GameObject root)
        {
            if (root == null)
                return 0;

            var count = root.GetComponents<Component>().Length;
            foreach (Transform child in root.transform)
                count += CountComponents(child.gameObject);

            return count;
        }

        private static PrefabNode BuildNode(Transform transform, string path, bool includeInactive, int depth, int maxDepth)
        {
            var components = transform.GetComponents<Component>();
            var componentNames = new List<string>(components.Length);
            for (var i = 0; i < components.Length; i++)
                componentNames.Add(components[i] == null ? "MissingScript" : components[i].GetType().Name);

            var node = new PrefabNode
            {
                Name = transform.name,
                Path = path,
                ActiveSelf = transform.gameObject.activeSelf,
                ComponentTypes = componentNames,
                Children = new List<PrefabNode>(),
                Truncated = depth >= maxDepth
            };

            if (node.Truncated)
                return node;

            foreach (Transform child in transform)
            {
                if (!includeInactive && !child.gameObject.activeSelf)
                    continue;

                node.Children.Add(BuildNode(child, path + "/" + child.name, includeInactive, depth + 1, maxDepth));
            }

            return node;
        }
    }

    public sealed class PrefabNode
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public bool ActiveSelf { get; set; }
        public List<string> ComponentTypes { get; set; }
        public List<PrefabNode> Children { get; set; }
        public bool Truncated { get; set; }
    }
}
