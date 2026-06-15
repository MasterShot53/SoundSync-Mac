using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace SoundSync.Mac.Controls;

public class SyncSlider : Slider
{
    public static readonly StyledProperty<double> ResetValueProperty =
        AvaloniaProperty.Register<SyncSlider, double>(nameof(ResetValue), double.NaN);

    public double ResetValue
    {
        get => GetValue(ResetValueProperty);
        set => SetValue(ResetValueProperty, value);
    }

    private Grid?   _trackGrid;
    private Border? _fillBorder;
    private Grid?   _thumbGrid;
    private bool    _dragging;

    public SyncSlider()
    {
        Tapped       += (_, e) => e.Handled = true;
        DoubleTapped += OnDoubleTapped;
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!double.IsNaN(ResetValue))
            SetCurrentValue(ValueProperty, Math.Clamp(ResetValue, Minimum, Maximum));
        e.Handled = true;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _trackGrid  = e.NameScope.Find<Grid>("PART_TrackGrid");
        _fillBorder = e.NameScope.Find<Border>("PART_Fill");
        _thumbGrid  = e.NameScope.Find<Grid>("PART_Thumb");
        RefreshFill();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty   ||
            change.Property == MinimumProperty ||
            change.Property == MaximumProperty ||
            change.Property == BoundsProperty)
            RefreshFill();
    }

    private void RefreshFill()
    {
        var totalW = Bounds.Width;
        if (totalW <= 0) return;

        var range = Maximum - Minimum;
        var ratio = range > 0 ? Math.Clamp((Value - Minimum) / range, 0, 1) : 0;

        // Fill spans from left edge to thumb centre
        if (_fillBorder != null)
            _fillBorder.Width = ratio * totalW;

        // Thumb centre = ratio * totalW; element is 28px wide so left margin = centre - 14
        if (_thumbGrid != null)
            _thumbGrid.Margin = new Thickness(ratio * totalW - 14, 0, 0, 0);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _dragging = true;
            e.Pointer.Capture(this);
            SetValueFromX(e.GetPosition(this).X);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragging)
        {
            SetValueFromX(e.GetPosition(this).X);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragging)
        {
            _dragging = false;
            e.Pointer.Capture(null);
        }
    }

    private void SetValueFromX(double x)
    {
        // Overlay mode: track spans full slider width, no thumb padding offset needed
        var w = Bounds.Width;
        if (w <= 0) return;
        var ratio = Math.Clamp(x / w, 0, 1);
        SetCurrentValue(ValueProperty, Minimum + ratio * (Maximum - Minimum));
    }
}
