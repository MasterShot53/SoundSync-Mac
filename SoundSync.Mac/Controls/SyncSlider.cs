using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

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

    private Border?          _fillBorder;
    private TranslateTransform? _thumbTranslate;
    private bool             _dragging;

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
        _fillBorder     = e.NameScope.Find<Border>("PART_Fill");
        var thumbGrid   = e.NameScope.Find<Grid>("PART_Thumb");
        _thumbTranslate = thumbGrid?.RenderTransform as TranslateTransform;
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

        // Fill: left-anchored border, Width grows from 0 to totalW
        if (_fillBorder != null)
            _fillBorder.Width = ratio * totalW;

        // Thumb: laid out at x=0; TranslateTransform shifts it visually.
        // Centre = ratio * totalW. Element is 28px wide → offset = centre - 14.
        // At 0%: X=-14 (handle centre at left edge). At 100%: X=totalW-14 (right edge).
        if (_thumbTranslate != null)
            _thumbTranslate.X = ratio * totalW - 14;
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
        var w = Bounds.Width;
        if (w <= 0) return;
        // Overlay mode: track spans full width, pointer x maps directly to ratio
        var ratio = Math.Clamp(x / w, 0, 1);
        SetCurrentValue(ValueProperty, Minimum + ratio * (Maximum - Minimum));
    }
}
