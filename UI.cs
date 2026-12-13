using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

static class UI
{
    public static Brush Hex(string h, string d = "#22d3a0")
    {
        try { return (Brush)new BrushConverter().ConvertFromString(h); }
        catch { return (Brush)new BrushConverter().ConvertFromString(d); }
    }
    public static Brush BG = Hex("#0b1020"), CARD = Hex("#151b34"), LINE = Hex("#2a3560"), MU = Hex("#8b95b3"),
        TX = Hex("#e8ecf8"), RED = Hex("#ff5d73"), INP = Hex("#1c2444"), DARK = Hex("#04251c");
    public static Brush Acc => Hex(Db.Get("accent", "#22d3a0"));

    static ControlTemplate bt = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
        "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
        "<Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='10' Padding='{TemplateBinding Padding}'>" +
        "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" +
        "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Opacity' Value='0.8'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");

    public static TextBlock Tx(string s, double sz = 14, Brush b = null, bool bold = false)
    {
        return new TextBlock { Text = s, FontSize = sz, Foreground = b ?? TX, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
    }
    public static Button Bt(string s, Action a, Brush bg = null, Brush fg = null)
    {
        var x = new Button { Content = s, Background = bg ?? INP, Foreground = fg ?? TX, Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, Template = bt, FontSize = 13 };
        x.Click += (o, e) => a();
        return x;
    }
    public static Border Cd(UIElement c, Brush bd = null, double w = 0)
    {
        var b = new Border { Background = CARD, BorderBrush = bd ?? LINE, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14), Margin = new Thickness(8), Child = c };
        if (w > 0) b.Width = w;
        return b;
    }
    public static TextBox Inp(string v = "", double w = 160)
    {
        return new TextBox { Text = v, Width = w, Margin = new Thickness(4), Padding = new Thickness(8), Background = INP, Foreground = TX, BorderBrush = LINE, CaretBrush = TX, FontSize = 13 };
    }
    public static StackPanel Lbl(string label, UIElement c)
    {
        var s = new StackPanel { Margin = new Thickness(2) };
        s.Children.Add(Tx(label, 11, MU));
        s.Children.Add(c);
        return s;
    }
    public static DataTable DT(params string[] cols)
    {
        var t = new DataTable();
        foreach (var x in cols) t.Columns.Add(x, typeof(string));
        return t;
    }
    public static DataGrid Gd(DataTable dt, double h = 320)
    {
        var g = new DataGrid
        {
            ItemsSource = dt.DefaultView, IsReadOnly = true, AutoGenerateColumns = true, Background = CARD, RowBackground = CARD,
            AlternatingRowBackground = Hex("#1a2140"), Foreground = TX, BorderBrush = LINE, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HorizontalGridLinesBrush = LINE, HeadersVisibility = DataGridHeadersVisibility.Column, MaxHeight = h, Margin = new Thickness(8),
            SelectionMode = DataGridSelectionMode.Single, CanUserAddRows = false
        };
        var hs = new Style(typeof(DataGridColumnHeader));
        hs.Setters.Add(new Setter(Control.BackgroundProperty, INP));
        hs.Setters.Add(new Setter(Control.ForegroundProperty, MU));
        hs.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8)));
        g.ColumnHeaderStyle = hs;
        g.AutoGeneratingColumn += (o, e) => { if ((string)e.Column.Header == "id") e.Column.Visibility = Visibility.Collapsed; };
        return g;
    }
    public static string Sel(DataGrid g)
    {
        var r = g.SelectedItem as DataRowView;
        return r == null ? null : r["id"].ToString();
    }
    static Window Dlg(string title, double w, double h)
    {
        return new Window { Title = title, Width = w, Height = h, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Application.Current.MainWindow, Background = BG, FlowDirection = FlowDirection.RightToLeft, ResizeMode = ResizeMode.NoResize };
    }
    public static string Ask(string title, string def = "")
    {
        var w = Dlg(title, 400, 190);
        var t = Inp(def, 350);
        string r = null;
        var p = new StackPanel { Margin = new Thickness(16) };
        p.Children.Add(Tx(title, 15));
        p.Children.Add(t);
        var h = new StackPanel { Orientation = Orientation.Horizontal };
        h.Children.Add(Bt("تأیید", () => { r = t.Text; w.Close(); }, Acc, DARK));
        h.Children.Add(Bt("انصراف", () => w.Close()));
        p.Children.Add(h);
        w.Content = p;
        w.Loaded += (o, e) => { t.Focus(); t.SelectAll(); };
        t.KeyDown += (o, e) => { if (e.Key == Key.Enter) { r = t.Text; w.Close(); } };
        w.ShowDialog();
        return r;
    }
    public static int Pick(string title, List<string> o)
    {
        var w = Dlg(title, 460, 380);
        int r = -1;
        var wp = new WrapPanel { Margin = new Thickness(12) };
        for (int i = 0; i < o.Count; i++) { int k = i; wp.Children.Add(Bt(o[i], () => { r = k; w.Close(); })); }
        w.Content = new ScrollViewer { Content = wp };
        w.ShowDialog();
        return r;
    }
}
