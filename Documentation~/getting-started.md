# Getting Started

## Add the package

Install this repository through Unity Package Manager as a Git package:

```txt
https://github.com/jinwoo-lee-github/unity-mcp-tools.git
```

Or add it to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.sorigames.unity-mcp-tools": "https://github.com/jinwoo-lee-github/unity-mcp-tools.git"
  }
}
```

The package depends on `com.unity.ai.assistant`, which provides the Unity MCP bridge and tool registry APIs. If Unity does not resolve it automatically, install Unity AI Assistant first.

## Enable Unity MCP

Open Unity Assistant settings and make sure MCP is enabled. After Unity reloads scripts, the tools in this package are discovered automatically by the Unity MCP tool registry. If a tool is listed but disabled, enable it in MCP settings.

## Recommended first call

After adding scripts or changing assets, call:

```text
WaitForEditorIdle
```

Use a timeout of 60 seconds and a stable idle window of 500 milliseconds for normal automation.

## Safe prefab editing flow

1. Call `UnityMcpTools_InspectPrefab` with the prefab path.
2. Choose the target object path from the returned hierarchy.
3. Call `UnityMcpTools_SetRectTransformPreset` with a named preset.
4. Call `WaitForEditorIdle`.
5. Call `UnityMcpTools_ValidatePrefab`.

This keeps prefab edits explicit and reviewable.
