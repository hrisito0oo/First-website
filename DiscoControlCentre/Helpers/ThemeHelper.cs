namespace DiscoControlCentre.Helpers;

public static class ThemeHelper
{
    public static readonly Color DarkBg     = Color.FromArgb(12, 12, 22);
    public static readonly Color PanelBg    = Color.FromArgb(22, 22, 38);
    public static readonly Color CardBg     = Color.FromArgb(30, 30, 50);
    public static readonly Color Purple     = Color.FromArgb(130, 40, 220);
    public static readonly Color Cyan       = Color.FromArgb(0, 200, 255);
    public static readonly Color Pink       = Color.FromArgb(255, 40, 150);
    public static readonly Color Gold       = Color.FromArgb(255, 200, 0);
    public static readonly Color TextHi     = Color.FromArgb(230, 230, 245);
    public static readonly Color TextLo     = Color.FromArgb(130, 130, 155);
    public static readonly Color EnergyLow  = Color.FromArgb(30, 120, 255);
    public static readonly Color EnergyMid  = Color.FromArgb(160, 40, 255);
    public static readonly Color EnergyHigh = Color.FromArgb(255, 30, 60);
    public static readonly Color Green      = Color.FromArgb(0, 220, 120);

    public static Button MakeButton(string text, Color back, int w = 140, int h = 38)
    {
        return new Button
        {
            Text = text,
            BackColor = back,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(w, h),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
    }

    public static Label MakeLabel(string text, float size = 9.5f, FontStyle style = FontStyle.Regular, Color? color = null)
    {
        return new Label
        {
            Text = text,
            ForeColor = color ?? TextHi,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", size, style),
            AutoSize = true
        };
    }

    public static Panel MakePanel(Color? back = null)
    {
        return new Panel
        {
            BackColor = back ?? PanelBg,
            Padding = new Padding(6)
        };
    }

    public static ListBox MakeListBox()
    {
        return new ListBox
        {
            BackColor = CardBg,
            ForeColor = TextHi,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 8.5f)
        };
    }

    public static void ApplyDarkForm(Form form)
    {
        form.BackColor = DarkBg;
        form.ForeColor = TextHi;
        form.Font = new Font("Segoe UI", 9.5f);
    }

    public static Color EnergyColor(float energy)
    {
        if (energy < 40) return EnergyLow;
        if (energy < 70) return EnergyMid;
        return EnergyHigh;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}
