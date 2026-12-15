using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PMTD.BanQuyen;

namespace PMTD.CapPhep;

/// <summary>Cấu hình của LicenseAuthority. Chỉ chứa đường dẫn, khóa CÔNG KHAI và mã băm mật khẩu giao diện.</summary>
public sealed class CauHinh
{
    public string? MuoiMatKhau { get; set; }
    public string? BamMatKhau { get; set; }
    public int SoLanSai { get; set; }
    public DateTimeOffset? KhoaDen { get; set; }
    public string? TepKhoaKy { get; set; }
    public string? TepKhoaPhucHoi { get; set; }
    public string? TepVault { get; set; }
    public string? CongKhaiKy { get; set; }
    public string? ThuMucXuat { get; set; }
}

public sealed class KhoCauHinh(string tep)
{
    private static readonly JsonSerializerOptions TuyChon = new() { WriteIndented = true };

    /// <summary>Chưa có tệp => cấu hình mới. Tệp hỏng => báo lỗi, không âm thầm đưa mật khẩu về mặc định.</summary>
    public CauHinh Doc()
    {
        if (!File.Exists(tep)) return new CauHinh();
        try
        {
            return JsonSerializer.Deserialize<CauHinh>(File.ReadAllBytes(tep))
                   ?? throw new LoiBanQuyen("Tệp cấu hình rỗng: " + tep);
        }
        catch (JsonException ex) { throw new LoiBanQuyen("Tệp cấu hình bị hỏng: " + tep, ex); }
    }

    public void Ghi(CauHinh cauHinh) => TepNguyenTu.Ghi(tep, JsonSerializer.SerializeToUtf8Bytes(cauHinh, TuyChon));
}

public sealed record KetQuaDangNhap(bool ThanhCong, string ThongBao);

/// <summary>
/// Mật khẩu GIAO DIỆN của LicenseAuthority. Không phải khóa ký, không phải DEK, không bảo vệ Vault:
/// muốn cấp phát vẫn cần hai tệp khóa trên USB cùng mật khẩu riêng của chúng.
/// </summary>
public sealed class TaiKhoanQuanTri(KhoCauHinh kho, Func<DateTimeOffset>? bayGio = null)
{
    public const string MAT_KHAU_MAC_DINH = "0000";
    public const int DO_DAI_TOI_THIEU = 6;
    public const int SO_LAN_SAI_TOI_DA = 5;
    public static readonly TimeSpan THOI_GIAN_KHOA = TimeSpan.FromMinutes(5);
    private const int SO_VONG = 600_000;
    private readonly Func<DateTimeOffset> _bayGio = bayGio ?? (() => DateTimeOffset.Now);

    public bool PhaiDoiMatKhau => kho.Doc().BamMatKhau is null;

    public KetQuaDangNhap DangNhap(string matKhau)
    {
        CauHinh ch = kho.Doc();
        DateTimeOffset nay = _bayGio();
        if (ch.KhoaDen is { } den && nay < den)
            return new(false, $"Đang tạm khóa do nhập sai nhiều lần. Thử lại sau {Math.Ceiling((den - nay).TotalMinutes)} phút.");

        if (DungMatKhau(ch, matKhau))
        {
            ch.SoLanSai = 0;
            ch.KhoaDen = null;
            kho.Ghi(ch);
            return new(true, "Đăng nhập thành công.");
        }

        ch.SoLanSai++;
        string thongBao;
        if (ch.SoLanSai >= SO_LAN_SAI_TOI_DA)
        {
            ch.SoLanSai = 0;
            ch.KhoaDen = nay + THOI_GIAN_KHOA;
            thongBao = $"Nhập sai {SO_LAN_SAI_TOI_DA} lần. Tạm khóa {THOI_GIAN_KHOA.TotalMinutes} phút.";
        }
        else thongBao = $"Sai mật khẩu. Còn {SO_LAN_SAI_TOI_DA - ch.SoLanSai} lần trước khi tạm khóa.";
        kho.Ghi(ch);
        return new(false, thongBao);
    }

    public void DoiMatKhau(string cu, string moi, string nhapLai)
    {
        KetQuaDangNhap kq = DangNhap(cu);
        if (!kq.ThanhCong) throw new LoiBanQuyen("Mật khẩu hiện tại: " + kq.ThongBao);
        if (moi.Length < DO_DAI_TOI_THIEU) throw new LoiBanQuyen($"Mật khẩu mới phải từ {DO_DAI_TOI_THIEU} ký tự.");
        if (moi == MAT_KHAU_MAC_DINH || moi == cu) throw new LoiBanQuyen("Mật khẩu mới phải khác mật khẩu cũ.");
        if (moi != nhapLai) throw new LoiBanQuyen("Hai lần nhập mật khẩu mới không giống nhau.");

        CauHinh ch = kho.Doc();
        byte[] muoi = RandomNumberGenerator.GetBytes(16);
        ch.MuoiMatKhau = Convert.ToBase64String(muoi);
        ch.BamMatKhau = Convert.ToBase64String(Bam(moi, muoi));
        kho.Ghi(ch);
    }

    private static bool DungMatKhau(CauHinh ch, string matKhau)
    {
        if (ch.BamMatKhau is null) return matKhau == MAT_KHAU_MAC_DINH;
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Bam(matKhau, Convert.FromBase64String(ch.MuoiMatKhau ?? "")), Convert.FromBase64String(ch.BamMatKhau));
        }
        catch (FormatException ex) { throw new LoiBanQuyen("Tệp cấu hình bị hỏng (mật khẩu).", ex); }
    }

    private static byte[] Bam(string matKhau, byte[] muoi) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(matKhau), muoi, SO_VONG, HashAlgorithmName.SHA256, 32);
}
