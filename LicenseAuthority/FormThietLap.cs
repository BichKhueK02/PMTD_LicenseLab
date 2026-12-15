using Krypton.Toolkit;
using PMTD.BanQuyen;
using PMTD.CapPhep;

namespace LicenseAuthority;

/// <summary>Thiết lập một lần: sinh bộ khóa, tạo Vault, thử phục hồi.</summary>
internal sealed class FormThietLap : KryptonForm
{
    private readonly DichVuCapPhep _dichVu;
    private readonly KryptonTextBox _tepKhoaDuLieu = GiaoDien.ONhap(chiDoc: true);
    private readonly KryptonTextBox _maBoDuLieu = GiaoDien.ONhap();
    private readonly KryptonTextBox _thuMucKhoa = GiaoDien.ONhap(chiDoc: true);
    private readonly KryptonTextBox _vault = GiaoDien.ONhap(chiDoc: true);
    private readonly KryptonTextBox _mkKy = GiaoDien.ONhap(matKhau: true);
    private readonly KryptonTextBox _mkKyLai = GiaoDien.ONhap(matKhau: true);
    private readonly KryptonTextBox _mkPh = GiaoDien.ONhap(matKhau: true);
    private readonly KryptonTextBox _mkPhLai = GiaoDien.ONhap(matKhau: true);
    private readonly KryptonWrapLabel _trangThai = GiaoDien.NhanNhieuDong(660);
    private bool _dangChay;

