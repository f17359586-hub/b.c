using System.Globalization;
using Microsoft.Data.Sqlite;

static class Db
{
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BilliardSuite");
    public static string DbPath = Path.Combine(Dir, "data.db");
    static SqliteConnection c;

    public static void Init()
    {
        Directory.CreateDirectory(Dir);
        try { if (File.Exists(DbPath)) File.Copy(DbPath, DbPath + ".bak", true); } catch { }
        c = new SqliteConnection("Data Source=" + DbPath);
        c.Open();
        Exec("pragma journal_mode=wal");
        Exec("pragma synchronous=full");
        Exec(@"create table if not exists settings(k text primary key, v text);
create table if not exists tbl(id text primary key, name text, rate real, sort integer default 0, st integer default 0);
create table if not exists menu(id text primary key, name text, price real);
create table if not exists orders(id text primary key, tid text, name text, price real);
create table if not exists sales(id text primary key, tname text, st integer, en integer, ms integer, tamt real, items text, amt real, kind text, note text);
create table if not exists products(id text primary key, barcode text, name text, price real);
create table if not exists purchases(id text primary key, t integer, name text, barcode text, qty real, unit real, total real, seller text, paid integer, note text);");
        if (Q("select count(*) from tbl")[0][0].ToString() == "0")
            for (int i = 1; i <= 6; i++)
                Exec("insert into tbl(id,name,rate,sort) values(@0,@1,@2,@3)", Guid.NewGuid().ToString(), "میز " + i, 120000, i);
        if (Q("select count(*) from menu")[0][0].ToString() == "0")
            foreach (var m in new[] { ("چای", 30000), ("قهوه", 60000), ("نوشابه", 40000), ("آب معدنی", 15000) })
                Exec("insert into menu(id,name,price) values(@0,@1,@2)", Guid.NewGuid().ToString(), m.Item1, m.Item2);
    }

    public static void Close()
    {
        try { Exec("pragma wal_checkpoint(truncate)"); c.Close(); SqliteConnection.ClearAllPools(); } catch { }
    }

    public static int Exec(string sql, params object[] p)
    {
        using var m = c.CreateCommand();
        m.CommandText = sql;
        for (int i = 0; i < p.Length; i++) m.Parameters.AddWithValue("@" + i, p[i] ?? DBNull.Value);
        return m.ExecuteNonQuery();
    }

    public static List<object[]> Q(string sql, params object[] p)
    {
        using var m = c.CreateCommand();
        m.CommandText = sql;
        for (int i = 0; i < p.Length; i++) m.Parameters.AddWithValue("@" + i, p[i] ?? DBNull.Value);
        var l = new List<object[]>();
        using var r = m.ExecuteReader();
        while (r.Read()) { var a = new object[r.FieldCount]; r.GetValues(a); l.Add(a); }
        return l;
    }

    public static double Sum(string sql, params object[] p) => Convert.ToDouble(Q(sql, p)[0][0], CultureInfo.InvariantCulture);
    public static string Get(string k, string d) { var r = Q("select v from settings where k=@0", k); return r.Count > 0 ? r[0][0].ToString() : d; }
    public static void Set(string k, string v) => Exec("insert or replace into settings(k,v) values(@0,@1)", k, v);
}

static class U
{
    static PersianCalendar pc = new PersianCalendar();

    public static string P(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in s)
        {
            if (ch >= '0' && ch <= '9') sb.Append((char)('۰' + (ch - '0')));
            else if (ch == ',') sb.Append('٬');
            else sb.Append(ch);
        }
        return sb.ToString();
    }
    public static string F(double n) => P(Math.Round(n).ToString("N0", CultureInfo.InvariantCulture));
    public static double N(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        var sb = new System.Text.StringBuilder();
        foreach (var ch in s)
        {
            if (ch >= '۰' && ch <= '۹') sb.Append((char)('0' + (ch - '۰')));
            else if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
            else if (ch == '٫') sb.Append('.');
            else if (ch != ',' && ch != '٬' && ch != ' ') sb.Append(ch);
        }
        double.TryParse(sb.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v);
        return v;
    }
    public static DateTime D(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
    public static long M(DateTime d) => new DateTimeOffset(d).ToUnixTimeMilliseconds();
    public static string Dt(long ms) { var d = D(ms); return P(pc.GetYear(d) + "/" + pc.GetMonth(d).ToString("00") + "/" + pc.GetDayOfMonth(d).ToString("00") + " " + d.ToString("HH:mm", CultureInfo.InvariantCulture)); }
    public static string Dur(long ms) { long m = ms / 60000; return P((m / 60) + ":" + (m % 60).ToString("00")); }
    public static int PD(DateTime d) => pc.GetDayOfMonth(d);
    public static DateTime AddM(DateTime d, int n) => pc.AddMonths(d, n);
    static DateTime MS(DateTime d) => pc.ToDateTime(pc.GetYear(d), pc.GetMonth(d), 1, 0, 0, 0, 0);
    static DateTime YS(DateTime d) => pc.ToDateTime(pc.GetYear(d), 1, 1, 0, 0, 0, 0);
    public static (DateTime a, DateTime b, DateTime c) Rg(string p)
    {
        var z = DateTime.Today;
        if (p == "day") return (z, z.AddDays(1), z.AddDays(-1));
        if (p == "week") { var a = z.AddDays(-6); return (a, z.AddDays(1), a.AddDays(-7)); }
        if (p == "month") { var a = MS(z); return (a, AddM(a, 1), AddM(a, -1)); }
        { var a = YS(z); return (a, AddM(a, 12), AddM(a, -12)); }
    }
    public static double Cost(double rate, long st, long en)
    {
        double min = (en - st) / 60000.0;
        if (min <= 0) return 0;
        double step = Math.Max(1, Math.Floor(N(Db.Get("step", "1"))));
        double cost = rate * (Math.Ceiling(min / step) * step) / 60.0;
        double minc = N(Db.Get("minc", "0"));
        return cost < minc ? minc : cost;
    }
}
