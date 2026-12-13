using System.Data;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using static UI;

class Live { public string id, name; public double rate, ic; public long st; public TextBlock tt, cc; }

class MainWin : Window
{
    string view = "tables", per = "month", bf = "";
    List<Live> lives = new List<Live>();
    DispatcherTimer tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    string Cur => Db.Get("cur", "تومان");

    public MainWin()
    {
        Title = "Billiard Suite";
        FlowDirection = FlowDirection.RightToLeft;
        Background = BG;
        MinWidth = 1100; MinHeight = 680; Width = 1280; Height = 780;
        FontFamily = new FontFamily("Segoe UI, Tahoma");
        if (Db.Get("max", "1") == "1") WindowState = WindowState.Maximized;
        SetIcon();
        tm.Tick += Tick;
        tm.Start();
        Build();
        Loaded += (o, e) => CheckUpdate();
        Closed += (o, e) => Db.Close();
    }

    void SetIcon()
    {
        try { var p = Db.Get("icon", ""); if (p != "" && File.Exists(p)) Icon = BitmapFrame.Create(new Uri(p)); } catch { }
    }

    void Build()
    {
        Background = BG;
        var side = new StackPanel { Background = Hex("#080c1a"), Width = 220 };
        side.Children.Add(new Border { Padding = new Thickness(16, 22, 16, 16), Child = Tx("🎱 " + Db.Get("biz", "Billiard Suite"), 20, Acc, true) });
        foreach (var (k, l) in new[] { ("tables", "🎱 میزها"), ("buys", "🛒 خرید و بارکد"), ("rep", "📊 گزارش‌ها"), ("set", "⚙️ تنظیمات") })
        {
            var kk = k;
            side.Children.Add(Bt(l, () => { view = kk; Build(); }, view == k ? Hex("#1f2a55") : Brushes.Transparent));
        }
        UIElement body = view == "tables" ? Tables() : view == "buys" ? Buys() : view == "rep" ? Rep() : Sett();
        var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24), Content = body };
        var dp = new DockPanel();
        DockPanel.SetDock(side, Dock.Left);
        dp.Children.Add(side);
        dp.Children.Add(sv);
        Content = dp;
    }

    void Tick(object o, EventArgs e)
    {
        long now = U.M(DateTime.Now);
        foreach (var l in lives)
        {
            if (l.tt == null) continue;
            if (l.st > 0)
            {
                long s = (now - l.st) / 1000;
                l.tt.Text = U.P((s / 3600) + ":" + ((s / 60) % 60).ToString("00") + ":" + (s % 60).ToString("00"));
                l.cc.Text = U.F(U.Cost(l.rate, l.st, now) + l.ic) + " " + Cur;
            }
            else { l.tt.Text = U.P("0:00:00"); l.cc.Text = U.F(l.ic) + " " + Cur; }
        }
    }

    // ---------------- Tables ----------------
    UIElement Tables()
    {
        lives.Clear();
        var root = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(Tx("میزها", 24, null, true));
        top.Children.Add(Bt("☕ فروش سریع کافه", Quick, Acc, DARK));
        root.Children.Add(top);
        var wp = new WrapPanel();
        foreach (var r in Db.Q("select id,name,rate,coalesce(st,0) from tbl order by sort,name"))
        {
            var l = new Live { id = (string)r[0], name = (string)r[1], rate = Convert.ToDouble(r[2]), st = Convert.ToInt64(r[3]) };
            wp.Children.Add(TCard(l));
            lives.Add(l);
        }
        root.Children.Add(wp);
        Tick(null, null);
        return root;
    }

    UIElement TCard(Live l)
    {
        var s = new StackPanel();
        var hd = new DockPanel();
        hd.Children.Add(Tx(l.name, 18, null, true));
        hd.Children.Add(Tx(l.st > 0 ? "در حال بازی" : "آزاد", 12, l.st > 0 ? Acc : MU));
        s.Children.Add(hd);
        l.tt = Tx("", 34, null, true);
        l.tt.FlowDirection = FlowDirection.LeftToRight;
        l.tt.HorizontalAlignment = HorizontalAlignment.Center;
        s.Children.Add(l.tt);
        s.Children.Add(Tx(U.F(l.rate) + " " + Cur + " / ساعت", 12, MU));
        var ip = new WrapPanel();
        foreach (var i in Db.Q("select id,name,price from orders where tid=@0", l.id))
        {
            var oid = (string)i[0];
            double pr = Convert.ToDouble(i[2]);
            l.ic += pr;
            ip.Children.Add(Bt((string)i[1] + " · " + U.F(pr), () => { Db.Exec("delete from orders where id=@0", oid); Build(); }, Hex("#2b3470")));
        }
        s.Children.Add(ip);
        l.cc = Tx("", 17, Acc, true);
        s.Children.Add(l.cc);
        var bs = new WrapPanel();
        if (l.st == 0) bs.Children.Add(Bt("▶ شروع", () => { Db.Exec("update tbl set st=@0 where id=@1", U.M(DateTime.Now), l.id); Build(); }, Acc, DARK));
        else bs.Children.Add(Bt("پایان و پرداخت", () => Pay(l), RED));
        bs.Children.Add(Bt("☕ سفارش", () => AddOrder(l)));
        if (l.st > 0) bs.Children.Add(Bt("لغو", () => { if (MessageBox.Show("زمان این میز بدون ثبت پرداخت صفر شود؟", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { Db.Exec("update tbl set st=0 where id=@0", l.id); Db.Exec("delete from orders where tid=@0", l.id); Build(); } }));
        s.Children.Add(bs);
        return Cd(s, l.st > 0 ? Acc : null, 300);
    }

    void AddOrder(Live l)
    {
        var m = Db.Q("select name,price from menu order by name");
        if (m.Count == 0) { MessageBox.Show("اول در تنظیمات منوی کافه را بساز."); return; }
        int k = Pick("سفارش", m.Select(x => (string)x[0] + " · " + U.F(Convert.ToDouble(x[1]))).ToList());
        if (k < 0) return;
        Db.Exec("insert into orders(id,tid,name,price) values(@0,@1,@2,@3)", Guid.NewGuid().ToString(), l.id, (string)m[k][0], Convert.ToDouble(m[k][1]));
        Build();
    }

    void Pay(Live l)
    {
        long en = U.M(DateTime.Now);
        double tc = U.Cost(l.rate, l.st, en);
        var its = Db.Q("select name,price from orders where tid=@0", l.id);
        double ic = its.Sum(x => Convert.ToDouble(x[1]));
        double tax = U.N(Db.Get("tax", "0"));
        double tot = (tc + ic) * (1 + tax / 100.0);
        var a = Ask("مبلغ نهایی (قابل ویرایش): " + U.F(tot), Math.Round(tot).ToString());
        if (a == null) return;
        Db.Exec("insert into sales(id,tname,st,en,ms,tamt,items,amt,kind,note) values(@0,@1,@2,@3,@4,@5,@6,@7,@8,@9)",
            Guid.NewGuid().ToString(), l.name, l.st, en, en - l.st, tc, string.Join("، ", its.Select(x => (string)x[0])), U.N(a), "table", "");
        Db.Exec("delete from orders where tid=@0", l.id);
        Db.Exec("update tbl set st=0 where id=@0", l.id);
        Build();
    }

    void Quick()
    {
        var m = Db.Q("select name,price from menu order by name");
        if (m.Count == 0) { MessageBox.Show("اول در تنظیمات منوی کافه را بساز."); return; }
        var names = m.Select(x => (string)x[0] + " · " + U.F(Convert.ToDouble(x[1]))).ToList();
        names.Add("✔ پایان");
        var picked = new List<object[]>();
        while (true)
        {
            int k = Pick("آیتم‌ها (" + picked.Count + ")", names);
            if (k < 0 || k == m.Count) break;
            picked.Add(m[k]);
        }
        if (picked.Count == 0) return;
        double tot = picked.Sum(x => Convert.ToDouble(x[1]));
        var a = Ask("مبلغ نهایی (قابل ویرایش): " + U.F(tot), Math.Round(tot).ToString());
        if (a == null) return;
        long now = U.M(DateTime.Now);
        Db.Exec("insert into sales(id,tname,st,en,ms,tamt,items,amt,kind,note) values(@0,@1,@2,@3,@4,@5,@6,@7,@8,@9)",
            Guid.NewGuid().ToString(), "کافه", now, now, 0, 0, string.Join("، ", picked.Select(x => (string)x[0])), U.N(a), "cafe", "");
        Build();
    }

    // ---------------- Purchases ----------------
    UIElement Buys()
    {
        var root = new StackPanel();
        root.Children.Add(Tx("خرید و بارکد", 24, null, true));
        var bc = Inp("", 170); var nm = Inp("", 200); var qt = Inp("1", 70); var up = Inp("", 110); var sl = Inp("", 130); var nt = Inp("", 170);
        var pd = new CheckBox { Content = "پرداخت شده", IsChecked = true, Foreground = TX, Margin = new Thickness(8, 20, 8, 0) };
        bc.KeyDown += (o, e) =>
        {
            if (e.Key != Key.Enter) return;
            var r = Db.Q("select name,price from products where barcode=@0 limit 1", bc.Text.Trim());
            if (r.Count > 0 && bc.Text.Trim() != "") { nm.Text = (string)r[0][0]; up.Text = Convert.ToDouble(r[0][1]).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); up.Focus(); }
            else nm.Focus();
            e.Handled = true;
        };
        var wp = new WrapPanel();
        wp.Children.Add(Lbl("بارکد (اختیاری) + Enter", bc));
        wp.Children.Add(Lbl("نام کالا *", nm));
        wp.Children.Add(Lbl("تعداد", qt));
        wp.Children.Add(Lbl("قیمت واحد *", up));
        wp.Children.Add(Lbl("فروشنده (اختیاری)", sl));
        wp.Children.Add(Lbl("توضیح (اختیاری)", nt));
        wp.Children.Add(pd);
        wp.Children.Add(Bt("➕ ثبت خرید", () =>
        {
            string n = nm.Text.Trim(); double u = U.N(up.Text), q = U.N(qt.Text); if (q <= 0) q = 1;
            if (n == "" || u <= 0) { MessageBox.Show("نام کالا و قیمت واحد لازم است."); return; }
            string b = bc.Text.Trim();
            Db.Exec("insert into purchases(id,t,name,barcode,qty,unit,total,seller,paid,note) values(@0,@1,@2,@3,@4,@5,@6,@7,@8,@9)",
                Guid.NewGuid().ToString(), U.M(DateTime.Now), n, b, q, u, q * u, sl.Text.Trim(), pd.IsChecked == true ? 1 : 0, nt.Text.Trim());
            if (b != "") Db.Exec("delete from products where barcode=@0", b); else Db.Exec("delete from products where barcode='' and name=@0", n);
            Db.Exec("insert into products(id,barcode,name,price) values(@0,@1,@2,@3)", Guid.NewGuid().ToString(), b, n, u);
            Build();
        }, Acc, DARK));
        root.Children.Add(Cd(wp));
        var flt = Inp(bf, 200);
        flt.KeyDown += (o, e) => { if (e.Key == Key.Enter) { bf = flt.Text.Trim(); Build(); } };
        var fr = new StackPanel { Orientation = Orientation.Horizontal };
        fr.Children.Add(Tx("جستجو در نام کالا (Enter):", 12, MU)); fr.Children.Add(flt);
        root.Children.Add(fr);
        var dt = DT("id", "تاریخ", "بارکد", "کالا", "تعداد", "قیمت واحد", "جمع", "فروشنده", "وضعیت");
        foreach (var r in Db.Q("select id,t,barcode,name,qty,unit,total,seller,paid from purchases where name like @0 order by t desc limit 400", "%" + bf + "%"))
            dt.Rows.Add((string)r[0], U.Dt(Convert.ToInt64(r[1])), (string)r[2], (string)r[3], U.P(Convert.ToDouble(r[4]).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)), U.F(Convert.ToDouble(r[5])), U.F(Convert.ToDouble(r[6])), (string)r[7], Convert.ToInt64(r[8]) == 1 ? "پرداخت شده" : "نسیه");
        var g = Gd(dt, 420);
        root.Children.Add(g);
        var bs = new StackPanel { Orientation = Orientation.Horizontal };
        bs.Children.Add(Bt("🗑 حذف انتخاب‌شده", () => { var id = Sel(g); if (id == null) return; if (MessageBox.Show("حذف شود؟", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { Db.Exec("delete from purchases where id=@0", id); Build(); } }));
        bs.Children.Add(Bt("تغییر وضعیت پرداخت", () => { var id = Sel(g); if (id == null) return; Db.Exec("update purchases set paid=1-paid where id=@0", id); Build(); }));
        root.Children.Add(bs);
        bc.Loaded += (o, e) => bc.Focus();
        return root;
    }

    // ---------------- Reports ----------------
    UIElement Kpi(string label, double v, double prev, bool bad, bool plain = false)
    {
        var s = new StackPanel();
        s.Children.Add(Tx(label, 12, MU));
        s.Children.Add(Tx(U.F(v) + " " + Cur, 22, plain ? TX : ((v >= 0) != bad ? Acc : RED), true));
        string ch = prev == 0 ? "—" : (v >= prev ? "▲ " : "▼ ") + U.P(Math.Abs((v - prev) / prev * 100).ToString("0")) + "٪";
        s.Children.Add(Tx(ch, 12, prev == 0 ? MU : ((v >= prev) != bad ? Acc : RED)));
        return Cd(s, null, 230);
    }

    UIElement Rep()
    {
        var root = new StackPanel();
        var (a, b, c) = U.Rg(per);
        long A = U.M(a), B = U.M(b), C = U.M(c);
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(Tx("گزارش‌ها", 24, null, true));
        foreach (var (k, l) in new[] { ("day", "امروز"), ("week", "۷ روز"), ("month", "ماه"), ("year", "سال") })
        {
            var kk = k;
            top.Children.Add(Bt(l, () => { per = kk; Build(); }, per == k ? Acc : INP, per == k ? DARK : TX));
        }
        root.Children.Add(top);
        root.Children.Add(Tx("از " + U.Dt(A).Split(' ')[0] + " تا " + U.Dt(B - 1).Split(' ')[0] + " (مقایسه با دوره قبل)", 12, MU));
        string si = "select coalesce(sum(amt),0) from sales where en>=@0 and en<@1", sp = "select coalesce(sum(total),0) from purchases where t>=@0 and t<@1";
        double inc = Db.Sum(si, A, B), inc0 = Db.Sum(si, C, A), exp = Db.Sum(sp, A, B), exp0 = Db.Sum(sp, C, A), unp = Db.Sum("select coalesce(sum(total),0) from purchases where paid=0");
        var kp = new WrapPanel();
        kp.Children.Add(Kpi("درآمد", inc, inc0, false));
        kp.Children.Add(Kpi("هزینه و خرید", exp, exp0, true));
        kp.Children.Add(Kpi("سود خالص", inc - exp, inc0 - exp0, false));
        kp.Children.Add(Kpi("خرید نسیه (کل)", unp, 0, true, true));
        root.Children.Add(kp);

        var bk = new List<(DateTime s, DateTime e, string l)>();
        if (per == "day") for (int h = 0; h < 24; h++) bk.Add((a.AddHours(h), a.AddHours(h + 1), U.P(h.ToString())));
        else if (per == "year") for (int m = 0; m < 12; m++) bk.Add((U.AddM(a, m), U.AddM(a, m + 1), U.P((m + 1).ToString())));
        else for (var s = a; s < b; s = s.AddDays(1)) bk.Add((s, s.AddDays(1), U.P(U.PD(s).ToString())));
        var vals = bk.Select(x => (i: Db.Sum(si, U.M(x.s), U.M(x.e)), e: Db.Sum(sp, U.M(x.s), U.M(x.e)))).ToList();
        double mx = Math.Max(1, vals.Max(x => Math.Max(x.i, x.e)));
        var chart = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.RightToLeft };
        for (int i = 0; i < bk.Count; i++)
        {
            var cell = new StackPanel { Width = Math.Max(20, 880.0 / bk.Count) };
            var bars = new StackPanel { Orientation = Orientation.Horizontal, Height = 150, HorizontalAlignment = HorizontalAlignment.Center };
            bars.Children.Add(new Border { Width = 8, Height = Math.Max(1, vals[i].i / mx * 140), Background = Acc, VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(3), Margin = new Thickness(1, 0, 1, 0) });
            bars.Children.Add(new Border { Width = 8, Height = Math.Max(1, vals[i].e / mx * 140), Background = RED, VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(3), Margin = new Thickness(1, 0, 1, 0) });
            cell.Children.Add(bars);
            var lb = Tx(bk[i].l, 10, MU); lb.HorizontalAlignment = HorizontalAlignment.Center; lb.Margin = new Thickness(0);
            cell.Children.Add(lb);
        }
        var cp = new StackPanel();
        cp.Children.Add(Tx("درآمد (سبز) و هزینه (قرمز)", 13, MU));
        cp.Children.Add(chart);
        root.Children.Add(Cd(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new StackPanel { Children = { cp } } }));

        root.Children.Add(Tx("جلسه‌ها و فروش‌ها (از کی تا کی)", 16, null, true));
        var dt = DT("id", "میز", "شروع", "پایان", "مدت", "سفارش‌ها", "مبلغ");
        foreach (var r in Db.Q("select id,tname,st,en,ms,items,amt,kind from sales where en>=@0 and en<@1 order by en desc limit 500", A, B))
        {
            bool cafe = (string)r[7] == "cafe";
            dt.Rows.Add((string)r[0], (string)r[1], cafe ? "—" : U.Dt(Convert.ToInt64(r[2])), U.Dt(Convert.ToInt64(r[3])), cafe ? "—" : U.Dur(Convert.ToInt64(r[4])), (string)r[5], U.F(Convert.ToDouble(r[6])));
        }
        var gs = Gd(dt, 360);
        root.Children.Add(gs);
        root.Children.Add(Bt("🗑 حذف جلسه انتخاب‌شده", () => { var id = Sel(gs); if (id == null) return; if (MessageBox.Show("حذف شود؟", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { Db.Exec("delete from sales where id=@0", id); Build(); } }));

        root.Children.Add(Tx("مقایسه خرید کالاها", 16, null, true));
        var d2 = DT("id", "کالا", "دوره فعلی", "دوره قبل", "تغییر");
        foreach (var r in Db.Q("select name,sum(case when t>=@0 and t<@1 then total else 0 end),sum(case when t>=@2 and t<@0 then total else 0 end) from purchases where t>=@2 and t<@1 group by name order by 2 desc limit 100", A, B, C))
        {
            double x = Convert.ToDouble(r[1]), y = Convert.ToDouble(r[2]);
            d2.Rows.Add("", (string)r[0], U.F(x), U.F(y), y == 0 ? "—" : (x >= y ? "▲ " : "▼ ") + U.P(Math.Abs((x - y) / y * 100).ToString("0")) + "٪");
        }
        root.Children.Add(Gd(d2, 300));
        return root;
    }

    // ---------------- Settings ----------------
    UIElement Fld(string label, string key, string def)
    {
        var t = Inp(Db.Get(key, def), 260);
        t.LostFocus += (o, e) => Db.Set(key, t.Text.Trim());
        var r = new StackPanel { Orientation = Orientation.Horizontal };
        r.Children.Add(new TextBlock { Text = label, Width = 230, Foreground = TX, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) });
        r.Children.Add(t);
        return r;
    }

    UIElement Mgr(string title, string t, string col, string colHdr, double def)
    {
        var dt = DT("id", "نام", colHdr);
        foreach (var r in Db.Q("select id,name," + col + " from " + t + " order by name")) dt.Rows.Add((string)r[0], (string)r[1], U.F(Convert.ToDouble(r[2])));
        var g = Gd(dt, 230);
        var p = new StackPanel();
        p.Children.Add(Tx(title, 16, null, true));
        p.Children.Add(g);
        var h = new StackPanel { Orientation = Orientation.Horizontal };
        h.Children.Add(Bt("➕ افزودن", () =>
        {
            var n = Ask("نام"); if (string.IsNullOrWhiteSpace(n)) return;
            var v = Ask(colHdr, def.ToString()); if (v == null) return;
            Db.Exec("insert into " + t + "(id,name," + col + ") values(@0,@1,@2)", Guid.NewGuid().ToString(), n.Trim(), U.N(v));
            Build();
        }));
        h.Children.Add(Bt("✏️ ویرایش", () =>
        {
            var id = Sel(g); if (id == null) return;
            var cur = Db.Q("select name," + col + " from " + t + " where id=@0", id)[0];
            var n = Ask("نام", (string)cur[0]); if (string.IsNullOrWhiteSpace(n)) return;
            var v = Ask(colHdr, Convert.ToDouble(cur[1]).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)); if (v == null) return;
            Db.Exec("update " + t + " set name=@0," + col + "=@1 where id=@2", n.Trim(), U.N(v), id);
            Build();
        }));
        h.Children.Add(Bt("🗑 حذف", () => { var id = Sel(g); if (id == null) return; if (MessageBox.Show("حذف شود؟", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { Db.Exec("delete from " + t + " where id=@0", id); Build(); } }));
        p.Children.Add(h);
        return Cd(p);
    }

    UIElement Sett()
    {
        var root = new StackPanel();
        root.Children.Add(Tx("تنظیمات", 24, null, true));
        var f = new StackPanel();
        f.Children.Add(Tx("عمومی (با خروج از هر کادر ذخیره می‌شود)", 14, MU));
        f.Children.Add(Fld("نام کسب‌وکار", "biz", "Billiard Suite"));
        f.Children.Add(Fld("رنگ اصلی (مثلاً #22d3a0)", "accent", "#22d3a0"));
        f.Children.Add(Fld("واحد پول", "cur", "تومان"));
        f.Children.Add(Fld("گام محاسبه زمان (دقیقه)", "step", "1"));
        f.Children.Add(Fld("حداقل مبلغ هر جلسه", "minc", "0"));
        f.Children.Add(Fld("مالیات (درصد)", "tax", "0"));
        f.Children.Add(Fld("شروع تمام‌صفحه (۱ یا ۰)", "max", "1"));
        f.Children.Add(Fld("مخزن GitHub برای اطلاع از نسخه جدید (user/repo)", "repo", ""));
        var ib = new StackPanel { Orientation = Orientation.Horizontal };
        ib.Children.Add(Bt("🖼 تغییر آیکون برنامه", ChooseIcon));
        ib.Children.Add(Bt("حذف آیکون سفارشی", () => { Db.Set("icon", ""); Icon = null; }));
        f.Children.Add(ib);
        root.Children.Add(Cd(f));
        root.Children.Add(Mgr("میزهای بیلیارد", "tbl", "rate", "نرخ ساعتی", 120000));
        root.Children.Add(Mgr("منوی کافه", "menu", "price", "قیمت", 30000));
        var d = new StackPanel();
        d.Children.Add(Tx("اطلاعات", 16, null, true));
        d.Children.Add(Tx("همه‌چیز خودکار و فوری داخل خود برنامه ذخیره می‌شود و محدودیتی ندارد. با دکمه‌ی زیر همه‌ی اطلاعات (تاریخ‌ها، قیمت‌ها، جلسه‌ها، خریدها) در یک فایل ذخیره می‌شود تا جای دیگر بدهی؛ و با «دریافت اطلاعات» فایل مشابه را به اطلاعات این برنامه اضافه می‌کنی (چیزی پاک نمی‌شود).", 12, MU));
        var db = new StackPanel { Orientation = Orientation.Horizontal };
        db.Children.Add(Bt("📤 ارسال / خروجی اطلاعات", Export, Acc, DARK));
        db.Children.Add(Bt("📥 دریافت اطلاعات", Import));
        d.Children.Add(db);
        d.Children.Add(Tx("نسخه " + typeof(MainWin).Assembly.GetName().Version + "  ·  محل ذخیره: " + Db.Dir, 11, MU));
        root.Children.Add(Cd(d));
        return root;
    }

    void ChooseIcon()
    {
        var d = new OpenFileDialog { Filter = "Image|*.ico;*.png;*.jpg" };
        if (d.ShowDialog() != true) return;
        try
        {
            var dst = Path.Combine(Db.Dir, "icon" + Path.GetExtension(d.FileName));
            File.Copy(d.FileName, dst, true);
            Db.Set("icon", dst);
            SetIcon();
        }
        catch (Exception x) { MessageBox.Show(x.Message); }
    }

    void Export()
    {
        var d = new SaveFileDialog { Filter = "Billiard Suite data|*.bsd", FileName = "BilliardSuite-" + DateTime.Now.ToString("yyyyMMdd") };
        if (d.ShowDialog() != true) return;
        try
        {
            if (File.Exists(d.FileName)) File.Delete(d.FileName);
            Db.Exec("vacuum into '" + d.FileName.Replace("'", "''") + "'");
            MessageBox.Show("✅ همه اطلاعات در فایل ذخیره شد.");
        }
        catch (Exception x) { MessageBox.Show(x.Message); }
    }

    void Import()
    {
        var d = new OpenFileDialog { Filter = "Billiard Suite data|*.bsd;*.db" };
        if (d.ShowDialog() != true) return;
        try
        {
            double s0 = Db.Sum("select count(*) from sales"), p0 = Db.Sum("select count(*) from purchases");
            Db.Exec("attach database '" + d.FileName.Replace("'", "''") + "' as o");
            try
            {
                foreach (var t in new[] { "sales", "purchases", "products", "menu" })
                    Db.Exec("insert or ignore into " + t + " select * from o." + t);
            }
            finally { Db.Exec("detach database o"); }
            double s1 = Db.Sum("select count(*) from sales"), p1 = Db.Sum("select count(*) from purchases");
            MessageBox.Show("✅ اضافه شد: " + U.F(s1 - s0) + " جلسه/فروش و " + U.F(p1 - p0) + " خرید جدید.");
            Build();
        }
        catch (Exception x) { MessageBox.Show("فایل معتبر نیست: " + x.Message); }
    }

    async void CheckUpdate()
    {
        try
        {
            var repo = Db.Get("repo", "");
            if (repo == "") return;
            using var h = new HttpClient();
            h.DefaultRequestHeaders.UserAgent.ParseAdd("BilliardSuite");
            var j = await h.GetStringAsync("https://api.github.com/repos/" + repo + "/releases/latest");
            var tag = System.Text.Json.JsonDocument.Parse(j).RootElement.GetProperty("tag_name").GetString().TrimStart('v');
            if (Version.Parse(tag) > typeof(MainWin).Assembly.GetName().Version &&
                MessageBox.Show("نسخه جدید " + tag + " آماده است. صفحه دانلود باز شود؟", "به‌روزرسانی", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo("https://github.com/" + repo + "/releases/latest") { UseShellExecute = true });
        }
        catch { }
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        try { Db.Init(); }
        catch (Exception e) { MessageBox.Show("خطا در پایگاه داده: " + e.Message); return; }
        var app = new Application();
        app.DispatcherUnhandledException += (o, e) => { MessageBox.Show(e.Exception.Message); e.Handled = true; };
        app.Run(new MainWin());
    }
}
