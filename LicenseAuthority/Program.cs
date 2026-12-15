using PMTD.BanQuyen;
using PMTD.CapPhep;

namespace LicenseAuthority;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => GiaoDien.BaoLoi(null, e.Exception.Message);

        var dichVu = new DichVuCapPhep(Path.Combine(AppContext.BaseDirectory, "DuLieu"));
        try
        {
            using (var dangNhap = new FormDangNhap(dichVu))
                if (dangNhap.ShowDialog() != DialogResult.OK) return;
            Application.Run(new FormCapPhat(dichVu));
        }
        catch (Exception ex) when (ex is LoiBanQuyen or IOException or UnauthorizedAccessException)
        {
            GiaoDien.BaoLoi(null, ex.Message);
        }
    }
}
