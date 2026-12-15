using System.Text;

namespace PMTD.BanQuyen.Tests;

/// <summary>Nghiệp vụ LicenseAuthority: đăng nhập, thiết lập, cấp phát, nhật ký.</summary>
public sealed class CapPhepTests : IDisposable
{
    private const string MK_KY = "mat-khau-gia-khoa-ky";
    private const string MK_PH = "mat-khau-gia-phuc-hoi";
    private readonly MoiTruongGia _mt = new();
    private DateTimeOffset _gio = new(2026, 11, 29, 8, 0, 0, TimeSpan.FromHours(7));
    public void Dispose() => _mt.Dispose();

    private DichVuCapPhep TaoDichVu(string ten = "chihuy") => new(_mt.P(ten, "DuLieu"), () => _gio);

    private string TepKhoaDuLieu(string ten = "khoa.pmtdkey")
    {
        string p = _mt.P("nguon", ten);
        TepNguyenTu.Ghi(p, Encoding.UTF8.GetBytes(MoiTruongGia.KhoaGia.TaoNoiDungTepKhoa()));
        return p;
    }

    private DichVuCapPhep DaThietLap()
    {
        DichVuCapPhep dv = TaoDichVu();
        dv.ThietLapMoi(TepKhoaDuLieu(), "BO-1", _mt.P("usb-ch"), MK_KY, MK_PH, dv.VaultMacDinh);
        return dv;
    }

    private string TepYeuCau(MoiTruongGia.May may)
    {
        string p = _mt.P("usb-chuyen", Guid.NewGuid().ToString("N") + ".pmtdreq");
        TepNguyenTu.Ghi(p, may.TaoYeuCau());
        return p;
    }

    [Fact]
    public void Mat_khau_mac_dinh_vao_duoc_va_bat_buoc_doi()
    {
        TaiKhoanQuanTri tk = TaoDichVu().TaiKhoan;
        Assert.True(tk.PhaiDoiMatKhau);
        Assert.True(tk.DangNhap("0000").ThanhCong);
        Assert.Throws<LoiBanQuyen>(() => tk.DoiMatKhau("0000", "123", "123"));
        Assert.Throws<LoiBanQuyen>(() => tk.DoiMatKhau("0000", "mat-khau-moi", "khac"));
        tk.DoiMatKhau("0000", "mat-khau-moi", "mat-khau-moi");
        Assert.False(tk.PhaiDoiMatKhau);
        Assert.False(tk.DangNhap("0000").ThanhCong);
        Assert.True(tk.DangNhap("mat-khau-moi").ThanhCong);
    }

    [Fact]
    public void Sai_nam_lan_thi_khoa_tam_ke_ca_mo_lai_phan_mem()
    {
        for (int i = 0; i < 5; i++) Assert.False(TaoDichVu().TaiKhoan.DangNhap("sai").ThanhCong);
        Assert.False(TaoDichVu().TaiKhoan.DangNhap("0000").ThanhCong);
        _gio += TimeSpan.FromMinutes(6);
        Assert.True(TaoDichVu().TaiKhoan.DangNhap("0000").ThanhCong);
    }

    [Fact]
    public void Mat_khau_khong_luu_dang_ro_va_cau_hinh_hong_khong_ve_mac_dinh()
    {
        DichVuCapPhep dv = TaoDichVu();
        dv.TaiKhoan.DoiMatKhau("0000", "bi-mat-giao-dien", "bi-mat-giao-dien");
        string tep = Path.Combine(dv.ThuMucDuLieu, "cauhinh.json");
        Assert.DoesNotContain("bi-mat-giao-dien", File.ReadAllText(tep));
        File.WriteAllText(tep, "{hong");
        Assert.Throws<LoiBanQuyen>(() => dv.TaiKhoan.DangNhap("0000"));
    }

    [Fact]
    public void Thiet_lap_roi_cap_phat_thi_may_nhan_dung_khoa_va_co_nhat_ky()
    {
        DichVuCapPhep dv = DaThietLap();
        Assert.True(dv.DaThietLap);
        byte[] congKhai = Convert.FromBase64String(File.ReadAllText(dv.TepCongKhai));

        var may = _mt.TaoMay("B");
        var phanMem = new QuanLyBanQuyen(may.ThuMuc, congKhai, new BaoVeGia());
        string yc = _mt.P("usb-chuyen", "b.pmtdreq");
        using (KhoaThietBi k = phanMem.KhoaMay.NapHoacTao())
            TepNguyenTu.Ghi(yc, XuLyYeuCau.Tao(k, "1.0", null, "MAY-B", "canbo", true));

        ThongTinYeuCau t = dv.DocYeuCau(yc);
        Assert.Empty(t.DaCapTruocDay);
        string thuMuc = _mt.P("xuat");
        Directory.CreateDirectory(thuMuc);
        string tep = dv.CapPhat(t, thuMuc, MK_KY, MK_PH);

        KetQuaBanQuyen kq = phanMem.NhapGiayPhep(tep);
        Assert.True(kq.HopLe, kq.ThongBao);
        Assert.Equal(MoiTruongGia.KhoaGia, kq.Khoa);

        BanGhiCapPhat b = Assert.Single(dv.NhatKy.DocTatCa());
        Assert.Equal("Thành công", b.KetQua);
        Assert.Equal(t.MaMay, b.MaMay);
        Assert.Equal(kq.GiayPhep!.MaGiayPhep, b.MaGiayPhep);
        Assert.Single(dv.DocYeuCau(yc).DaCapTruocDay);
    }

