using Krypton.Toolkit;
using PMTD.BanQuyen;
using PMTD.CapPhep;

namespace LicenseAuthority;

internal sealed class FormCapPhat : KryptonForm
{
    private readonly DichVuCapPhep _dichVu;
    private readonly KryptonTextBox _tepYeuCau = GiaoDien.ONhap(chiDoc: true);
    private readonly KryptonTextBox _thuMucXuat = GiaoDien.ONhap(chiDoc: true);
    private readonly KryptonWrapLabel _sanPham = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _tenMay = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _maMay = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _maYeuCau = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _xacMinh = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _luuY = GiaoDien.NhanNhieuDong(560);
    private readonly KryptonWrapLabel _trangThai = GiaoDien.NhanNhieuDong(690);
    private readonly KryptonButton _chonTep = GiaoDien.Nut("CHỌN TỆP YÊU CẦU", 170);
    private readonly KryptonButton _chonThuMuc = GiaoDien.Nut("CHỌN THƯ MỤC", 170);
    private readonly KryptonButton _capPhat = GiaoDien.Nut("CẤP PHÁT BẢN QUYỀN", 220);
    private ThongTinYeuCau? _yeuCau;
    private bool _dangCap;

    public FormCapPhat(DichVuCapPhep dichVu)
    {
        _dichVu = dichVu;
        GiaoDien.ChuanBiForm(this, "License Authority", 740);
        MinimizeBox = true;

        var tieuDe = GiaoDien.Nhan("LICENSE AUTHORITY", dam: true);
        tieuDe.StateCommon.ShortText.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        tieuDe.StateCommon.ShortText.TextH = PaletteRelativeAlign.Center;
        tieuDe.AutoSize = false;
        tieuDe.Height = 40;
        tieuDe.Margin = new Padding(3);
        tieuDe.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        var bang = GiaoDien.Bang(GiaoDien.CotGian(), GiaoDien.CotTuDong());
        GiaoDien.ThemCaDong(bang, tieuDe);
        GiaoDien.ThemDong(bang, _tepYeuCau, _chonTep);

        var thongTin = GiaoDien.Bang(GiaoDien.CotTuDong(), GiaoDien.CotGian());
        thongTin.Padding = new Padding(8, 4, 8, 4);
        thongTin.Dock = DockStyle.Fill;
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Tên sản phẩm:"), _sanPham);
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Tên máy:"), _tenMay);
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Mã thiết bị:"), _maMay);
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Mã yêu cầu:"), _maYeuCau);
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Trạng thái xác minh:"), _xacMinh);
        GiaoDien.ThemDong(thongTin, GiaoDien.Nhan("Lưu ý:"), _luuY);
        var khung = new KryptonGroupBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            AutoSize = true,
            Margin = new Padding(3, 8, 3, 8)
        };
        khung.Values.Heading = "Thông tin thiết bị";
        khung.Panel.Controls.Add(thongTin);
        khung.MinimumSize = new Size(0, 210);
        GiaoDien.ThemCaDong(bang, khung);

        GiaoDien.ThemDong(bang, _thuMucXuat, _chonThuMuc);
        _capPhat.Anchor = AnchorStyles.None;
        _capPhat.Size = new Size(260, 42);
        _capPhat.Margin = new Padding(3, 10, 3, 10);
        GiaoDien.ThemCaDong(bang, _capPhat);
        GiaoDien.ThemCaDong(bang, _trangThai);

        GiaoDien.ThemCaDong(bang, GiaoDien.HangNut(
            LienKet("Thiết lập khóa", MoThietLap),
            LienKet("Lịch sử cấp phát", () => { using var f = new FormLichSu(_dichVu); f.ShowDialog(this); }),
            LienKet("Đổi mật khẩu", () => { using var f = new FormDoiMatKhau(_dichVu); f.ShowDialog(this); })));

