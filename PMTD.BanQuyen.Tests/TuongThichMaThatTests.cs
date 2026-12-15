using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;

namespace PMTD.BanQuyen.Tests;

/// <summary>
/// Dùng CHÍNH mã giải mã của phần mềm thi đua (DLL Release đã build, chỉ đọc) với khóa GIẢ:
/// dữ liệu do "máy A" mã hóa phải giải được trên "máy B" bằng khóa nhận qua giấy phép.
/// Mỗi "máy" nạp DLL trong một AssemblyLoadContext riêng nên không dùng chung biến static.
/// </summary>
public sealed class TuongThichMaThatTests : IDisposable
{
    private static readonly string Dll = Environment.GetEnvironmentVariable("PMTD_DLL")
        ?? @"E:\PhanMemThiDua2026\bin\Release\net8.0-windows\PhanMemThiDua2026.dll";
    private readonly MoiTruongGia _mt = new();
    public void Dispose() => _mt.Dispose();

    [Fact]
    public void Du_lieu_v1_v2_v5_v3_nhat_ky_cua_may_A_giai_duoc_tren_may_B()
    {
        Assert.True(File.Exists(Dll), "Chưa có DLL Release của phần mềm: " + Dll);
        var mayA = new MaThat(MoiTruongGia.KhoaGia);
        const string goc = "Nguyễn Văn Mẫu - Đại đội 1";
        string[] banMa =
        {
            MaHoaV1(MoiTruongGia.KhoaGia, goc),
            mayA.Goi("MaHoaV2", goc),
            mayA.Goi("MaHoa", goc)
        };
        Assert.StartsWith("v2|", banMa[1]);
        Assert.StartsWith("v5|", banMa[2]);
        string excel = mayA.Goi("MaHoaGiaCo", goc);
        string nhatKy = mayA.Goi("MaHoa_NhatKy", goc);
        Assert.StartsWith("v3|", excel);
        Assert.StartsWith("AES:", nhatKy);

        var b = _mt.TaoMay("B", thuDoc: k => new MaThat(k).Goi("GiaiMa", banMa[2]) == goc);
        KetQuaBanQuyen kq = b.XinVaNhap();
        Assert.True(kq.HopLe, kq.ThongBao);

        var mayB = new MaThat(kq.Khoa!);
        foreach (string m in banMa) Assert.Equal(goc, mayB.Goi("GiaiMa", m));
        Assert.Equal(goc, mayB.Goi("GiaiMaNhanDang", excel));
        Assert.Equal(goc, mayB.Goi("GiaiMa_NhatKy", nhatKy));

        // Đối chứng: khóa khác thì không đọc được (chứng tỏ phép thử có tác dụng)
        var maySai = new MaThat(MoiTruongGia.KhoaGia with { Khoa1 = "khoa-sai" });
        foreach (string m in banMa) Assert.NotEqual(goc, maySai.Goi("GiaiMa", m));
    }

    private static string MaHoaV1(BoKhoaDuLieu k, string s)
    {
        static byte[] Dao(string x) => Encoding.UTF8.GetBytes(new string(x.Reverse().ToArray()));
        using Aes aes = Aes.Create();
        aes.Key = SHA256.HashData(Dao(k.Khoa1 + k.Khoa2));
        return Convert.ToBase64String(aes.EncryptCbc(Encoding.UTF8.GetBytes(s), MD5.HashData(Dao(k.IV1 + k.IV2))));
    }

    private sealed class MaThat
    {
        private readonly Type _aes;

        public MaThat(BoKhoaDuLieu k)
        {
            var ctx = new AssemblyLoadContext("may-" + Guid.NewGuid().ToString("N"));
            Assembly asm = ctx.LoadFromAssemblyPath(Dll);
            Type gps = asm.GetType("PhanMemThiDua2026.Module_DanduongGPS", true)!;
            void Dat(string ten, string v) => gps.GetField(ten, BindingFlags.Public | BindingFlags.Static)!.SetValue(null, v);
            Dat("ToiCanChuIVMeoCam1", k.IV1);
            Dat("ToiCanChuIVMeoCam2", k.IV2);
            Dat("ToiYeuMeoCam1", k.Khoa1);
            Dat("ToiYeuMeoCam2", k.Khoa2);
            _aes = asm.GetType("Module_BaoMatAES", true)!;
        }

        public string Goi(string ham, string thamSo)
        {
            MethodInfo m = _aes.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(x => x.Name == ham && x.GetParameters() is [var p, ..] && p.ParameterType == typeof(string)
                             && x.GetParameters().Skip(1).All(q => q.HasDefaultValue));
            object?[] args = m.GetParameters().Select((p, i) => i == 0 ? thamSo : p.DefaultValue).ToArray();
            return (string?)m.Invoke(null, args) ?? string.Empty;
        }
    }
}
