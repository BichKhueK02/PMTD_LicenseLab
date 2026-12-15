using Krypton.Toolkit;
using PMTD.BanQuyen;
using PMTD.CapPhep;

namespace LicenseAuthority;

internal sealed class FormDangNhap : KryptonForm
{
    public FormDangNhap(DichVuCapPhep dichVu)
    {
        GiaoDien.ChuanBiForm(this, "Đăng nhập quản trị", 420);
        var matKhau = GiaoDien.ONhap(matKhau: true);
        var trangThai = GiaoDien.NhanNhieuDong(380);
        var vao = GiaoDien.Nut("ĐĂNG NHẬP", 120);
        var thoat = GiaoDien.Nut("THOÁT", 90);
        thoat.DialogResult = DialogResult.Cancel;

        var bang = GiaoDien.Bang(GiaoDien.CotTuDong(), GiaoDien.CotGian());
        GiaoDien.ThemCaDong(bang, GiaoDien.Nhan("LICENSE AUTHORITY", dam: true));
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu:"), matKhau);
        GiaoDien.ThemCaDong(bang, trangThai);
        GiaoDien.ThemCaDong(bang, GiaoDien.HangNut(vao, thoat));
        trangThai.Text = dichVu.TaiKhoan.PhaiDoiMatKhau
            ? "Lần đầu sử dụng: mật khẩu mặc định 0000, bắt buộc đổi ngay sau khi vào."
            : " ";

        vao.Click += (_, _) =>
        {
            try
            {
                bool lanDau = dichVu.TaiKhoan.PhaiDoiMatKhau;
                KetQuaDangNhap kq = dichVu.TaiKhoan.DangNhap(matKhau.Text);
                if (!kq.ThanhCong)
                {
                    trangThai.Text = kq.ThongBao;
                    matKhau.Clear();
                    matKhau.Focus();
                    return;
                }
                if (lanDau)
                {
                    using var doi = new FormDoiMatKhau(dichVu);
                    if (doi.ShowDialog(this) != DialogResult.OK)
                    {
                        trangThai.Text = "Phải đổi mật khẩu mặc định mới dùng được.";
                        return;
                    }
                }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
            {
                GiaoDien.BaoLoi(this, ex.Message);
            }
        };
        AcceptButton = vao;
        CancelButton = thoat;
        GiaoDien.HoanTatForm(this, bang);
        Shown += (_, _) => matKhau.Focus();
    }
}

internal sealed class FormDoiMatKhau : KryptonForm
{
    public FormDoiMatKhau(DichVuCapPhep dichVu)
    {
        GiaoDien.ChuanBiForm(this, "Đổi mật khẩu quản trị", 440);
        var cu = GiaoDien.ONhap(matKhau: true);
        var moi = GiaoDien.ONhap(matKhau: true);
        var lai = GiaoDien.ONhap(matKhau: true);
        var luu = GiaoDien.Nut("ĐỔI MẬT KHẨU", 130);
        var huy = GiaoDien.Nut("HỦY", 90);
        huy.DialogResult = DialogResult.Cancel;

        var bang = GiaoDien.Bang(GiaoDien.CotTuDong(), GiaoDien.CotGian());
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu hiện tại:"), cu);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Mật khẩu mới:"), moi);
        GiaoDien.ThemDong(bang, GiaoDien.Nhan("Nhập lại mật khẩu mới:"), lai);
        GiaoDien.ThemCaDong(bang, GiaoDien.Nhan($"Từ {TaiKhoanQuanTri.DO_DAI_TOI_THIEU} ký tự."));
        GiaoDien.ThemCaDong(bang, GiaoDien.HangNut(luu, huy));

        luu.Click += (_, _) =>
        {
            try
            {
                dichVu.TaiKhoan.DoiMatKhau(cu.Text, moi.Text, lai.Text);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
            {
                GiaoDien.BaoLoi(this, ex.Message);
            }
        };
        AcceptButton = luu;
        CancelButton = huy;
        GiaoDien.HoanTatForm(this, bang);
    }
}