    public FormThietLap(DichVuCapPhep dichVu)
    {
        _dichVu = dichVu;
        GiaoDien.ChuanBiForm(this, "Thiết lập khóa và Vault", 700);

        var chonKhoaDuLieu = GiaoDien.Nut("Chọn tệp", 110);
        var chonThuMuc = GiaoDien.Nut("Chọn thư mục", 110);
        var chonVault = GiaoDien.Nut("Chọn Vault", 110);
        var tao = GiaoDien.Nut("TẠO BỘ KHÓA VÀ VAULT", 190);
        var lienKet = GiaoDien.Nut("DÙNG BỘ KHÓA CÓ SẴN", 210);
        var kiemTra = GiaoDien.Nut("THỬ PHỤC HỒI", 140);

        var bang = GiaoDien.Bang(GiaoDien.CotTuDong(), GiaoDien.CotGian(), GiaoDien.CotTuDong());
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Tệp khóa dữ liệu (.pmtdkey):"), _tepKhoaDuLieu, chonKhoaDuLieu);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mã bộ dữ liệu:"), _maBoDuLieu);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Thư mục 2 khóa (trên USB):"), _thuMucKhoa, chonThuMuc);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Nơi lưu Vault:"), _vault, chonVault);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu khóa ký:"), _mkKy);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Nhập lại:"), _mkKyLai);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu khóa phục hồi:"), _mkPh);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Nhập lại:"), _mkPhLai);
        GiaoDien.ThemCaDong(bang, GiaoDien.HangNut(tao, lienKet, kiemTra));
        GiaoDien.ThemCaDong(bang, _trangThai);

        CauHinh ch = dichVu.CauHinh.Doc();
        _vault.Text = ch.TepVault ?? dichVu.VaultMacDinh;
        _thuMucKhoa.Text = Path.GetDirectoryName(ch.TepKhoaKy) ?? "";
        _trangThai.Text = dichVu.DaThietLap
            ? "Đã thiết lập. Dùng \"Thử phục hồi\" định kỳ để chắc Vault còn mở được."
            : $"Hai mật khẩu phải khác nhau, mỗi cái từ {CoQuanCapPhep.DO_DAI_MAT_KHAU_TOI_THIEU} ký tự. " +
              "Quên mật khẩu thì không lấy lại được.";

        chonKhoaDuLieu.Click += (_, _) =>
        {
            using var hop = new OpenFileDialog { Filter = "Tệp khóa dữ liệu (*.pmtdkey)|*.pmtdkey", CheckFileExists = true };
            if (hop.ShowDialog(this) == DialogResult.OK) _tepKhoaDuLieu.Text = hop.FileName;
        };
        chonThuMuc.Click += (_, _) =>
        {
            using var hop = new FolderBrowserDialog { Description = "Thư mục chứa 2 tệp khóa", UseDescriptionForTitle = true };
            if (hop.ShowDialog(this) == DialogResult.OK) _thuMucKhoa.Text = hop.SelectedPath;
        };
        chonVault.Click += (_, _) =>
        {
            using var hop = new SaveFileDialog
            {
                Filter = "Vault (*.pmtdvault)|*.pmtdvault",
                FileName = HangSo.TEN_TEP_VAULT,
                OverwritePrompt = false
            };
            if (hop.ShowDialog(this) == DialogResult.OK) _vault.Text = hop.FileName;
        };

        tao.Click += async (_, _) =>
        {
            if (_mkKy.Text != _mkKyLai.Text || _mkPh.Text != _mkPhLai.Text)
            {
                GiaoDien.BaoLoi(this, "Hai lần nhập mật khẩu không giống nhau.");
                return;
            }
            if (_dichVu.DaThietLap && !GiaoDien.Hoi(this,
                    "Đã có bộ khóa đang dùng. Tạo bộ MỚI thì phần mềm ở đơn vị phải được cập nhật khóa công khai mới. Tiếp tục?"))
                return;
            (string tep, string ma, string tm, string k, string p, string v) =
                (_tepKhoaDuLieu.Text, _maBoDuLieu.Text, _thuMucKhoa.Text, _mkKy.Text, _mkPh.Text, _vault.Text);
            await ChayAsync(() =>
            {
                _dichVu.ThietLapMoi(tep, ma, tm, k, p, v);
                return "Đã tạo bộ khóa và Vault. Việc cần làm ngay: sao lưu Vault và 2 khóa ra nơi khác, " +
                       "rồi bấm \"Thử phục hồi\". Khóa công khai để nhúng vào phần mềm: " + _dichVu.TepCongKhai;
            });
        };
        lienKet.Click += async (_, _) =>
        {
            (string tm, string k, string p, string v) = (_thuMucKhoa.Text, _mkKy.Text, _mkPh.Text, _vault.Text);
            await ChayAsync(() =>
            {
                _dichVu.LienKetCoSan(tm, k, p, v);
                return "Đã liên kết bộ khóa và Vault có sẵn.";
            });
        };
        kiemTra.Click += async (_, _) =>
        {
            (string p, string tep) = (_mkPh.Text, _tepKhoaDuLieu.Text);
            await ChayAsync(() => _dichVu.KiemTraPhucHoi(p, tep));
        };
        FormClosing += (_, e) => { if (_dangChay) e.Cancel = true; };

        GiaoDien.HoanTatForm(this, bang);
    }

    private async Task ChayAsync(Func<string> viec)
    {
        if (_dangChay) return;
        _dangChay = true;
        Control nen = Controls[0];
        nen.Enabled = false;
        UseWaitCursor = true;
        _trangThai.Text = "Đang xử lý...";
        try
        {
            _trangThai.Text = await Task.Run(viec);
            GiaoDien.ThongBao(this, _trangThai.Text);
        }
        catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
        {
            _trangThai.Text = ex.Message;
            GiaoDien.BaoLoi(this, ex.Message);
        }
        finally
        {
            _dangChay = false;
            nen.Enabled = true;
            UseWaitCursor = false;
            ClientSize = new Size(ClientSize.Width, nen.Controls[0].PreferredSize.Height);
        }
    }
}

internal sealed class FormLichSu : KryptonForm
{
    public FormLichSu(DichVuCapPhep dichVu)
    {
        Text = "Lịch sử cấp phát";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.75F);
        ClientSize = new Size(1000, 460);
        StartPosition = FormStartPosition.CenterParent;

        var luoi = new KryptonDataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
        };
        foreach (string cot in new[] { "Thời gian", "Tên máy", "Mã thiết bị", "Kết quả", "Bộ dữ liệu", "Người cấp", "Mã giấy phép", "Mã yêu cầu" })
            luoi.Columns.Add(cot, cot);
        foreach (BanGhiCapPhat b in dichVu.NhatKy.DocTatCa().Reverse())
            luoi.Rows.Add(b.ThoiGian.ToString("dd/MM/yyyy HH:mm:ss"), b.TenMay, b.MaMay, b.KetQua, b.MaBoDuLieu,
                b.TaiKhoan, b.MaGiayPhep, b.MaYeuCau);
        Controls.Add(luoi);
    }
}