    [Fact]
    public void Sai_mat_khau_khoa_khong_xuat_tep_nhung_co_nhat_ky_that_bai()
    {
        DichVuCapPhep dv = DaThietLap();
        ThongTinYeuCau t = dv.DocYeuCau(TepYeuCau(_mt.TaoMay("B")));
        string thuMuc = _mt.P("xuat");
        Directory.CreateDirectory(thuMuc);
        Assert.Throws<LoiBanQuyen>(() => dv.CapPhat(t, thuMuc, "sai-mat-khau-day", MK_PH));
        Assert.Empty(Directory.GetFiles(thuMuc));
        Assert.StartsWith("Thất bại", Assert.Single(dv.NhatKy.DocTatCa()).KetQua);
    }

    [Fact]
    public void Chep_LicenseAuthority_sang_may_khac_khong_co_USB_thi_khong_cap_duoc()
    {
        DichVuCapPhep dv = DaThietLap();
        ThongTinYeuCau t = dv.DocYeuCau(TepYeuCau(_mt.TaoMay("B")));
        Directory.Move(_mt.P("usb-ch"), _mt.P("usb-da-rut"));
        string thuMuc = _mt.P("xuat");
        Directory.CreateDirectory(thuMuc);
        Assert.Throws<LoiBanQuyen>(() => dv.CapPhat(t, thuMuc, MK_KY, MK_PH));
        Assert.Empty(Directory.GetFiles(thuMuc));
    }

    [Fact]
    public void Nhat_ky_va_du_lieu_cong_cu_khong_chua_bi_mat()
    {
        DichVuCapPhep dv = DaThietLap();
        ThongTinYeuCau t = dv.DocYeuCau(TepYeuCau(_mt.TaoMay("B")));
        string thuMuc = _mt.P("xuat");
        Directory.CreateDirectory(thuMuc);
        dv.CapPhat(t, thuMuc, MK_KY, MK_PH);
        string tatCa = string.Concat(Directory.GetFiles(dv.ThuMucDuLieu).Select(File.ReadAllText));
        foreach (string biMat in new[] { MK_KY, MK_PH, MoiTruongGia.KhoaGia.Khoa1, "PRIVATE KEY" })
            Assert.DoesNotContain(biMat, tatCa);
    }

    [Fact]
    public void Tep_khoa_du_lieu_hong_thi_khong_sinh_khoa()
    {
        DichVuCapPhep dv = TaoDichVu();
        string hong = _mt.P("nguon", "hong.pmtdkey");
        TepNguyenTu.Ghi(hong, Encoding.UTF8.GetBytes("khong phai tep khoa"));
        Assert.Throws<LoiBanQuyen>(() => dv.ThietLapMoi(hong, "BO-1", _mt.P("usb-ch"), MK_KY, MK_PH, dv.VaultMacDinh));
        Assert.False(Directory.Exists(_mt.P("usb-ch")));
        Assert.False(dv.DaThietLap);
    }

    [Fact]
    public void Hai_mat_khau_khoa_trung_nhau_bi_tu_choi()
    {
        DichVuCapPhep dv = TaoDichVu();
        Assert.Throws<LoiBanQuyen>(() =>
            dv.ThietLapMoi(TepKhoaDuLieu(), "BO-1", _mt.P("usb-ch"), MK_KY, MK_KY, dv.VaultMacDinh));
    }

    [Fact]
    public void Thu_phuc_hoi_va_lien_ket_bo_khoa_tren_may_khac()
    {
        DichVuCapPhep dv = DaThietLap();
        Assert.StartsWith("ĐẠT", dv.KiemTraPhucHoi(MK_PH, TepKhoaDuLieu()));
        string khac = _mt.P("nguon", "khac.pmtdkey");
        TepNguyenTu.Ghi(khac, Encoding.UTF8.GetBytes(
            (MoiTruongGia.KhoaGia with { Khoa1 = "khac" }).TaoNoiDungTepKhoa()));
        Assert.Throws<LoiBanQuyen>(() => dv.KiemTraPhucHoi(MK_PH, khac));

        DichVuCapPhep mayMoi = TaoDichVu("chihuy-may-moi");
        mayMoi.LienKetCoSan(_mt.P("usb-ch"), MK_KY, MK_PH, dv.VaultMacDinh);
        Assert.True(mayMoi.DaThietLap);
        Assert.Equal(File.ReadAllText(dv.TepCongKhai), File.ReadAllText(mayMoi.TepCongKhai));
    }
}
