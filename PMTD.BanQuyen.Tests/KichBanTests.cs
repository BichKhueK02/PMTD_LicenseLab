using System.Text;
using System.Text.Json.Nodes;

namespace PMTD.BanQuyen.Tests;

/// <summary>Các tình huống ở mục 10 của tài liệu hướng dẫn.</summary>
public sealed class KichBanTests : IDisposable
{
    private readonly MoiTruongGia _mt = new();
    public void Dispose() => _mt.Dispose();

    [Fact]
    public void May_moi_chua_co_giay_phep_thi_bao_can_cap_khoa()
    {
        Assert.Equal(TrangThaiBanQuyen.ChuaCoGiayPhep, _mt.TaoMay("A").QuanLy.KiemTraKhiKhoiDong().TrangThai);
    }

    [Fact]
    public void May_duoc_cap_nhan_dung_khoa_du_lieu_cu_va_luu_hai_ban()
    {
        var a = _mt.TaoMay("A");
        Assert.True(a.XinVaNhap().HopLe);
        KetQuaBanQuyen kq = a.QuanLy.KiemTraKhiKhoiDong();
        Assert.True(kq.HopLe);
        Assert.Equal(MoiTruongGia.KhoaGia, kq.Khoa);
        Assert.Equal(File.ReadAllBytes(a.QuanLy.DuongDanChinh), File.ReadAllBytes(a.QuanLy.DuongDanDuPhong));
    }

    [Fact]
    public void Chep_A_sang_B_khong_dung_duoc_cho_den_khi_B_duoc_cap_rieng()
    {
        var a = _mt.TaoMay("A");
        var b = _mt.TaoMay("B");
        a.XinVaNhap();
        a.ChepThuMucSang(b);

        Assert.Equal(TrangThaiBanQuyen.ChuaCoKhoaThietBi, b.QuanLy.KiemTraKhiKhoiDong().TrangThai);
        b.TaoYeuCau();   // B đã có khóa thiết bị nhưng giấy phép vẫn là của A
        KetQuaBanQuyen truoc = b.QuanLy.KiemTraKhiKhoiDong();
        Assert.Equal(TrangThaiBanQuyen.GiayPhepKhongHopLe, truoc.TrangThai);
        Assert.Null(truoc.Khoa);

        Assert.True(b.XinVaNhap().HopLe);
        Assert.Equal(MoiTruongGia.KhoaGia, b.QuanLy.KiemTraKhiKhoiDong().Khoa);
    }

    [Fact]
    public void Chuyen_tiep_nhieu_doi_may_van_nhan_dung_mot_khoa_du_lieu()
    {
        var truoc = _mt.TaoMay("0");
        truoc.XinVaNhap();
        for (int i = 1; i <= 5; i++)
        {
            var sau = _mt.TaoMay(i.ToString());
            truoc.ChepThuMucSang(sau);
            Assert.True(sau.XinVaNhap().HopLe);
            Assert.Equal(MoiTruongGia.KhoaGia, sau.QuanLy.KiemTraKhiKhoiDong().Khoa);
            truoc = sau;
        }
    }

    [Fact]
    public void B_dung_giay_phep_cua_A_bi_tu_choi_va_khong_ghi_gi()
    {
        var a = _mt.TaoMay("A");
        var b = _mt.TaoMay("B");
        byte[] phepA = _mt.CapPhep(a.TaoYeuCau());
        b.TaoYeuCau();
        Assert.False(b.QuanLy.NhapGiayPhep(b.LuuNgoai(phepA)).HopLe);
        Assert.False(File.Exists(b.QuanLy.DuongDanChinh));
        Assert.False(File.Exists(b.QuanLy.DuongDanDuPhong));
    }

    [Fact]
    public void H_chep_ca_thu_muc_hoac_rieng_tep_khoa_cua_B_khong_doc_duoc()
    {
        var b = _mt.TaoMay("B");
        var h = _mt.TaoMay("H");
        b.XinVaNhap();
        b.ChepThuMucSang(h);
        h.TaoYeuCau();
        Assert.Null(h.QuanLy.KiemTraKhiKhoiDong().Khoa);
        Assert.False(h.QuanLy.NhapGiayPhep(b.QuanLy.DuongDanChinh).HopLe);
    }

