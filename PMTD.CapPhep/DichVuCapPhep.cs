using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PMTD.BanQuyen;

namespace PMTD.CapPhep;

/// <summary>Một dòng nhật ký cấp phát. KHÔNG chứa mật khẩu, khóa riêng, DEK, nội dung Vault hay dữ liệu nghiệp vụ.</summary>
public sealed record BanGhiCapPhat(
    DateTimeOffset ThoiGian,
    string MaSanPham,
    string MaYeuCau,
    string MaGiayPhep,
    string MaMay,
    string TenMay,
    string MaBoDuLieu,
    string KetQua,
    string TaiKhoan);

public sealed class NhatKyCapPhat(string tep)
{
    public void Ghi(BanGhiCapPhat banGhi)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(tep))!);
        byte[] dong = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(banGhi) + "\n");
        using var fs = new FileStream(tep, FileMode.Append, FileAccess.Write, FileShare.Read);
        fs.Write(dong);
        fs.Flush(flushToDisk: true);
    }

    /// <summary>Dòng hỏng (vd. mất điện khi đang ghi) được bỏ qua, các dòng khác vẫn đọc được.</summary>
    public IReadOnlyList<BanGhiCapPhat> DocTatCa()
    {
        var ds = new List<BanGhiCapPhat>();
        if (!File.Exists(tep)) return ds;
        foreach (string dong in File.ReadLines(tep, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(dong)) continue;
            try { if (JsonSerializer.Deserialize<BanGhiCapPhat>(dong) is { } b) ds.Add(b); }
            catch (JsonException) { }
        }
        return ds;
    }
}

/// <summary>Yêu cầu đã đọc và xác minh. Giữ nguyên byte đã xác minh để tệp trên đĩa có đổi cũng không ảnh hưởng.</summary>
public sealed record ThongTinYeuCau(byte[] NoiDungTep, YeuCauCapKhoa YeuCau, string MaMay,
                                    IReadOnlyList<BanGhiCapPhat> DaCapTruocDay);

/// <summary>Nghiệp vụ của LicenseAuthority (giao diện chỉ gọi lớp này).</summary>
public sealed class DichVuCapPhep
{
    public const string TEN_TEP_KHOA_KY = "KhoaKy.pem";
    public const string TEN_TEP_KHOA_PHUC_HOI = "KhoaPhucHoi.pem";
    public const string TEN_TEP_CONG_KHAI = "KhoaCongKhaiKy.txt";

    private readonly Func<DateTimeOffset> _bayGio;
    public string ThuMucDuLieu { get; }
    public KhoCauHinh CauHinh { get; }
    public TaiKhoanQuanTri TaiKhoan { get; }
    public NhatKyCapPhat NhatKy { get; }
    public string VaultMacDinh => Path.Combine(ThuMucDuLieu, HangSo.TEN_TEP_VAULT);
    public string TepCongKhai => Path.Combine(ThuMucDuLieu, TEN_TEP_CONG_KHAI);

    public DichVuCapPhep(string thuMucDuLieu, Func<DateTimeOffset>? bayGio = null)
    {
        ThuMucDuLieu = thuMucDuLieu;
        _bayGio = bayGio ?? (() => DateTimeOffset.Now);
        CauHinh = new KhoCauHinh(Path.Combine(thuMucDuLieu, "cauhinh.json"));
        TaiKhoan = new TaiKhoanQuanTri(CauHinh, _bayGio);
        NhatKy = new NhatKyCapPhat(Path.Combine(thuMucDuLieu, "NhatKyCapPhat.jsonl"));
    }

    public bool DaThietLap =>
        CauHinh.Doc() is { TepKhoaKy: not null, TepKhoaPhucHoi: not null, TepVault: not null, CongKhaiKy: not null };

