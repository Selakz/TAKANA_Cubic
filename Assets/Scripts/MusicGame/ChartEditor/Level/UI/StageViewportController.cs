#nullable enable

using System;
using DynamicPanels;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using UnityEngine;
using UnityEngine.UI;

namespace MusicGame.ChartEditor.Level.UI
{
	public class StageViewportController : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private Camera playfieldCamera = default!;
		[SerializeField] private Canvas rootCanvas = default!;
		[SerializeField] private RectTransform cameraViewport = default!;
		[SerializeField] private RectTransform? timingBlocks;
		[SerializeField] private RectTransform letterboxTop = default!;
		[SerializeField] private RectTransform letterboxBottom = default!;
		[SerializeField] private RectTransform letterboxLeft = default!;
		[SerializeField] private RectTransform letterboxRight = default!;
		[SerializeField] private float timingBlockWidth = 50f;
		[SerializeField] private float targetAspect = 16f / 9f;
		[SerializeField] private bool syncPanelTransparency = true;

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => syncPanelTransparency
			? new IEventRegistrar[]
			{
				CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
					handler => PanelNotificationCenter.OnActiveTabChanged += handler,
					handler => PanelNotificationCenter.OnActiveTabChanged -= handler,
					_ => SyncPanelTransparency())
			}
			: Array.Empty<IEventRegistrar>();

		// Private
		private RectTransform rectTransform = default!;
		private readonly Vector3[] worldCorners = new Vector3[4];
		private Vector2 lastPanelSize = new(-1f, -1f);

		private Panel? transparentPanel;
		private Image? transparentRootImage;
		private Image? transparentContentImage;

		// Defined Functions
		private void SyncPanelTransparency()
		{
			if (!syncPanelTransparency) return;
			var tab = PanelUtils.GetAssociatedTab(rectTransform);
			var currentPanel = tab != null ? tab.Panel : null;
			if (currentPanel == transparentPanel) return;

			RestorePanelTransparency();
			if (currentPanel == null) return;

			transparentPanel = currentPanel;
			transparentRootImage = currentPanel.GetComponent<Image>();
			var contentTransform = currentPanel.transform.Find("Content");
			transparentContentImage = contentTransform != null ? contentTransform.GetComponent<Image>() : null;

			if (transparentRootImage != null) transparentRootImage.enabled = false;
			if (transparentContentImage != null) transparentContentImage.enabled = false;
		}

		private void RestorePanelTransparency()
		{
			if (!syncPanelTransparency) return;
			if (transparentRootImage != null) transparentRootImage.enabled = true;
			if (transparentContentImage != null) transparentContentImage.enabled = true;
			transparentPanel = null;
			transparentRootImage = null;
			transparentContentImage = null;
		}

		private void SyncViewportAndCamera(bool force)
		{
			var panelSize = rectTransform.rect.size;
			if (force || panelSize != lastPanelSize)
			{
				lastPanelSize = panelSize;
				ApplyLayout(panelSize);
			}

			if (Screen.width <= 0 || Screen.height <= 0) return;

			Camera? uiCamera = rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
				? rootCanvas.worldCamera
				: null;

			cameraViewport.GetWorldCorners(worldCorners);
			Vector2 minScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCorners[0]);
			Vector2 maxScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCorners[2]);

			float xMin = Mathf.Clamp01(minScreen.x / Screen.width);
			float yMin = Mathf.Clamp01(minScreen.y / Screen.height);
			float xMax = Mathf.Clamp01(maxScreen.x / Screen.width);
			float yMax = Mathf.Clamp01(maxScreen.y / Screen.height);
			Rect targetRect = new(xMin, yMin, Mathf.Max(0f, xMax - xMin), Mathf.Max(0f, yMax - yMin));

			if (force || !RectApproximately(targetRect, playfieldCamera.rect))
			{
				playfieldCamera.rect = targetRect;
			}

			return;

			void ApplyLayout(Vector2 size)
			{
				float panelWidth = Mathf.Max(0f, size.x);
				float panelHeight = Mathf.Max(0f, size.y);
				float reservedTimingWidth = timingBlocks != null ? timingBlockWidth : 0f;
				float availWidth = Mathf.Max(0f, panelWidth - reservedTimingWidth);
				float availHeight = panelHeight;

				float camWidth;
				float camHeight;
				if (availWidth <= 0f || availHeight <= 0f)
				{
					camWidth = 0f;
					camHeight = 0f;
				}
				else if (availWidth / availHeight > targetAspect)
				{
					camHeight = availHeight;
					camWidth = camHeight * targetAspect;
				}
				else
				{
					camWidth = availWidth;
					camHeight = camWidth / targetAspect;
				}

				float actualTimingWidth = timingBlocks != null && camHeight > 0f
					? Mathf.Min(timingBlockWidth, panelWidth)
					: 0f;
				float totalContentWidth = camWidth + actualTimingWidth;

				cameraViewport.anchoredPosition = new Vector2(-actualTimingWidth * 0.5f, 0f);
				cameraViewport.sizeDelta = new Vector2(camWidth, camHeight);

				if (timingBlocks != null)
				{
					timingBlocks.anchoredPosition = new Vector2(camWidth * 0.5f, 0f);
					timingBlocks.sizeDelta = new Vector2(actualTimingWidth, camHeight);
				}

				float verticalMargin = Mathf.Max(0f, (panelHeight - camHeight) * 0.5f);
				float verticalCenterY = (panelHeight + camHeight) * 0.25f;
				SetRect(letterboxTop, new Vector2(0f, verticalCenterY), new Vector2(panelWidth, verticalMargin));
				SetRect(letterboxBottom, new Vector2(0f, -verticalCenterY), new Vector2(panelWidth, verticalMargin));

				float horizontalMargin = Mathf.Max(0f, (panelWidth - totalContentWidth) * 0.5f);
				float horizontalCenterX = (panelWidth + totalContentWidth) * 0.25f;
				SetRect(letterboxLeft, new Vector2(-horizontalCenterX, 0f), new Vector2(horizontalMargin, camHeight));
				SetRect(letterboxRight, new Vector2(horizontalCenterX, 0f), new Vector2(horizontalMargin, camHeight));

				static void SetRect(RectTransform target, Vector2 pos, Vector2 rectSize)
				{
					bool visible = rectSize.x > 0.01f && rectSize.y > 0.01f;
					if (target.gameObject.activeSelf != visible) target.gameObject.SetActive(visible);
					target.anchoredPosition = pos;
					target.sizeDelta = rectSize;
				}
			}

			static bool RectApproximately(Rect a, Rect b)
			{
				const float epsilon = 1e-5f;
				return Mathf.Abs(a.x - b.x) < epsilon &&
				       Mathf.Abs(a.y - b.y) < epsilon &&
				       Mathf.Abs(a.width - b.width) < epsilon &&
				       Mathf.Abs(a.height - b.height) < epsilon;
			}
		}

		// System Functions
		protected override void Awake()
		{
			rectTransform = (RectTransform)transform;
			base.Awake();
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			SyncPanelTransparency();
			SyncViewportAndCamera(true);
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			RestorePanelTransparency();
		}

		void LateUpdate()
		{
			SyncViewportAndCamera(false);
		}
	}
}
