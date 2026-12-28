using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Обводит рамкой UI-элемент, по которому кликнули (мышь или палец).
/// Клик по фону или затемнению снимает выделение.
/// Создаётся сам при запуске игры, добавлять в сцену не нужно.
/// </summary>
public class ClickSelector : MonoBehaviour
{
    private const float Thickness = 8f;
    private static readonly Color FrameColor = new Color(1f, 0.1f, 0.1f, 1f);
    private static readonly string[] IgnoredNames = { "Background", "Dimmer", "InputBlocker" };

    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private GameObject _frame;

    public RectTransform Selected { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        DontDestroyOnLoad(new GameObject(nameof(ClickSelector), typeof(ClickSelector)));
    }

    private void Update()
    {
        var pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
            SelectAt(pointer.position.ReadValue());
    }

    public void SelectAt(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return;

        var data = new PointerEventData(EventSystem.current) { position = screenPosition };
        _hits.Clear();
        EventSystem.current.RaycastAll(data, _hits);

        // Берём только верхний элемент: то, что под фоном или затемнением, не выбирается.
        var target = _hits.Count > 0 ? _hits[0].gameObject.transform as RectTransform : null;
        if (target != null && System.Array.IndexOf(IgnoredNames, target.name) >= 0)
            target = null;

        Select(target);
    }

    public void Select(RectTransform target)
    {
        if (_frame != null) Destroy(_frame);
        _frame = null;
        Selected = target;
        if (target == null) return;

        _frame = new GameObject("SelectionFrame", typeof(RectTransform), typeof(LayoutElement));
        _frame.layer = target.gameObject.layer;
        _frame.GetComponent<LayoutElement>().ignoreLayout = true;

        var rect = (RectTransform)_frame.transform;
        rect.SetParent(target, false);
        Stretch(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);

        // Четыре полосы внутри границ элемента: так их не обрезает маска списка.
        AddEdge(rect, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, Thickness));
        AddEdge(rect, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Thickness));
        AddEdge(rect, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(Thickness, 0f));
        AddEdge(rect, new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(Thickness, 0f));
    }

    private static void AddEdge(RectTransform parent, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
    {
        var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
        edge.layer = parent.gameObject.layer;

        var image = edge.GetComponent<Image>();
        image.color = FrameColor;
        image.raycastTarget = false;

        var rect = (RectTransform)edge.transform;
        rect.SetParent(parent, false);
        Stretch(rect, min, max, pivot, size);
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }
}
