#nullable enable

using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
#endif

namespace T3Framework.Runtime.Extensions
{
	public static class CameraExtension
	{
		public static bool ContainsScreenPoint(this Camera camera, Vector3 screenPoint)
		{
			var normalizedScreenPoint = new Vector2(screenPoint.x / Screen.width, screenPoint.y / Screen.height);
			return camera.rect.Contains(normalizedScreenPoint);
		}

		public static bool ContainsMousePoint(this Camera camera)
		{
			if (Mouse.current is null) return false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
			var hwnd = GetActiveWindow();
			if (hwnd == IntPtr.Zero) return false;
			if (!GetCursorPos(out var point) || !ScreenToClient(hwnd, ref point) || !GetClientRect(hwnd, out var rect))
			{
				return false;
			}

			if (point.X < rect.Left || point.X >= rect.Right || point.Y < rect.Top || point.Y >= rect.Bottom)
			{
				return false;
			}

			var screenPoint = new Vector3(point.X, rect.Bottom - point.Y, 0);
			return camera.ContainsScreenPoint(screenPoint);
#else
			var mousePosition = Mouse.current.position.ReadValue();
			return camera.ContainsScreenPoint(mousePosition);
#endif
		}

		public static bool ScreenToWorldPoint
			(this Camera camera, Plane plane, Vector3 screenPoint, out Vector3 worldPoint)
		{
			Ray ray = camera.ScreenPointToRay(screenPoint);
			if (plane.Raycast(ray, out var distanceToPlane))
			{
				worldPoint = ray.GetPoint(distanceToPlane);
				return true;
			}

			worldPoint = Vector3.zero;
			return false;
		}

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
		[StructLayout(LayoutKind.Sequential)]
		private struct WinPoint
		{
			public int X;
			public int Y;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct WinRect
		{
			public int Left;
			public int Top;
			public int Right;
			public int Bottom;
		}

		[DllImport("user32.dll")]
		private static extern IntPtr GetActiveWindow();

		[DllImport("user32.dll")]
		private static extern bool GetCursorPos(out WinPoint point);

		[DllImport("user32.dll")]
		private static extern bool ScreenToClient(IntPtr hWnd, ref WinPoint point);

		[DllImport("user32.dll")]
		private static extern bool GetClientRect(IntPtr hWnd, out WinRect rect);
#endif
	}
}