        _chonTep.Click += (_, _) => ChonTepYeuCau();
        _chonThuMuc.Click += (_, _) => ChonThuMucXuat();
        _capPhat.Click += async (_, _) => await BamCapPhatAsync();
        FormClosing += (_, e) => { if (_dangCap) e.Cancel = true; };

        GiaoDien.HoanTatForm(this, bang);

        if (_dichVu.CauHinh.Doc().ThuMucXuat is { } cu && Directory.Exists(cu)) _thuMucXuat.Text = cu;
        XoaThongTin();
        _trangThai.Text = _dichVu.DaThietLap
            ? "Sẵn sàng. Chọn tệp yêu cầu cấp khóa."
            : "Chưa thiết lập khóa và Vault. Bấm \"Thiết lập khóa\" trước.";
    }

    private KryptonLinkLabel LienKet(string chu, Action lam)
    {
        var l = new KryptonLinkLabel { Text = chu, AutoSize = true, Margin = new Padding(14, 3, 0, 0) };
        l.LinkClicked += (_, _) =>
        {
            if (_dangCap) return;
            try { lam(); }
            catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
            {
                GiaoDien.BaoLoi(this, ex.Message);
            }
        };
        return l;
    }

    private void MoThietLap()
    {
        using var f = new FormThietLap(_dichVu);
        f.ShowDialog(this);
        _trangThai.Text = _dichVu.DaThietLap ? "Đã thiết lập khóa và Vault." : "Chưa thiết lập khóa và Vault.";
        CapNhatNut();
    }

    private void ChonTepYeuCau()
    {
        using var hop = new OpenFileDialog
        {
            Title = "Chọn tệp yêu cầu cấp khóa",
            Filter = "Yêu cầu cấp khóa (*.pmtdreq)|*.pmtdreq",
            CheckFileExists = true
        };
        if (hop.ShowDialog(this) == DialogResult.OK) NapYeuCau(hop.FileName);
    }

    private void ChonThuMucXuat()
    {
        using var hop = new FolderBrowserDialog { Description = "Chọn thư mục xuất tệp khóa", UseDescriptionForTitle = true };
        if (Directory.Exists(_thuMucXuat.Text)) hop.InitialDirectory = _thuMucXuat.Text;
        if (hop.ShowDialog(this) == DialogResult.OK) DatThuMucXuat(hop.SelectedPath);
    }

    internal void DatThuMucXuat(string thuMuc)
    {
        _thuMucXuat.Text = thuMuc;
        CapNhatNut();
    }

    internal void NapYeuCau(string tep)
    {
        XoaThongTin();
        _tepYeuCau.Text = tep;
        try
        {
            ThongTinYeuCau t = _dichVu.DocYeuCau(tep);
            _yeuCau = t;
            _sanPham.Text = $"{t.YeuCau.MaSanPham} {t.YeuCau.PhienBanPhanMem}";
            _tenMay.Text = $"{t.YeuCau.TenMay} (tài khoản {t.YeuCau.TenTaiKhoan})";
            _maMay.Text = t.MaMay;
            _maYeuCau.Text = t.YeuCau.MaYeuCau;
            _xacMinh.Text = "HỢP LỆ: chữ ký đúng, máy gửi yêu cầu giữ khóa riêng tương ứng.";

            var luuY = new List<string>();
            if (t.DaCapTruocDay.Count > 0)
                luuY.Add($"Đã cấp {t.DaCapTruocDay.Count} lần cho máy/yêu cầu này, gần nhất " +
                         $"{t.DaCapTruocDay.Max(b => b.ThoiGian):dd/MM/yyyy HH:mm}.");
            if (!t.YeuCau.CoMaPhanCungRieng)
                luuY.Add("Bo mạch máy này không có mã riêng: không chặn được việc ghost sang máy cùng loại.");
            _luuY.Text = luuY.Count == 0 ? "Không có." : string.Join(Environment.NewLine, luuY);
            _trangThai.Text = "Đối chiếu tên máy và mã thiết bị với người gửi trước khi cấp.";
        }
        catch (LoiBanQuyen ex)
        {
            _xacMinh.Text = "KHÔNG HỢP LỆ";
            _trangThai.Text = ex.Message;
        }
        CapNhatNut();
    }

    private void XoaThongTin()
    {
        _yeuCau = null;
        foreach (KryptonWrapLabel n in new[] { _sanPham, _tenMay, _maMay, _maYeuCau, _luuY }) n.Text = "—";
        _xacMinh.Text = "Chưa có tệp yêu cầu";
        CapNhatNut();
    }

    private void CapNhatNut()
    {
        _chonTep.Enabled = _chonThuMuc.Enabled = !_dangCap;
        _capPhat.Enabled = !_dangCap && _yeuCau != null && Directory.Exists(_thuMucXuat.Text) && _dichVu.DaThietLap;
    }

    private async Task BamCapPhatAsync()
    {
        if (_yeuCau is not { } t || _dangCap) return;
        string thuMuc = _thuMucXuat.Text;
        if (!GiaoDien.Hoi(this, $"Cấp bản quyền cho máy:\n\nTên máy: {t.YeuCau.TenMay}\nMã thiết bị: {t.MaMay}\n\n" +
                                "Đã đối chiếu đúng với người gửi?")) return;
        if (File.Exists(Path.Combine(thuMuc, HangSo.TEN_TEP_GIAY_PHEP)) &&
            !GiaoDien.Hoi(this, "Thư mục xuất đã có tệp khóa. Ghi đè?")) return;

        using var hoi = new FormMatKhauKhoa();
        if (hoi.ShowDialog(this) != DialogResult.OK) return;
        (string ky, string phucHoi) = (hoi.MatKhauKy, hoi.MatKhauPhucHoi);

        _dangCap = true;
        UseWaitCursor = true;
        CapNhatNut();
        _trangThai.Text = "Đang cấp phát...";
        try
        {
            string tep = await Task.Run(() => _dichVu.CapPhat(t, thuMuc, ky, phucHoi));
            _trangThai.Text = "ĐÃ CẤP. Gửi tệp này cho máy yêu cầu: " + tep;
        }
        catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
        {
            _trangThai.Text = "Cấp phát thất bại: " + ex.Message;
            GiaoDien.BaoLoi(this, ex.Message);
        }
        finally
        {
            _dangCap = false;
            UseWaitCursor = false;
            CapNhatNut();
        }
    }
}