    /// <summary>
    /// Thiết lập lần đầu: sinh hai khóa vào thư mục (USB), nạp DEK từ tệp khóa dữ liệu hiện tại vào Vault.
    /// Mọi điều kiện được kiểm tra TRƯỚC khi sinh khóa; Vault thất bại thì gỡ hai khóa vừa sinh.
    /// </summary>
    public void ThietLapMoi(string tepKhoaDuLieu, string maBoDuLieu, string thuMucKhoa,
                            string matKhauKy, string matKhauPhucHoi, string tepVault)
    {
        BoKhoaDuLieu dek = DocKhoaDuLieu(tepKhoaDuLieu);
        if (string.IsNullOrWhiteSpace(maBoDuLieu)) throw new LoiBanQuyen("Chưa đặt mã bộ dữ liệu.");
        if (string.IsNullOrWhiteSpace(thuMucKhoa)) throw new LoiBanQuyen("Chưa chọn thư mục lưu khóa.");
        if (string.IsNullOrWhiteSpace(tepVault)) throw new LoiBanQuyen("Chưa chọn nơi lưu Vault.");
        if (matKhauKy == matKhauPhucHoi) throw new LoiBanQuyen("Mật khẩu khóa ký và khóa phục hồi phải khác nhau.");
        if (File.Exists(tepVault)) throw new LoiBanQuyen("Vault đã tồn tại, không ghi đè: " + tepVault);

        string ky = Path.Combine(thuMucKhoa, TEN_TEP_KHOA_KY);
        string ph = Path.Combine(thuMucKhoa, TEN_TEP_KHOA_PHUC_HOI);
        byte[] congKhai = CoQuanCapPhep.TaoBoKhoa(ky, matKhauKy, ph, matKhauPhucHoi);
        try
        {
            CoQuanCapPhep.TaoVault(dek, maBoDuLieu.Trim(), ky, matKhauKy, ph, matKhauPhucHoi, tepVault);
        }
        catch
        {
            File.Delete(ky);
            File.Delete(ph);
            throw;
        }
        LuuLienKet(ky, ph, tepVault, congKhai);
    }

    /// <summary>Dùng bộ khóa và Vault đã có (vd. cài LicenseAuthority trên máy khác).</summary>
    public void LienKetCoSan(string thuMucKhoa, string matKhauKy, string matKhauPhucHoi, string tepVault)
    {
        string ky = Path.Combine(thuMucKhoa, TEN_TEP_KHOA_KY);
        string ph = Path.Combine(thuMucKhoa, TEN_TEP_KHOA_PHUC_HOI);
        using ECDsa khoaKy = CoQuanCapPhep.NapKhoaKy(ky, matKhauKy);
        using ECDiffieHellman khoaPh = CoQuanCapPhep.NapKhoaPhucHoi(ph, matKhauPhucHoi);
        byte[] congKhai = khoaKy.ExportSubjectPublicKeyInfo();
        CoQuanCapPhep.MoVault(DocTep(tepVault, "Vault"), congKhai, khoaPh);
        LuuLienKet(ky, ph, tepVault, congKhai);
    }

    /// <summary>Thử phục hồi thật: mở Vault bằng khóa phục hồi, tùy chọn so khớp với tệp khóa dữ liệu.</summary>
    public string KiemTraPhucHoi(string matKhauPhucHoi, string? tepKhoaDuLieu)
    {
        CauHinh ch = CauHinhDaThietLap();
        using ECDiffieHellman khoaPh = CoQuanCapPhep.NapKhoaPhucHoi(ch.TepKhoaPhucHoi!, matKhauPhucHoi);
        (KhoPhucHoi kho, BoKhoaDuLieu dek) =
            CoQuanCapPhep.MoVault(DocTep(ch.TepVault!, "Vault"), Convert.FromBase64String(ch.CongKhaiKy!), khoaPh);
        if (string.IsNullOrWhiteSpace(tepKhoaDuLieu))
            return $"Mở được Vault của bộ dữ liệu \"{kho.MaBoDuLieu}\". Chưa so với tệp khóa dữ liệu.";
        if (DocKhoaDuLieu(tepKhoaDuLieu) != dek)
            throw new LoiBanQuyen("KHÔNG KHỚP: khóa trong Vault khác tệp khóa dữ liệu đã chọn.");
        return $"ĐẠT: khóa phục hồi từ Vault \"{kho.MaBoDuLieu}\" trùng tệp khóa dữ liệu.";
    }

    public ThongTinYeuCau DocYeuCau(string tep)
    {
        byte[] noiDung = DocTep(tep, "yêu cầu cấp khóa");
        YeuCauCapKhoa yc = XuLyYeuCau.DocVaXacMinh(noiDung);
        string maMay = YeuCauCapKhoa.MaMayHienThi(yc.DauVanTay);
        List<BanGhiCapPhat> truoc = NhatKy.DocTatCa()
            .Where(b => b.MaGiayPhep.Length > 0 && (b.MaYeuCau == yc.MaYeuCau || b.MaMay == maMay))
            .ToList();
        return new ThongTinYeuCau(noiDung, yc, maMay, truoc);
    }

