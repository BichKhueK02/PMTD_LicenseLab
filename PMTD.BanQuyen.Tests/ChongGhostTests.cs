using System.Text;

namespace PMTD.BanQuyen.Tests;

public sealed class ChongGhostTests
{
    /// <summary>Dựng bảng SMBIOS giả: cấu trúc loại 1 (máy) và loại 2 (bo mạch).</summary>
    private static byte[] BangGia(byte[] uuid, string serialMay, string serialMach)
    {
        var than = new List<byte>();
        void CauTruc(byte loai, byte[] phanCoDinh, string serial)
        {
            than.Add(loai);
            than.Add((byte)(4 + phanCoDinh.Length));
            than.AddRange(new byte[] { 0, 0 });
            than.AddRange(phanCoDinh);
            if (serial.Length > 0) { than.AddRange(Encoding.ASCII.GetBytes(serial)); than.Add(0); than.Add(0); }
            else than.AddRange(new byte[] { 0, 0 });
        }
        // Loại 1: nhà sản xuất, tên, phiên bản, serial (vị trí 7), UUID (từ vị trí 8), kiểu đánh thức
        CauTruc(1, new byte[] { 0, 0, 0, (byte)(serialMay.Length > 0 ? 1 : 0) }.Concat(uuid).Append((byte)0).ToArray(), serialMay);
        CauTruc(2, new byte[] { 0, 0, 0, (byte)(serialMach.Length > 0 ? 1 : 0) }, serialMach);
        CauTruc(127, Array.Empty<byte>(), "");
        return new byte[] { 0, 3, 0, 0 }.Concat(BitConverter.GetBytes(than.Count)).Concat(than).ToArray();
    }

    private static byte[] Uuid(byte dau) => Enumerable.Range(0, 16).Select(i => (byte)(dau + i)).ToArray();

    [Fact]
    public void Bo_mach_khac_nhau_cho_dau_khac_nhau_cung_bo_mach_cho_dau_giong()
    {
        MaPhanCung a = PhanCung.PhanTichSmbios(BangGia(Uuid(1), "SN-MAY", "SN-MACH"));
        Assert.Equal(a.DauVan, PhanCung.PhanTichSmbios(BangGia(Uuid(1), "SN-MAY", "SN-MACH")).DauVan);
        Assert.NotEqual(a.DauVan, PhanCung.PhanTichSmbios(BangGia(Uuid(2), "SN-MAY", "SN-MACH")).DauVan);
        Assert.NotEqual(a.DauVan, PhanCung.PhanTichSmbios(BangGia(Uuid(1), "SN-KHAC", "SN-MACH")).DauVan);
        Assert.NotEqual(a.DauVan, PhanCung.PhanTichSmbios(BangGia(Uuid(1), "SN-MAY", "SN-KHAC")).DauVan);
        Assert.True(a.CoMaRieng);
    }

    [Fact]
    public void Bo_mach_khong_co_ma_rieng_duoc_danh_dau()
    {
        MaPhanCung m = PhanCung.PhanTichSmbios(BangGia(new byte[16], "To be filled by O.E.M.", "Default string"));
        Assert.False(m.CoMaRieng);
        Assert.True(PhanCung.PhanTichSmbios(BangGia(new byte[16], "", "SN-MACH-RIENG")).CoMaRieng);
    }

    [Fact]
    public void Bang_hong_thi_bao_loi()
    {
        Assert.Throws<LoiBanQuyen>(() => PhanCung.PhanTichSmbios(new byte[3]));
        Assert.Throws<LoiBanQuyen>(() => PhanCung.PhanTichSmbios(new byte[] { 0, 3, 0, 0, 0, 0, 0, 0 }));
    }

    [Fact]
    public void Ghost_cung_Windows_khac_bo_mach_khong_mo_duoc_khoa_bang_DPAPI_that()
    {
        MaPhanCung goc = PhanCung.PhanTichSmbios(BangGia(Uuid(1), "SN-1", "MB-1"));
        MaPhanCung ghost = PhanCung.PhanTichSmbios(BangGia(Uuid(9), "SN-2", "MB-2"));
        byte[] tep = new BaoVeDpapi(() => goc).BaoVe("bi-mat"u8.ToArray());
        Assert.Equal("bi-mat"u8.ToArray(), new BaoVeDpapi(() => goc).Mo(tep));
        Assert.Null(new BaoVeDpapi(() => ghost).Mo(tep));
    }

    [Fact]
    public void Khong_doc_duoc_phan_cung_thi_bao_loi_va_giu_nguyen_khoa()
    {
        string thuMuc = Path.Combine(AppContext.BaseDirectory, "TamKiemThu", Guid.NewGuid().ToString("N"));
        try
        {
            var kho = new KhoKhoaThietBi(thuMuc);
            kho.NapHoacTao().Dispose();
            byte[] cu = File.ReadAllBytes(kho.DuongDanChinh);
            var loi = new KhoKhoaThietBi(thuMuc, new BaoVeDpapi(() => throw new LoiBanQuyen("khong doc duoc")));
            Assert.Throws<LoiBanQuyen>(() => loi.NapHoacTao());
            Assert.Equal(cu, File.ReadAllBytes(kho.DuongDanChinh));
        }
        finally { Directory.Delete(thuMuc, true); }
    }

    [Fact]
    public void Doc_duoc_ma_phan_cung_cua_may_nay_va_on_dinh()
    {
        MaPhanCung a = PhanCung.Doc();
        Assert.Equal(32, a.DauVan.Length);
        Assert.Equal(a.DauVan, PhanCung.Doc().DauVan);
    }
}