/// <summary>Hỏi mật khẩu của hai tệp khóa mỗi lần cấp phát; không lưu lại ở đâu.</summary>
internal sealed class FormMatKhauKhoa : KryptonForm
{
    private readonly KryptonTextBox _ky = GiaoDien.ONhap(matKhau: true);
    private readonly KryptonTextBox _phucHoi = GiaoDien.ONhap(matKhau: true);
    public string MatKhauKy => _ky.Text;
    public string MatKhauPhucHoi => _phucHoi.Text;

    public FormMatKhauKhoa()
    {
        GiaoDien.ChuanBiForm(this, "Mật khẩu khóa", 430);
        var ok = GiaoDien.Nut("ĐỒNG Ý", 100);
        ok.DialogResult = DialogResult.OK;
        var huy = GiaoDien.Nut("HỦY", 90);
        huy.DialogResult = DialogResult.Cancel;

        var bang = GiaoDien.Bang(GiaoDien.CotTuDong(), GiaoDien.CotGian());
        GiaoDien.ThemCaDong(bang, GiaoDien.Nhan("Cắm USB chứa khóa, rồi nhập mật khẩu:"));
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu khóa ký:"), _ky);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu khóa phục hồi:"), _phucHoi);
        GiaoDien.ThemCaDong(bang, GiaoDien.HangNut(ok, huy));
        AcceptButton = ok;
        CancelButton = huy;
        GiaoDien.HoanTatForm(this, bang);
    }
}
