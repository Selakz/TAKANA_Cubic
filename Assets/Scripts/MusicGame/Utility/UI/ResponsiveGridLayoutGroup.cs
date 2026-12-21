using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ResponsiveGridLayoutGroup : LayoutGroup
{
    [Header("Grid Setting")]
    [Tooltip("Min width of UI blocks")]
    public float minItemWidth = 100f;
    public Vector2 spacing = new Vector2(10f, 10f);
    public bool autoResizeContainerHeight = false;

    private int _columnCount = 1;
    private float _cellWidth = 100f;
    private float _maxTotalHeight = 0f;
    private readonly List<float> _columnY = new List<float>();
    private readonly List<Vector2> _itemPositions = new List<Vector2>(); 
    private readonly List<float> _itemHeights = new List<float>();

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
    }

    public override void CalculateLayoutInputVertical()
    {
        ComputeLayout();
        SetLayoutInputForAxis(_maxTotalHeight, _maxTotalHeight, -1f, -1f, 1);
    }

    public override void SetLayoutHorizontal()
    {
        ComputeLayout();
        ApplyLayout(0); 
    }

    public override void SetLayoutVertical()
    {
        ApplyLayout(1);
        if (autoResizeContainerHeight)
        {
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _maxTotalHeight);
        }
    }

    private void ComputeLayout()
    {
        _columnY.Clear();
        _itemPositions.Clear();
        _itemHeights.Clear();
        _maxTotalHeight = padding.top + padding.bottom;

        if (rectChildren.Count == 0) return;
        
        float containerWidth = rectTransform.rect.width;
        float availableWidth = Mathf.Max(0f, containerWidth - padding.left - padding.right);
        float safeMinWidth = Mathf.Max(1f, minItemWidth);

        _columnCount = Mathf.FloorToInt((availableWidth + spacing.x) / (safeMinWidth + spacing.x));
        _columnCount = Mathf.Max(1, _columnCount);

        float totalSpacingX = spacing.x * (_columnCount - 1);
        _cellWidth = Mathf.Max(0f, (availableWidth - totalSpacingX) / _columnCount);
        
        for (int c = 0; c < _columnCount; c++)
        {
            _columnY.Add(padding.top);
        }
        
        for (int i = 0; i < rectChildren.Count; i++)
        {
            int col = i % _columnCount;
            RectTransform child = rectChildren[i];

            float h = LayoutUtility.GetPreferredHeight(child);
            if (h <= 0f) h = child.rect.height;

            float posX = padding.left + col * (_cellWidth + spacing.x);
            float posY = _columnY[col];
            _itemPositions.Add(new Vector2(posX, posY));
            _itemHeights.Add(h);
            _columnY[col] += h + spacing.y;
        }
        
        float maxColY = padding.top;
        for (int c = 0; c < _columnCount; c++)
        {
            float actualColHeight = _columnY[c] > padding.top ? _columnY[c] - spacing.y : padding.top;
            if (actualColHeight > maxColY) maxColY = actualColHeight;
        }
        _maxTotalHeight = maxColY + padding.bottom;
    }

    private void ApplyLayout(int axis)
    {
        if (rectChildren.Count == 0) return;
        for (int i = 0; i < rectChildren.Count; i++)
        {
            RectTransform child = rectChildren[i];
            if (axis == 0)
            {
                SetChildAlongAxis(child, 0, _itemPositions[i].x, _cellWidth);
            }
            else
            {
                SetChildAlongAxis(child, 1, _itemPositions[i].y, _itemHeights[i]);
            }
        }
    }
}