    [Theory]
    [InlineData("DauVanTay")]
    [InlineData("TenMay")]
    [InlineData("MaBoDuLieu")]
    [InlineData("HetHan")]
    [InlineData("MaKiemTraKhoa")]
    public void Sua_bat_ky_truong_nao_cua_giay_phep_deu_bi_tu_choi(string truong)
    {
        var a = _mt.TaoMay("A");
        byte[] phep = SuaNoiDung(_mt.CapPhep(a.TaoYeuCau()),
            nd => nd[truong] = truong == "HetHan" ? "2999-01-01T00:00:00+07:00" : "SUA");
        Assert.False(a.QuanLy.NhapGiayPhep(a.LuuNgoai(phep)).HopLe);
    }

    [Theory]
    [InlineData("TenMay")]
    [InlineData("KhoaCongKhaiECDH")]
    [InlineData("DauVanTay")]
    public void Sua_yeu_cau_thi_khong_cap_duoc(string truong)
    {
        var a = _mt.TaoMay("A");
        var khac = _mt.TaoMay("K");
        string congKhaiKhac;
        using (KhoaThietBi k = khac.QuanLy.KhoaMay.NapHoacTao()) congKhaiKhac = Convert.ToBase64String(k.CongKhaiECDH);
        byte[] yc = SuaNoiDung(a.TaoYeuCau(), nd => nd[truong] = truong == "KhoaCongKhaiECDH" ? congKhaiKhac : "SUA");
        Assert.Throws<LoiBanQuyen>(() => _mt.CapPhep(yc));
    }

    [Fact]
    public void Giay_phep_do_co_quan_gia_ky_bi_tu_choi()
    {
        using var gia = new MoiTruongGia();
        var a = _mt.TaoMay("A");
        byte[] phep = gia.CapPhep(a.TaoYeuCau());
        Assert.False(a.QuanLy.NhapGiayPhep(a.LuuNgoai(phep)).HopLe);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Mat_hoac_hong_mot_ban_thi_phuc_hoi_tu_ban_con_lai(bool banChinh)
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        string hu = banChinh ? a.QuanLy.DuongDanChinh : a.QuanLy.DuongDanDuPhong;

        File.Delete(hu);
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
        Assert.True(File.Exists(hu));

        File.WriteAllText(hu, "rac");
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
        Assert.Equal(File.ReadAllBytes(a.QuanLy.DuongDanChinh), File.ReadAllBytes(a.QuanLy.DuongDanDuPhong));
        Assert.NotEmpty(Directory.GetFiles(Path.GetDirectoryName(hu)!, "*.hong-*"));
    }

