# E-Greetings

Website gửi thiệp điện tử: chọn mẫu, thêm lời nhắn, gửi qua email; có gói gửi thiệp hằng ngày và trang quản trị. English: [README.en.md](README.en.md).

## Chạy ứng dụng

Cần .NET 10 SDK và SQL Server 2019 trở lên (đăng nhập Windows, máy `localhost`). Server khác thì sửa `ConnectionStrings:Default` trong `src/EGreetings.Web/appsettings.json`.

```powershell
dotnet run --project src/EGreetings.Web --launch-profile http
```

Mở http://localhost:5248. Lần chạy đầu tự tạo CSDL `EGreetingsDb`, 24 mẫu thiệp và 1 Admin. Email và mật khẩu Admin nằm trong `src/EGreetings.Web/App_Data/admin-login.txt`.

Chạy test:

```powershell
dotnet test
```

## Bật các dịch vụ bên ngoài

Không có khoá thì ứng dụng vẫn chạy: nút Google tự ẩn, chuyển khoản do Admin duyệt tay, ảnh lưu vào `wwwroot/uploads`, email ghi ra `App_Data/outbox`. Khoá lưu bằng User Secrets, không ghi vào mã nguồn. Mỗi khoá một lệnh:

```powershell
dotnet user-secrets set "TÊN_KHOÁ" "giá trị" --project src/EGreetings.Web
```

| Dịch vụ | Lấy ở đâu | Tên khoá |
| --- | --- | --- |
| Google | Google Cloud Console → OAuth client loại Web, redirect URI `https://localhost:7108/signin-google` | `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret` |
| Cloudflare R2 | Cloudflare → R2 → tạo bucket và API token có quyền đọc ghi | `Storage:R2:AccountId`, `Storage:R2:AccessKeyId`, `Storage:R2:SecretAccessKey`, `Storage:R2:Bucket` |
| Gmail | Tài khoản Google bật xác minh 2 bước → App Password | `Email:Smtp:User`, `Email:Smtp:Password` |
| SePay | my.sepay.vn → liên kết tài khoản ngân hàng → tạo webhook (xem bên dưới) | `Sepay:ApiKey` |

- Đăng nhập Google cần https: chạy với `--launch-profile https` rồi mở https://localhost:7108.
- Phí gói: `Subscription:MonthlyFee` trong `appsettings.json`.
- Tài khoản ngân hàng nhận chuyển khoản: đặt `Subscription:BankName`, `Subscription:AccountNumber`, `Subscription:AccountName` bằng lệnh User Secrets ở trên, không ghi vào `appsettings.json` vì kho mã nguồn là công khai. `BankName` phải là tên ngắn hoặc mã ngân hàng của VietQR (ví dụ `MBBank`, `VCB`, `970436`) để vẽ được mã QR.

### Chuyển khoản tự xác nhận (SePay)

Có `Sepay:ApiKey` và đủ `BankName`, `AccountNumber` thì người dùng thấy mã QR. Nội dung chuyển khoản là một mã riêng dạng `EG` + 8 ký tự. Khi tiền vào, SePay gọi webhook và gói tự bật. Thiếu một trong hai thì quay về cách cũ: người dùng nhập mã giao dịch, Admin duyệt.

1. Trên my.sepay.vn, liên kết tài khoản ngân hàng nhận tiền. Tài khoản cá nhân dùng được.
2. Vào mục Webhooks, tạo webhook:
   - URL: `https://<tên miền của bạn>/sepay/webhook`.
   - Kiểu xác thực: API Key. Tự đặt một chuỗi ngẫu nhiên dài, rồi lưu đúng chuỗi đó vào `Sepay:ApiKey`.
   - Bật gửi lại khi máy chủ trả lỗi.
3. SePay không gọi được `localhost`. Khi chạy trên máy, mở một đường hầm công khai tới cổng 5248, ví dụ Cloudflare Tunnel (`cloudflared tunnel --url http://localhost:5248`), rồi dùng địa chỉ nó cấp làm URL webhook.
4. Thử mà không cần chuyển tiền thật: dùng nút "Gửi thử" trên trang webhook của SePay, hoặc tự gửi một giao dịch giả. Thay `EGXXXXXXXX` bằng mã hiện trên trang "Gói của tôi", và `KHOA` bằng `Sepay:ApiKey`:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5248/sepay/webhook -Headers @{ Authorization = "Apikey KHOA" } -ContentType "application/json" -Body '{"id":1001,"transferType":"in","transferAmount":50000,"content":"EGXXXXXXXX chuyen tien","referenceCode":"FT001"}'
```

Chuyển thiếu tiền hoặc ghi sai nội dung thì khoản vẫn Chờ duyệt để Admin duyệt tay. Ứng dụng ghi log từng trường hợp như vậy.

## Cơ sở dữ liệu

Tạo CSDL bằng script thay vì để ứng dụng tự tạo: chạy `database/EGreetingsDb.sql`.

Sao lưu CSDL đang dùng (file nằm trong thư mục Backup mặc định của SQL Server):

```powershell
sqlcmd -S localhost -E -C -Q "BACKUP DATABASE EGreetingsDb TO DISK='EGreetingsDb.bak' WITH INIT"
```

Bản này chứa email người dùng thật, không đưa vào bài nộp. `tools/pack.ps1` tự tạo bản sao lưu chỉ có dữ liệu mẫu.

## Tài liệu

Mỗi loại có bản tiếng Việt (`_VI`) và tiếng Anh (`_EN`):

- `E-Greetings_SRS_*.docx`: đặc tả yêu cầu và thiết kế.
- `E-Greetings_UserGuide_*.docx`: hướng dẫn sử dụng.
- `E-Greetings_InstallationGuide_*.docx`: hướng dẫn cài đặt.
- `E-Greetings_ProjectReport_*.docx`: báo cáo dự án.

Sửa nội dung trong các file `.md` ở `docs/srs`, rồi tạo lại các file Word (ghi đè file cũ):

```powershell
python docs/srs/build.py --doc all
```

```powershell
powershell -ExecutionPolicy Bypass -File docs/srs/finalize.ps1 -Doc all
```

Đóng gói bài nộp (mã nguồn, CSDL, tài liệu) thành một file zip:

```powershell
powershell -ExecutionPolicy Bypass -File tools/pack.ps1 -Out D:/nop-bai
```

Khi đưa lên máy chủ thật: đặt `AllowedHosts` thành tên miền và dùng https.
