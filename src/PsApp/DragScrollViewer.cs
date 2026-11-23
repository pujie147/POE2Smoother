using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace PsApp;

/// <summary>
/// A ScrollViewer that also pans on left-button drag, the way the Steam Deck's own scrolls do:
/// press on dead space (background, label, border) and pull the page along. A press that lands
/// on an interactive control (check box, slider, text box, combo box, expander header, the
/// scrollbars themselves) starts no pan — the hit target is often a Border inside the control's
/// template, so the guard walks the ancestor chain, not just the source. Nothing marks the
/// events handled, so clicks, caret placement and text selection keep working untouched.
/// </summary>
public class DragScrollViewer : ScrollViewer
{
    // Avalonia matches ControlThemes on the exact type: a bare subclass of ScrollViewer silently
    // gets NO theme — no ScrollContentPresenter, no scrollbars, Extent/Viewport pinned at 0 —
    // yet still lays its content out unclipped, so a headless screenshot looks fine while nothing
    // scrolls at all (this cost a release: “the sliding windows all disappeared”). Borrow the
    // base control's theme instead of re-declaring one.
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    private bool _dragging;
    private Point _startPoint;
    private Vector _startOffset;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (_dragging || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        if (IsOnInteractive(e.Source as Visual))
            return;

        _dragging = true;
        _startPoint = e.GetPosition(this);
        _startOffset = Offset;
        e.Pointer.Capture(this);
        Cursor = new Cursor(StandardCursorType.SizeAll);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (!_dragging)
            return;

        // Content follows the finger: drag down, the page shows what was above.
        Offset = _startOffset - (e.GetPosition(this) - _startPoint);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        EndDrag(e.Pointer);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        EndDrag(e.Pointer);
    }

    private void EndDrag(IPointer? pointer)
    {
        if (!_dragging)
            return;

        _dragging = false;
        pointer?.Capture(null);
        Cursor = null;
    }

    private bool IsOnInteractive(Visual? source)
    {
        for (var v = source; v is not null && v != this; v = v.GetVisualParent())
        {
            if (v is Control c && IsInteractive(c))
                return true;
        }

        return false;
    }

    private static bool IsInteractive(Control c) =>
        c is CheckBox or RadioButton or ToggleButton or Button or RepeatButton
           or Slider or TextBox or ComboBox or Expander or ScrollBar or Thumb;
}
