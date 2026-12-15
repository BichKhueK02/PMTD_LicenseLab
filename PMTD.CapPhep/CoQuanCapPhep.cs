using System.Security.Cryptography;
using System.Text;
using PMTD.BanQuyen;

namespace PMTD.CapPhep;

/// <summary>
/// Phần lõi của LicenseAuthority. Khóa ký và khóa phục hồi là hai tệp riêng (đặt trên USB),
/// mỗi tệp mã hóa bằng mật khẩu riêng. Không có thứ gì nhúng trong exe.
/// </summary>
public static class CoQuanCapPhep
{
    public const int DO_DAI_MAT_KHAU_TOI_THIEU = 10;
    private static readonly PbeParameters BaoVeKhoa =
        new(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000);

    /// <summary>Sinh bộ khóa cơ quan cấp phép. Trả về khóa công khai ký để nhúng vào phần mềm. Không ghi đè khóa có sẵn.</summary>
    public static byte[] TaoBoKhoa(string tepKhoaKy, string matKhauKy, string tepKhoaPhucHoi, string matKhauPhucHoi)
    {
        KiemTraMatKhau(matKhauKy);
        KiemTraMatKhau(matKhauPhucHoi);
        foreach (string p in new[] { tepKhoaKy, tepKhoaPhucHoi })
            if (File.Exists(p)) throw new LoiBanQuyen("Đã tồn tại tệp khóa, không ghi đè: " + p);

        using ECDsa ky = MatMa.TaoECDSA();
        using ECDiffieHellman ph = MatMa.TaoECDH();
        TepNguyenTu.Ghi(tepKhoaKy, Encoding.ASCII.GetBytes(ky.ExportEncryptedPkcs8PrivateKeyPem(matKhauKy, BaoVeKhoa)));
        TepNguyenTu.Ghi(tepKhoaPhucHoi, Encoding.ASCII.GetBytes(ph.ExportEncryptedPkcs8PrivateKeyPem(matKhauPhucHoi, BaoVeKhoa)));
        return ky.ExportSubjectPublicKeyInfo();
    }

    /// <summary>
    /// Nạp DEK hiện tại vào Vault. Trước khi ghi sẽ MỞ LẠI bằng khóa phục hồi và so khớp,
    /// nên Vault đã tạo xong là Vault đã được chứng minh khôi phục được.
    /// </summary>
    public static void TaoVault(BoKhoaDuLieu khoaDuLieu, string maBoDuLieu,
                                string tepKhoaKy, string matKhauKy,
                                string tepKhoaPhucHoi, string matKhauPhucHoi,
                                string tepVault)
    {
        if (string.IsNullOrWhiteSpace(maBoDuLieu)) throw new LoiBanQuyen("Chưa đặt mã bộ dữ liệu.");
        if (File.Exists(tepVault)) throw new LoiBanQuyen("Vault đã tồn tại, không ghi đè.");
        using ECDsa ky = NapKhoaKy(tepKhoaKy, matKhauKy);
        using ECDiffieHellman ph = NapKhoaPhucHoi(tepKhoaPhucHoi, matKhauPhucHoi);

        byte[] dek = Encoding.UTF8.GetBytes(khoaDuLieu.TaoNoiDungTepKhoa());
        try
        {
            var kho = new KhoPhucHoi(HangSo.PHIEN_BAN_DINH_DANG, HangSo.MA_SAN_PHAM, maBoDuLieu, 1,
                MatMa.Boc(dek, ph.ExportSubjectPublicKeyInfo(), KhoPhucHoi.NguCanhBoc(maBoDuLieu, 1)),
                khoaDuLieu.TinhMaKiemTraKhoa(), DateTimeOffset.Now);
            byte[] tep = TepKy.Dong(HangSo.LOAI_VAULT, kho, nd => MatMa.Ky(ky, HangSo.LOAI_VAULT, nd));
            if (MoVault(tep, ky.ExportSubjectPublicKeyInfo(), ph).Khoa != khoaDuLieu)
                throw new LoiBanQuyen("Kiểm tra Vault thất bại: khóa khôi phục ra không khớp.");
            TepNguyenTu.Ghi(tepVault, tep);
        }
        finally { CryptographicOperations.ZeroMemory(dek); }
    }