    [Fact]
    public void Mat_ca_hai_ban_thi_cap_lai_duoc()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        File.Delete(a.QuanLy.DuongDanChinh);
        File.Delete(a.QuanLy.DuongDanDuPhong);
        Assert.Equal(TrangThaiBanQuyen.ChuaCoGiayPhep, a.QuanLy.KiemTraKhiKhoiDong().TrangThai);
        Assert.True(a.XinVaNhap().HopLe);
    }

    [Fact]
    public void Hai_ban_hop_le_khac_nhau_khong_tu_chap_nhan_va_nhap_lai_thi_het()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        byte[] moi = _mt.CapPhep(a.TaoYeuCau());
        File.WriteAllBytes(a.QuanLy.DuongDanDuPhong, moi);   // như mất điện giữa hai lần ghi

        KetQuaBanQuyen kq = a.QuanLy.KiemTraKhiKhoiDong();
        Assert.Equal(TrangThaiBanQuyen.HaiBanKhacNhau, kq.TrangThai);
        Assert.Null(kq.Khoa);

        Assert.True(a.QuanLy.NhapGiayPhep(a.LuuNgoai(moi)).HopLe);
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
    }

    [Fact]
    public void Nhap_that_bai_hoac_ghi_do_dang_khong_mat_giay_phep_cu()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        byte[] cu = File.ReadAllBytes(a.QuanLy.DuongDanChinh);

        byte[] moi = _mt.CapPhep(a.TaoYeuCau());
        Assert.False(a.QuanLy.NhapGiayPhep(a.LuuNgoai(moi[..(moi.Length / 2)])).HopLe);
        File.WriteAllBytes(a.QuanLy.DuongDanChinh + ".tmp", moi[..10]);

        Assert.Equal(cu, File.ReadAllBytes(a.QuanLy.DuongDanChinh));
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
    }

    [Fact]
    public void Khoa_khong_doc_duoc_du_lieu_dang_co_thi_khong_ghi()
    {
        var a = _mt.TaoMay("A", thuDoc: _ => false);
        Assert.False(a.XinVaNhap().HopLe);
        Assert.False(File.Exists(a.QuanLy.DuongDanChinh));
    }

    [Fact]
    public void Giay_phep_het_han_bi_tu_choi()
    {
        var a = _mt.TaoMay("A");
        byte[] phep = _mt.CapPhep(a.TaoYeuCau(), DateTimeOffset.Now.AddDays(-1));
        Assert.False(a.QuanLy.NhapGiayPhep(a.LuuNgoai(phep)).HopLe);
    }

    [Fact]
    public void Mat_khoa_thiet_bi_cai_lai_Windows_thi_cap_lai_duoc()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        File.WriteAllText(a.QuanLy.KhoaMay.DuongDanChinh, "khong-mo-duoc");
        File.WriteAllText(a.QuanLy.KhoaMay.DuongDanDuPhong, "khong-mo-duoc");

        Assert.Equal(TrangThaiBanQuyen.ChuaCoKhoaThietBi, a.QuanLy.KiemTraKhiKhoiDong().TrangThai);
        Assert.True(a.XinVaNhap().HopLe);
    }

    [Fact]
    public void Tao_yeu_cau_nhieu_lan_khong_doi_khoa_thiet_bi()
    {
        var a = _mt.TaoMay("A");
        byte[] phep = _mt.CapPhep(a.TaoYeuCau());
        a.TaoYeuCau();
        Assert.True(a.QuanLy.NhapGiayPhep(a.LuuNgoai(phep)).HopLe);
    }

    [Fact]
    public void Chi_co_Vault_va_khoa_phuc_hoi_tren_may_doc_lap_lay_lai_dung_DEK()
    {
        string noi = _mt.P("may-doc-lap");
        Directory.CreateDirectory(noi);
        File.Copy(_mt.Vault, Path.Combine(noi, "v"));
        File.Copy(_mt.KhoaPhucHoi, Path.Combine(noi, "k"));
        using var ph = CoQuanCapPhep.NapKhoaPhucHoi(Path.Combine(noi, "k"), MoiTruongGia.MK_PH);
        var (_, khoa) = CoQuanCapPhep.MoVault(File.ReadAllBytes(Path.Combine(noi, "v")), _mt.CongKhaiKy, ph);
        Assert.Equal(MoiTruongGia.KhoaGia, khoa);
    }

    [Fact]
    public void Khong_dung_mat_khau_thi_khong_cap_duoc()
    {
        byte[] yc = _mt.TaoMay("A").TaoYeuCau();
        Assert.Throws<LoiBanQuyen>(() => CoQuanCapPhep.CapGiayPhep(yc, _mt.Vault, _mt.KhoaKy, "sai-mat-khau-ky",
            _mt.KhoaPhucHoi, MoiTruongGia.MK_PH));
        Assert.Throws<LoiBanQuyen>(() => CoQuanCapPhep.CapGiayPhep(yc, _mt.Vault, _mt.KhoaKy, MoiTruongGia.MK_KY,
            _mt.KhoaPhucHoi, "sai-mat-khau-ph"));
    }

    [Fact]
    public void Yeu_cau_cua_bo_du_lieu_khac_bi_tu_choi()
    {
        byte[] yc = _mt.TaoMay("A").TaoYeuCau("DON-VI-KHAC");
        Assert.Throws<LoiBanQuyen>(() => _mt.CapPhep(yc));
    }

    [Fact]
    public void Khong_ghi_de_Vault_va_bo_khoa_da_co()
    {
        Assert.Throws<LoiBanQuyen>(() => CoQuanCapPhep.TaoVault(MoiTruongGia.KhoaGia, "X", _mt.KhoaKy, MoiTruongGia.MK_KY,
            _mt.KhoaPhucHoi, MoiTruongGia.MK_PH, _mt.Vault));
        Assert.Throws<LoiBanQuyen>(() => CoQuanCapPhep.TaoBoKhoa(_mt.KhoaKy, MoiTruongGia.MK_KY, _mt.KhoaPhucHoi,
            MoiTruongGia.MK_PH));
    }

    [Fact]
    public void Khong_tep_nao_chua_khoa_du_lieu_dang_ro()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        string[] dauHieu = new[] { MoiTruongGia.KhoaGia.IV1, MoiTruongGia.KhoaGia.Khoa1 }
            .SelectMany(s => new[] { s, Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=') }).ToArray();
        foreach (string f in Directory.EnumerateFiles(_mt.Goc, "*", SearchOption.AllDirectories))
        {
            string noiDung = File.ReadAllText(f);
            // soi cả lớp bên trong phong bì
            if (noiDung.TrimStart().StartsWith('{') && JsonNode.Parse(noiDung)?["NoiDung"]?.GetValue<string>() is { } b64)
                noiDung += Encoding.UTF8.GetString(Convert.FromBase64String(b64));
            foreach (string d in dauHieu) Assert.DoesNotContain(d, noiDung);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Mat_hoac_hong_mot_tep_khoa_may_thi_phuc_hoi(bool banChinh)
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        KhoKhoaThietBi kho = a.QuanLy.KhoaMay;
        string hu = banChinh ? kho.DuongDanChinh : kho.DuongDanDuPhong;

        File.Delete(hu);
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
        File.WriteAllText(hu, "rac");
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
        Assert.Equal(File.ReadAllBytes(kho.DuongDanChinh), File.ReadAllBytes(kho.DuongDanDuPhong));
    }

    [Fact]
    public void Chep_thu_muc_cua_B_de_len_may_A_thi_A_phai_cap_lai()
    {
        var a = _mt.TaoMay("A");
        var b = _mt.TaoMay("B");
        a.XinVaNhap();
        a.ChepThuMucSang(b);
        b.XinVaNhap();
        b.ChepThuMucSang(a);

        Assert.Null(a.QuanLy.KiemTraKhiKhoiDong().Khoa);
        Assert.True(a.XinVaNhap().HopLe);
        Assert.Equal(MoiTruongGia.KhoaGia, a.QuanLy.KiemTraKhiKhoiDong().Khoa);
    }

    [Fact]
    public void Tep_khoa_may_dang_bi_khoa_thi_khong_sinh_khoa_moi()
    {
        var a = _mt.TaoMay("A");
        a.XinVaNhap();
        KhoKhoaThietBi kho = a.QuanLy.KhoaMay;
        byte[] cu = File.ReadAllBytes(kho.DuongDanChinh);
        using (new FileStream(kho.DuongDanChinh, FileMode.Open, FileAccess.Read, FileShare.None))
        using (new FileStream(kho.DuongDanDuPhong, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Throws<LoiBanQuyen>(() => kho.NapHoacTao());
        Assert.Equal(cu, File.ReadAllBytes(kho.DuongDanChinh));
    }

    [Fact]
    public void DPAPI_that_luu_trong_hai_thu_muc_va_khong_lo_khoa_rieng()
    {
        var kho = new KhoKhoaThietBi(_mt.P("dpapi-that"));
        string vanTay;
        using (KhoaThietBi k = kho.NapHoacTao()) vanTay = k.DauVanTay;
        using (KhoaThietBi lai = kho.NapHoacTao()) Assert.Equal(vanTay, lai.DauVanTay);
        foreach (string p in new[] { kho.DuongDanChinh, kho.DuongDanDuPhong })
        {
            Assert.True(File.Exists(p));
            Assert.DoesNotContain("ECDSA", Encoding.UTF8.GetString(File.ReadAllBytes(p)));
        }
    }

    [Fact]
    public void Phep_thu_du_lieu_chi_chay_khi_nhap_khong_chay_luc_khoi_dong()
    {
        int soLan = 0;
        var a = _mt.TaoMay("A", thuDoc: _ => { soLan++; return true; });
        a.XinVaNhap();
        Assert.Equal(1, soLan);
        Assert.True(a.QuanLy.KiemTraKhiKhoiDong().HopLe);
        Assert.Equal(1, soLan);
    }

    private static byte[] SuaNoiDung(byte[] tep, Action<JsonNode> sua)
    {
        JsonNode phongBi = JsonNode.Parse(tep)!;
        JsonNode noiDung = JsonNode.Parse(Convert.FromBase64String(phongBi["NoiDung"]!.GetValue<string>()))!;
        sua(noiDung);
        phongBi["NoiDung"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(noiDung.ToJsonString()));
        return Encoding.UTF8.GetBytes(phongBi.ToJsonString());
    }
}
