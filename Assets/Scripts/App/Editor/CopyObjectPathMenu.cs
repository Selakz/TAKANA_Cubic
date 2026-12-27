#nullable enable
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace App.Editor
{
	public static class CopyObjectPathMenu
	{
		[MenuItem("GameObject/Copy Object Path", false, 49)]
		private static void CopyObjectPath(MenuCommand command)
		{
			var selectedObjects = Selection.gameObjects;
			if (selectedObjects.Length > 1)
			{
				if (command.context is GameObject contextObject && contextObject != selectedObjects[0])
				{
					return;
				}

				List<string> paths = new(selectedObjects.Length);
				foreach (var go in selectedObjects)
				{
					paths.Add(GetObjectPath(go));
				}

				string multiPath = string.Join("\n", paths);
				EditorGUIUtility.systemCopyBuffer = multiPath;
				Debug.Log($"Copied {paths.Count} object paths:\n{multiPath}");
				return;
			}

			var target = command.context as GameObject ?? Selection.activeGameObject;
			if (target == null) return;

			string path = GetObjectPath(target);
			EditorGUIUtility.systemCopyBuffer = path;
			Debug.Log($"Copied object path: {path}", target);

			static string GetObjectPath(GameObject go)
			{
				List<string> names = new();
				for (Transform? current = go.transform; current != null; current = current.parent)
				{
					names.Add(current.name);
				}

				names.Reverse();
				return string.Join("/", names);
			}
		}

		[MenuItem("GameObject/Copy Object Path", true)]
		private static bool ValidateCopyObjectPath()
		{
			return Selection.activeGameObject != null;
		}
	}
}

#endif