    /// <summary>Cấp giấy phép vào thư mục xuất. Trả về đường dẫn tệp. Cả thành công lẫn thất bại đều ghi nhật ký.</summary>
    public string CapPhat(ThongTinYeuCau thongTin, string thuMucXuat, string matKhauKy, string matKhauPhucHoi)
    {
        CauHinh ch = CauHinhDaThietLap();
        if (!Directory.Exists(thuMucXuat)) throw new LoiBanQuyen("Thư mục xuất không tồn tại.");
        string dich = Path.Combine(thuMucXuat, HangSo.TEN_TEP_GIAY_PHEP);
        try
        {
            using (ECDsa ky = CoQuanCapPhep.NapKhoaKy(ch.TepKhoaKy!, matKhauKy))
                if (Convert.ToBase64String(ky.ExportSubjectPublicKeyInfo()) != ch.CongKhaiKy)
                    throw new LoiBanQuyen("Khóa ký không đúng bộ đã thiết lập: phần mềm ở đơn vị sẽ từ chối.");

            byte[] tep = CoQuanCapPhep.CapGiayPhep(thongTin.NoiDungTep, ch.TepVault!,
                ch.TepKhoaKy!, matKhauKy, ch.TepKhoaPhucHoi!, matKhauPhucHoi);
            GiayPhep gp = TepKy.DocNoiDung<GiayPhep>(TepKy.Mo(HangSo.LOAI_GIAY_PHEP, tep).NoiDung);

            // Ghi nhật ký TRƯỚC: không để tồn tại giấy phép không có trong nhật ký.
            Ghi(thongTin, gp.MaGiayPhep, gp.MaBoDuLieu, "Thành công");
            TepNguyenTu.Ghi(dich, tep);
        }
        catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
        {
            try { Ghi(thongTin, "", "", "Thất bại: " + ex.Message); }
            catch (Exception loiGhi) when (loiGhi is IOException or UnauthorizedAccessException) { }
            throw ex as LoiBanQuyen ?? new LoiBanQuyen("Không ghi được tệp: " + ex.Message, ex);
        }

        // Đã cấp xong: chỉ là nhớ thư mục xuất cho lần sau, lỗi ở đây không được biến thành "cấp thất bại".
        try
        {
            ch = CauHinh.Doc();
            ch.ThuMucXuat = thuMucXuat;
            CauHinh.Ghi(ch);
        }
        catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine("[CapPhep] Không lưu được thư mục xuất: " + ex.Message);
        }
        return dich;
    }

    private void Ghi(ThongTinYeuCau t, string maGiayPhep, string maBoDuLieu, string ketQua) =>
        NhatKy.Ghi(new BanGhiCapPhat(_bayGio(), t.YeuCau.MaSanPham, t.YeuCau.MaYeuCau, maGiayPhep, t.MaMay,
            t.YeuCau.TenMay, maBoDuLieu, ketQua, Environment.UserName));

    private CauHinh CauHinhDaThietLap() =>
        DaThietLap ? CauHinh.Doc() : throw new LoiBanQuyen("Chưa thiết lập khóa và Vault.");

    private void LuuLienKet(string ky, string ph, string vault, byte[] congKhai)
    {
        CauHinh ch = CauHinh.Doc();
        ch.TepKhoaKy = Path.GetFullPath(ky);
        ch.TepKhoaPhucHoi = Path.GetFullPath(ph);
        ch.TepVault = Path.GetFullPath(vault);
        ch.CongKhaiKy = Convert.ToBase64String(congKhai);
        CauHinh.Ghi(ch);
        TepNguyenTu.Ghi(TepCongKhai, Encoding.ASCII.GetBytes(ch.CongKhaiKy));
    }

    private static BoKhoaDuLieu DocKhoaDuLieu(string tep) =>
        BoKhoaDuLieu.DocNoiDungTepKhoa(Encoding.UTF8.GetString(DocTep(tep, "khóa dữ liệu")));

    private static byte[] DocTep(string tep, string ten)
    {
        try
        {
            if (!File.Exists(tep)) throw new LoiBanQuyen($"Không tìm thấy tệp {ten}.");
            if (new FileInfo(tep).Length > TepKy.KICH_THUOC_TOI_DA) throw new LoiBanQuyen($"Tệp {ten} quá lớn.");
            return File.ReadAllBytes(tep);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new LoiBanQuyen($"Không đọc được tệp {ten}: {ex.Message}", ex);
        }
    }
}
