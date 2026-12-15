# Đặc tả hệ thống bản quyền offline — bản 2

Trạng thái: GĐ2, GĐ3, GĐ5, GĐ6 xong, kiểm chứng bằng **khóa giả**. Bản quyền **đang TẮT** cho đến khi đặt khóa công khai vào dự án chính (mục 7).

Chạy kiểm thử: `dotnet test PMTD_LicenseLab.slnx -c Release`

| Dự án | Vai trò |
|---|---|
| `PMTD.BanQuyen` | Dùng chung + phía phần mềm thi đua (sẽ tích hợp) |
| `PMTD.CapPhep` | Nghiệp vụ cấp phép — chỉ đi cùng LicenseAuthority |
| `LicenseAuthority` | Công cụ của Chỉ huy |

## 1. Quy tắc cốt lõi
Máy nào được cấp phép hợp lệ đều đọc được toàn bộ dữ liệu cũ.

- **DEK** = đúng 4 thành phần IV1, IV2, Khoa1, Khoa2 của tệp khóa hiện tại (`PMTD-KEYFILE|1`). Không đổi, không dẫn xuất lại, không mã hóa lại CSDL.
- Phía dưới `Module_TepKhoa.Nap()` giữ nguyên: BaoMatAES, ServiceBackup/ServiceRestore nhận đúng khóa như cũ.
- Giấy phép chỉ được nhận khi: đúng chữ ký, đúng máy, mở được DEK, khớp mã kiểm tra khóa, **và** qua phép thử chỉ đọc trên dữ liệu đang có.

## 2. Thuật toán (thư viện chuẩn .NET 8)
| Việc | Thuật toán |
|---|---|
| Ký yêu cầu, giấy phép, Vault | ECDSA P-256, SHA-256 |
| Bọc DEK | ECDH P-256 (khóa tạm) → HKDF-SHA256 → AES-256-GCM |
| Dấu vân tay thiết bị | SHA-256 của hai khóa công khai |
| Mã kiểm tra khóa (KCV) | HMAC-SHA256(DEK, "PMTD2026\|KCV\|1") |
| Bảo vệ khóa riêng thiết bị | DPAPI LocalMachine, trộn thêm dấu phần cứng (SHA-256 của UUID và số sê-ri máy, bo mạch trong SMBIOS) |
| Bảo vệ khóa ký / khóa phục hồi | PKCS#8 mã hóa AES-256, PBKDF2-SHA256 600.000 vòng, mật khẩu ≥ 10 ký tự |

## 3. Tệp
Cả ba tệp cùng một phong bì: `{ "Loai", "NoiDung": base64(JSON), "ChuKy" }`. Chữ ký phủ `Loai` + toàn bộ `NoiDung`. Tối đa 64 KB.

| Tệp | Loại | Ai ký | Trường |
|---|---|---|---|
| `PhanMemThiDua2026.pmtdreq` | PMTD-REQ | máy xin cấp | PhienBanDinhDang, MaSanPham, MaYeuCau, PhienBanPhanMem, MaBoDuLieu?, KhoaCongKhaiECDH, KhoaCongKhaiECDSA, DauVanTay, TenMay, TenTaiKhoan, TaoLuc, CoMaPhanCungRieng |
| `PhanMemThiDua2026.pmtlic` | PMTD-LIC | Chỉ huy | PhienBanDinhDang, MaSanPham, MaGiayPhep, MaYeuCau, DauVanTay, MaBoDuLieu, PhienBanKhoa, KhoaDaBoc, MaKiemTraKhoa, TenMay, CapLuc, HetHan? |
| `PhanMemThiDua2026.pmtdvault` | PMTD-VAULT | Chỉ huy | PhienBanDinhDang, MaSanPham, MaBoDuLieu, PhienBanKhoa, KhoaDaBoc, MaKiemTraKhoa, TaoLuc |

Tên máy và tên tài khoản chỉ để đối chiếu. Ràng buộc máy dựa vào `DauVanTay`.