    /// <summary>Cấp giấy phép: luôn lấy DEK từ Vault (không nhận DEK từ ngoài) rồi bọc cho đúng máy trong yêu cầu.</summary>
    public static byte[] CapGiayPhep(byte[] tepYeuCau, string tepVault,
                                     string tepKhoaKy, string matKhauKy,
                                     string tepKhoaPhucHoi, string matKhauPhucHoi,
                                     DateTimeOffset? hetHan = null)
    {
        YeuCauCapKhoa yc = XuLyYeuCau.DocVaXacMinh(tepYeuCau);
        using ECDsa ky = NapKhoaKy(tepKhoaKy, matKhauKy);
        using ECDiffieHellman ph = NapKhoaPhucHoi(tepKhoaPhucHoi, matKhauPhucHoi);
        if (!File.Exists(tepVault)) throw new LoiBanQuyen("Không tìm thấy Vault.");
        (KhoPhucHoi kho, BoKhoaDuLieu khoa) = MoVault(File.ReadAllBytes(tepVault), ky.ExportSubjectPublicKeyInfo(), ph);

        if (yc.MaBoDuLieu != null && yc.MaBoDuLieu != kho.MaBoDuLieu)
            throw new LoiBanQuyen("Yêu cầu thuộc bộ dữ liệu khác với Vault đang chọn.");

        string maGiayPhep = Guid.NewGuid().ToString("N");
        byte[] dek = Encoding.UTF8.GetBytes(khoa.TaoNoiDungTepKhoa());
        try
        {
            GoiBoc boc = MatMa.Boc(dek, Convert.FromBase64String(yc.KhoaCongKhaiECDH),
                GiayPhep.NguCanhBoc(maGiayPhep, kho.MaBoDuLieu, kho.PhienBanKhoa, yc.DauVanTay));
            var gp = new GiayPhep(HangSo.PHIEN_BAN_DINH_DANG, HangSo.MA_SAN_PHAM, maGiayPhep, yc.MaYeuCau,
                yc.DauVanTay, kho.MaBoDuLieu, kho.PhienBanKhoa, boc, kho.MaKiemTraKhoa, yc.TenMay,
                DateTimeOffset.Now, hetHan);
            return TepKy.Dong(HangSo.LOAI_GIAY_PHEP, gp, nd => MatMa.Ky(ky, HangSo.LOAI_GIAY_PHEP, nd));
        }
        finally { CryptographicOperations.ZeroMemory(dek); }
    }

    public static (KhoPhucHoi Kho, BoKhoaDuLieu Khoa) MoVault(byte[] tepVault, byte[] congKhaiKy, ECDiffieHellman khoaPhucHoi)
    {
        (byte[] nd, byte[] chuKy) = TepKy.Mo(HangSo.LOAI_VAULT, tepVault);
        if (!MatMa.XacMinh(congKhaiKy, HangSo.LOAI_VAULT, nd, chuKy))
            throw new LoiBanQuyen("Chữ ký Vault không hợp lệ.");
        KhoPhucHoi kho = TepKy.DocNoiDung<KhoPhucHoi>(nd);
        if (kho.PhienBanDinhDang != HangSo.PHIEN_BAN_DINH_DANG || kho.MaSanPham != HangSo.MA_SAN_PHAM)
            throw new LoiBanQuyen("Vault không thuộc sản phẩm hoặc phiên bản này.");
        byte[] dek = MatMa.Mo(kho.KhoaDaBoc, khoaPhucHoi, KhoPhucHoi.NguCanhBoc(kho.MaBoDuLieu, kho.PhienBanKhoa));
        try
        {
            BoKhoaDuLieu khoa = BoKhoaDuLieu.DocNoiDungTepKhoa(Encoding.UTF8.GetString(dek));
            if (khoa.TinhMaKiemTraKhoa() != kho.MaKiemTraKhoa) throw new LoiBanQuyen("Mã kiểm tra khóa trong Vault không khớp.");
            return (kho, khoa);
        }
        finally { CryptographicOperations.ZeroMemory(dek); }
    }

    public static ECDsa NapKhoaKy(string tep, string matKhau)
    {
        var k = ECDsa.Create();
        try { k.ImportFromEncryptedPem(DocPem(tep), matKhau); return k; }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            k.Dispose();
            throw new LoiBanQuyen("Không mở được khóa ký (sai mật khẩu hoặc sai tệp).", ex);
        }
    }

    public static ECDiffieHellman NapKhoaPhucHoi(string tep, string matKhau)
    {
        var k = ECDiffieHellman.Create();
        try { k.ImportFromEncryptedPem(DocPem(tep), matKhau); return k; }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            k.Dispose();
            throw new LoiBanQuyen("Không mở được khóa phục hồi (sai mật khẩu hoặc sai tệp).", ex);
        }
    }

    private static string DocPem(string tep) =>
        File.Exists(tep) ? File.ReadAllText(tep) : throw new LoiBanQuyen("Không tìm thấy tệp khóa: " + tep);

    private static void KiemTraMatKhau(string mk)
    {
        if (mk is null || mk.Length < DO_DAI_MAT_KHAU_TOI_THIEU)
            throw new LoiBanQuyen($"Mật khẩu bảo vệ khóa phải từ {DO_DAI_MAT_KHAU_TOI_THIEU} ký tự.");
    }
}
