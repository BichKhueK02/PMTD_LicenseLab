using Krypton.Toolkit;

namespace LicenseAuthority;

/// <summary>Dựng điều khiển Krypton thống nhất cho các form (viết tay, không dùng Designer).</summary>
internal static class GiaoDien
{
    public static void ChuanBiForm(KryptonForm form, string tieuDe, int rong)
    {
        form.SuspendLayout();
        form.AutoScaleDimensions = new SizeF(96F, 96F);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.Font = new Font("Segoe UI", 9.75F);
        form.Text = tieuDe;
        form.FormBorderStyle = FormBorderStyle.FixedSingle;
        form.MaximizeBox = false;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(rong, 100);
        try { form.Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); }
        catch (Exception ex) when (ex is ArgumentException or IOException) { }
    }

    /// <summary>Đặt bảng bố cục vào form và để form tự cao vừa nội dung.</summary>
    public static void HoanTatForm(KryptonForm form, TableLayoutPanel bang)
    {
        var nen = new KryptonPanel { Dock = DockStyle.Fill };
        nen.Controls.Add(bang);
        form.Controls.Add(nen);
        form.ResumeLayout(false);
        form.PerformLayout();
        void CanhCao() => form.ClientSize = new Size(form.ClientSize.Width, bang.PreferredSize.Height);
        form.Load += (_, _) => CanhCao();
        form.Shown += (_, _) => VeLaiNut(form);
        form.DpiChanged += (_, _) => form.BeginInvoke(CanhCao);
    }

    /// <summary>
    /// Sau khi tự co giãn theo DPI, KryptonButton vẫn vẽ theo kích thước cũ (hở mảng xám bên phải):
    /// đổi kích thước một nhịp để nó dựng lại hình.
    /// </summary>
    private static void VeLaiNut(Control cha)
    {
        foreach (Control dk in cha.Controls)
        {
            if (dk is KryptonButton nut)
            {
                Size s = nut.Size;
                nut.Size = new Size(s.Width + 1, s.Height + 1);
                nut.Size = s;
            }
            else VeLaiNut(dk);
        }
    }

    public static TableLayoutPanel Bang(params ColumnStyle[] cot)
    {
        var b = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Padding = new Padding(16, 12, 16, 12),
            ColumnCount = cot.Length
        };
        foreach (ColumnStyle c in cot) b.ColumnStyles.Add(c);
        return b;
    }

    public static ColumnStyle CotTuDong() => new(SizeType.AutoSize);
    public static ColumnStyle CotGian() => new(SizeType.Percent, 100F);

    public static KryptonLabel Nhan(string chu, bool dam = false)
    {
        var n = new KryptonLabel { Text = chu, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 5, 8, 5) };
        if (dam) n.StateCommon.ShortText.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        return n;
    }

    /// <summary>Nhãn nhiều dòng, tự xuống dòng trong bề ngang của ô bảng.</summary>
    public static KryptonWrapLabel NhanNhieuDong(int rongToiDa) => new()
    {
        AutoSize = true,
        MaximumSize = new Size(rongToiDa, 0),
        Anchor = AnchorStyles.Left,
        Margin = new Padding(2, 5, 2, 5)
    };

    public static KryptonTextBox ONhap(bool matKhau = false, bool chiDoc = false)
    {
        var o = new KryptonTextBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = new Padding(3),
            UseSystemPasswordChar = matKhau,
            ReadOnly = chiDoc
        };
        GiuLeDocONhap(o);
        return o;
    }

    /// <summary>
    /// Krypton ở DPI khác 100% nhân lặp lề trên/dưới của ô nhập khi tự co giãn (ô bị đẩy lệch xuống):
    /// giữ lề dọc luôn bằng lề ngang.
    /// </summary>
    private static void GiuLeDocONhap(KryptonTextBox o)
    {
        o.MarginChanged += (_, _) =>
        {
            Padding m = o.Margin;
            if (m.Top != m.Left || m.Bottom != m.Left) o.Margin = new Padding(m.Left, m.Left, m.Right, m.Left);
        };
    }

    public static KryptonButton Nut(string chu, int rong = 150)
    {
        var n = new KryptonButton { Text = chu, Margin = new Padding(6, 3, 3, 3), Anchor = AnchorStyles.Left };
        n.Size = new Size(rong, 32);
        return n;
    }

    public static FlowLayoutPanel HangNut(params Control[] nut)
    {
        var h = new FlowLayoutPanel
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 0, 0)
        };
        h.Controls.AddRange(nut);
        return h;
    }

    public static void ThemCaDong(TableLayoutPanel bang, Control dk)
    {
        int dong = bang.RowCount++;
        bang.Controls.Add(dk, 0, dong);
        bang.SetColumnSpan(dk, bang.ColumnCount);
    }

    public static void ThemDong(TableLayoutPanel bang, params Control?[] cot)
    {
        int dong = bang.RowCount++;
        for (int i = 0; i < cot.Length; i++)
            if (cot[i] is { } dk) bang.Controls.Add(dk, i, dong);
    }

    public static void BaoLoi(IWin32Window? chu, string noiDung)
    {
        const string td = "License Authority";
        if (chu is null)
            KryptonMessageBox.Show(noiDung, td, KryptonMessageBoxButtons.OK, KryptonMessageBoxIcon.Warning);
        else
            KryptonMessageBox.Show(chu, noiDung, td, KryptonMessageBoxButtons.OK, KryptonMessageBoxIcon.Warning);
    }

    public static void ThongBao(IWin32Window chu, string noiDung) =>
        KryptonMessageBox.Show(chu, noiDung, "License Authority", KryptonMessageBoxButtons.OK, KryptonMessageBoxIcon.Information);

    public static bool Hoi(IWin32Window chu, string noiDung) =>
        KryptonMessageBox.Show(chu, noiDung, "License Authority", KryptonMessageBoxButtons.YesNo,
            KryptonMessageBoxIcon.Question, KryptonMessageBoxDefaultButton.Button2) == DialogResult.Yes;
}
