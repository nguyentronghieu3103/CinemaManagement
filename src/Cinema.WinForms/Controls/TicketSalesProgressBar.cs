using System.ComponentModel;

namespace Cinema.WinForms.Controls;

public sealed partial class TicketSalesProgressBar : UserControl
{
    private readonly Label[] steps;
    /// <summary>Tên từng bước, lấy từ chữ đặt trong cửa sổ Design.</summary>
    private readonly string[] stepNames;
    private int activeStep = 1;

    public TicketSalesProgressBar()
    {
        InitializeComponent();
        steps = [lblStep1, lblStep2, lblStep3, lblStep4, lblStep5];
        stepNames = [.. steps.Select(label => label.Text)];
        UpdateSteps();
    }

    [DefaultValue(1)]
    public int ActiveStep
    {
        get => activeStep;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, steps.Length);
            activeStep = value;
            UpdateSteps();
        }
    }

    private void UpdateSteps()
    {
        for (int index = 0; index < steps.Length; index++)
        {
            int stepNumber = index + 1;
            Label label = steps[index];
            bool completed = stepNumber < activeStep;
            bool showCheck = completed || (stepNumber == steps.Length && activeStep == steps.Length);
            label.Text = $"{(showCheck ? "✓  " : string.Empty)}{stepNames[index]}";
            (label.BackColor, label.ForeColor) = stepNumber.CompareTo(activeStep) switch
            {
                < 0 => (Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)),
                0 => (Color.FromArgb(37, 99, 235), Color.White),
                _ => (Color.FromArgb(226, 232, 240), Color.FromArgb(51, 65, 85))
            };
        }
    }
}
