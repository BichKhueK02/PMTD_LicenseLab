using System.Drawing.Imaging;
using System.Text;
using LicenseAuthority;

namespace PMTD.BanQuyen.Tests;

/// <summary>Dựng từng form với dữ liệu giả và chụp ra ảnh (thư mục AnhGiaoDien) để xem bố cục.</summary>
public sealed class GiaoDienTests
{
    [Fact]
    public void Cac_form_dung_duoc_va_nut_cap_phat_dung_trang_thai()
    {
        Exception? loi = null;
        var luong = new Thread(() =>
        {
            try { Chup(); }
            catch (Exception ex) { loi = ex; }
        });
        luong.SetApartmentState(ApartmentState.STA);
        luong.Start();
        luong.Join();
        Assert.True(loi is null, loi?.ToString());
    }

    private static void Chup()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var mt = new MoiTruongGia();
        string anh = Path.Combine(AppContext.BaseDirectory, "AnhGiaoDien");
        Directory.CreateDirectory(anh);

        var dv = new DichVuCapPhep(mt.P("chihuy"));
        ChupForm(new FormDangNhap(dv), Path.Combine(anh, "1-dang-nhap.png"));
        ChupForm(new FormDoiMatKhau(dv), Path.Combine(anh, "2-doi-mat-khau.png"));
        ChupForm(new FormThietLap(dv), Path.Combine(anh, "3-thiet-lap.png"));
        ChupForm(new FormCapPhat(dv), Path.Combine(anh, "4-cap-phat-trong.png"));

        string khoa = mt.P("nguon", "khoa.pmtdkey");
        TepNguyenTu.Ghi(khoa, Encoding.UTF8.GetBytes(MoiTruongGia.KhoaGia.TaoNoiDungTepKhoa()));
        dv.ThietLapMoi(khoa, MoiTruongGia.BO_DU_LIEU, mt.P("usb-ch"), MoiTruongGia.MK_KY, MoiTruongGia.MK_PH, dv.VaultMacDinh);
        string yc = mt.P("b.pmtdreq");
        TepNguyenTu.Ghi(yc, mt.TaoMay("B").TaoYeuCau());
        string xuat = mt.P("xuat");
        Directory.CreateDirectory(xuat);
        dv.CapPhat(dv.DocYeuCau(yc), xuat, MoiTruongGia.MK_KY, MoiTruongGia.MK_PH);

        var cap = new FormCapPhat(dv);
        ChupForm(cap, Path.Combine(anh, "5-cap-phat-co-yeu-cau.png"), () =>
        {
            cap.NapYeuCau(yc);
            cap.DatThuMucXuat(xuat);
        });
        ChupForm(new FormMatKhauKhoa(), Path.Combine(anh, "6-mat-khau-khoa.png"));
        ChupForm(new FormLichSu(dv), Path.Combine(anh, "7-lich-su.png"));
    }

    private static void ChupForm(Form form, string tep, Action? chuanBi = null)
    {
        using (form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-4000, -4000);
            form.ShowInTaskbar = false;
            form.Show();
            chuanBi?.Invoke();
            for (int i = 0; i < 5; i++) Application.DoEvents();
            using var bmp = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bmp, new Rectangle(Point.Empty, form.Size));
            bmp.Save(tep, ImageFormat.Png);
            form.Close();
        }
    }
}