## 4. Nơi lưu
| Thứ | Nơi |
|---|---|
| Giấy phép | `Database\KhoaBaoMat\` và `Database Backup\KhoaBaoMat\` |
| Khóa riêng thiết bị | `PhanMemThiDua2026.pmtddev` trong `Database\KhoaBaoMat\` và `Database Backup\KhoaBaoMat\`, mã hóa theo máy. Phần mềm không ghi vào Registry, AppData hay thư mục Windows |
| Khóa ký, khóa phục hồi | Hai tệp riêng trên USB của Chỉ huy, hai mật khẩu riêng |
| Vault | Máy Chỉ huy + một bản sao ở nơi khác |
| Khóa công khai ký | Nhúng trong phần mềm thi đua |

## 5. Kiểm tra khi khởi động
| Tình huống | Kết quả |
|---|---|
| Không có giấy phép | `ChuaCoGiayPhep` → màn hình kích hoạt |
| Có giấy phép nhưng không tệp khóa máy nào mở được (vd. chép từ máy khác) | `ChuaCoKhoaThietBi` |
| Sai chữ ký, sai máy, hết hạn, bị sửa | `GiayPhepKhongHopLe` |
| Một bản hợp lệ, bản kia thiếu hoặc hỏng | `HopLe`, tự phục hồi; tệp cũ đổi tên `.hong-...` |
| Hai bản đều hợp lệ nhưng khác nhau | `HaiBanKhacNhau`, người dùng nhập lại tệp mới nhất |

Nhập giấy phép: kiểm tra xong mới ghi nguyên tử vào hai vị trí; thất bại thì giữ nguyên bản cũ.

Tệp khóa máy: một bản mở được thì phục hồi bản kia; không bản nào mở được thì lúc tạo yêu cầu mới sinh khóa mới (tệp cũ đổi tên giữ lại). Chép thư mục của máy khác đè lên thì máy bị đè phải xin cấp lại.

## 6. Phủ kiểm thử (mục 10 của hướng dẫn)
Đã phủ: A đọc được; chép A→B không đọc được; cấp cho B đọc được dữ liệu cũ; H chép thư mục hoặc tệp khóa; B dùng tệp khóa của A; sửa yêu cầu/giấy phép; mất một hoặc cả hai bản; hai bản khác nhau; mất khóa thiết bị; nhập dở dang; khôi phục DEK từ Vault trên máy độc lập; sai mật khẩu không cấp được; không tệp nào chứa DEK dạng rõ.

Tương thích dữ liệu: dùng chính `Module_BaoMatAES` trong DLL Release với khóa giả — v1, v2, v5, v3 (Excel), nhật ký đều giải được trên "máy B".

Kiểm thử giả lập mỗi máy bằng một lớp mã hóa riêng; DPAPI thật chỉ thử lưu và nạp trên một máy.

Chưa phủ (thuộc GĐ sau): WAL/journal/tệp tạm/backup; giả lập hai máy Windows thật.

## 6b. LicenseAuthority
- Chạy: cả thư mục `LicenseAuthority\bin\Release\net8.0-windows` (cần .NET 8 Desktop Runtime). Dữ liệu nằm trong `DuLieu\` cạnh exe.
- Đăng nhập: mặc định `0000`, bắt buộc đổi; PBKDF2 600.000 vòng có muối; sai 5 lần khóa 5 phút. Đây chỉ là mật khẩu giao diện: xóa `cauhinh.json` thì về `0000`, nhưng vẫn không cấp được nếu thiếu 2 tệp khóa và mật khẩu của chúng.
- Thiết lập một lần: chọn tệp `.pmtdkey` hiện tại, đặt mã bộ dữ liệu, thư mục 2 khóa (USB), 2 mật khẩu khác nhau, nơi lưu Vault. Sau đó sao lưu Vault + khóa, bấm "Thử phục hồi".
- Cấp phát: chọn `.pmtdreq` → đối chiếu tên máy, mã thiết bị → chọn thư mục → cấp → nhập 2 mật khẩu → ra `PhanMemThiDua2026.pmtlic`.
- Nhật ký `DuLieu\NhatKyCapPhat.jsonl`, không chứa mật khẩu, khóa hay DEK.
- Khóa công khai để nhúng vào phần mềm thi đua: `DuLieu\KhoaCongKhaiKy.txt`.
- Chưa có: đặt thời hạn giấy phép trên giao diện (định dạng đã hỗ trợ).

## 7. Tích hợp vào phần mềm thi đua (GĐ6 — đã làm)
Nguồn phía phần mềm nằm DUY NHẤT ở `E:\PhanMemThiDua2026\BanQuyen\` (dự án thử nghiệm biên dịch liên kết).

| Tệp trong dự án chính | Việc |
|---|---|
| `Module_LicenseManager.cs` | Điểm tích hợp: bật/tắt, kiểm tra khi khởi động, giữ khóa trong RAM |
| `Form_KichHoat.cs` | Màn hình kích hoạt |
| `Module_ThuDocKhoa.cs` | Phép thử chỉ đọc khi nhập giấy phép, gỡ tệp khóa thô |
| `Program.cs` | Bước 3c: kiểm tra giấy phép trước khi đụng CSDL |
| `Module_TepKhoa.cs` | Khi bật: `Nap()` chỉ trả khóa lấy từ giấy phép |
| `PhanMemThiDua2026.csproj` | Nhúng khóa công khai; khi bật không chép `.pmtdkey` vào bản build |

### Bật bản quyền
1. Trong LicenseAuthority: Thiết lập khóa → sao lưu → **Thử phục hồi** (phải báo ĐẠT với tệp `.pmtdkey` đang dùng).
2. Chép `DuLieu\KhoaCongKhaiKy.txt` thành `E:\PhanMemThiDua2026\BanQuyen\KhoaCongKhaiKy.txt`.
3. Build Release; dòng build phải ghi "Bản quyền: BẬT".
4. Bản phát hành không được chứa `.pmtdkey` (thư mục bin cũ có thể còn sót: xóa trước khi đóng gói).
5. Mỗi máy: Tạo yêu cầu → Chỉ huy cấp → Nhập tệp khóa → đồng ý xóa tệp khóa cũ.

Tắt: bỏ tệp `BanQuyen\KhoaCongKhaiKy.txt` rồi build lại (máy đã xóa `.pmtdkey` phải chép lại tệp đó).

Sao lưu / khôi phục (ServiceBackup, ServiceRestore) chỉ đụng 4 CSDL và `csdlex.xlsx`, không đụng `KhoaBaoMat`; khóa của chúng vẫn do phần mềm chính trao.

## 8. Giới hạn
- Việc chống chép dựa vào DPAPI của máy + dấu phần cứng. Ghost sang bo mạch khác bị chặn **nếu** bo mạch có UUID hoặc số sê-ri riêng; bo mạch để trống hay giống nhau thì không chặn được (LicenseAuthority cảnh báo khi cấp). Chưa thử trên hai máy thật.
- Thay bo mạch chủ, hoặc BIOS đổi UUID / số sê-ri khi cập nhật, thì phải xin cấp lại. Máy ảo chép nguyên cấu hình giữ nguyên UUID nên không bị chặn.
- Mọi tài khoản Windows trên máy được cấp đều dùng được. Cài lại Windows thì phải xin cấp lại.
- Máy cũ còn khóa thiết bị và giấy phép vẫn dùng được (offline không thu hồi được).
- **Ai đã có tệp `.pmtdkey` thô hoặc bản phần mềm cũ nhúng khóa thì vẫn giải mã được dữ liệu**, vì DEK giữ nguyên. Muốn chặn phải đổi DEK và mã hóa lại (ngoài phạm vi).
- `LayKhoaHeThongDungChung` còn nhánh khóa dự phòng viết cứng — cần kiểm tra khóa này có trùng khóa thật không.
- Người có quyền cao trên máy được cấp vẫn trích được khóa khi phần mềm chạy.
- Mất Vault và mọi bản sao khóa thô thì không khôi phục được dữ liệu.
