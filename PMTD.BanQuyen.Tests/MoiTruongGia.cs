using System.Security.Cryptography;

namespace PMTD.BanQuyen.Tests;

/// <summary>Dữ liệu GIẢ: cơ quan cấp phép + thư mục phần mềm trên các "máy" khác nhau.</summary>
public sealed class MoiTruongGia : IDisposable
{
    public const string MK_KY = "mat-khau-gia-khoa-ky";
    public const string MK_PH = "mat-khau-gia-phuc-hoi";
    public const string BO_DU_LIEU = "DON-VI-MAU";
    public static readonly BoKhoaDuLieu KhoaGia = new("iv-gia-mot", "iv-gia-hai", "khoa-gia-mot", "khoa-gia-hai-Đủ dấu");

    public string Goc { get; } = Path.Combine(AppContext.BaseDirectory, "TamKiemThu", Guid.NewGuid().ToString("N"));
    public string KhoaKy => P("usb", "KhoaKy.pem");
    public string KhoaPhucHoi => P("usb", "KhoaPhucHoi.pem");
    public string Vault => P("kho", HangSo.TEN_TEP_VAULT);
    public byte[] CongKhaiKy { get; }

    public MoiTruongGia()
    {
        CongKhaiKy = CoQuanCapPhep.TaoBoKhoa(KhoaKy, MK_KY, KhoaPhucHoi, MK_PH);
        CoQuanCapPhep.TaoVault(KhoaGia, BO_DU_LIEU, KhoaKy, MK_KY, KhoaPhucHoi, MK_PH, Vault);
    }

    public string P(params string[] phan) => Path.Combine(new[] { Goc }.Concat(phan).ToArray());

    public May TaoMay(string ten, Func<BoKhoaDuLieu, bool>? thuDoc = null) => new(this, ten, thuDoc);

    public byte[] CapPhep(byte[] yeuCau, DateTimeOffset? hetHan = null) =>
        CoQuanCapPhep.CapGiayPhep(yeuCau, Vault, KhoaKy, MK_KY, KhoaPhucHoi, MK_PH, hetHan);

    public void Dispose()
    {
        if (!Directory.Exists(Goc)) return;
        foreach (string f in Directory.EnumerateFiles(Goc, "*", SearchOption.AllDirectories)) TepNguyenTu.BoChiDoc(f);
        Directory.Delete(Goc, true);
    }

    public sealed class May
    {
        private readonly MoiTruongGia _mt;
        private readonly string _ten;
        public string ThuMuc { get; }
        public QuanLyBanQuyen QuanLy { get; }

        internal May(MoiTruongGia mt, string ten, Func<BoKhoaDuLieu, bool>? thuDoc)
        {
            _mt = mt;
            _ten = ten;
            ThuMuc = mt.P("may-" + ten, "PhanMem");
            QuanLy = new QuanLyBanQuyen(ThuMuc, mt.CongKhaiKy, new BaoVeGia(), thuDoc);
        }

        public byte[] TaoYeuCau(string? boDuLieu = null)
        {
            using KhoaThietBi k = QuanLy.KhoaMay.NapHoacTao();
            return XuLyYeuCau.Tao(k, "1.2.352.0", boDuLieu, "MAY-" + _ten, "canbo", true);
        }

        public string LuuNgoai(byte[] tep)
        {
            string p = _mt.P("usb-chuyen", Guid.NewGuid().ToString("N") + ".pmtlic");
            TepNguyenTu.Ghi(p, tep);
            return p;
        }

        public KetQuaBanQuyen XinVaNhap() => QuanLy.NhapGiayPhep(LuuNgoai(_mt.CapPhep(TaoYeuCau())));

        /// <summary>Giả lập chép cả thư mục phần mềm (kể cả tệp khóa máy).</summary>
        public void ChepThuMucSang(May dich)
        {
            foreach (string f in Directory.EnumerateFiles(ThuMuc, "*", SearchOption.AllDirectories))
            {
                string moi = Path.Combine(dich.ThuMuc, Path.GetRelativePath(ThuMuc, f));
                Directory.CreateDirectory(Path.GetDirectoryName(moi)!);
                File.Copy(f, moi, true);
            }
        }
    }
}

/// <summary>Giả lập DPAPI phạm vi máy: mỗi đối tượng là một "máy" có bí mật riêng, không nằm trong thư mục.</summary>
public sealed class BaoVeGia : IBaoVeKhoaMay
{
    private readonly byte[] _biMatMay = RandomNumberGenerator.GetBytes(32);

    public byte[] BaoVe(byte[] ro)
    {
        byte[] tep = new byte[12 + 16 + ro.Length];
        RandomNumberGenerator.Fill(tep.AsSpan(0, 12));
        using var gcm = new AesGcm(_biMatMay, 16);
        gcm.Encrypt(tep.AsSpan(0, 12), ro, tep.AsSpan(28), tep.AsSpan(12, 16));
        return tep;
    }

    public byte[]? Mo(byte[] tep)
    {
        if (tep.Length < 28) return null;
        byte[] ro = new byte[tep.Length - 28];
        using var gcm = new AesGcm(_biMatMay, 16);
        try { gcm.Decrypt(tep.AsSpan(0, 12), tep.AsSpan(28), tep.AsSpan(12, 16), ro); return ro; }
        catch (CryptographicException) { return null; }
    }
}
