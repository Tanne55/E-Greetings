# 1. Chuẩn bị máy
| Phần mềm | Phiên bản | Ghi chú |
| Windows | 10 hoặc 11 | |
| .NET SDK | 10, bản có ASP.NET Core Runtime 10.0.16 trở lên | Các bản thấp hơn có lỗ hổng bảo mật đã công bố. Tải ở `https://dotnet.microsoft.com/download/dotnet/10.0` |
| SQL Server | 2019 trở lên, bản Express hoặc Developer đều được | Đăng nhập bằng tài khoản Windows |
| SQL Server Management Studio | Bản bất kỳ | Chỉ cần khi tạo CSDL bằng script hoặc sao lưu |
| Trình duyệt | Chrome hoặc Edge bản mới | |
Kiểm tra .NET bằng PowerShell. Danh sách phải có `Microsoft.AspNetCore.App 10.0.16` hoặc cao hơn:
    dotnet --list-runtimes
Cần mạng Internet ở lần chạy đầu để tải các gói thư viện, và mỗi khi hiện mã QR.
# 2. Cài đặt và chạy
1. Giải nén bài nộp, mở PowerShell trong thư mục chứa file `EGreetings.sln` (thư mục `Source`). Hoặc tải từ GitHub:
    git clone https://github.com/Tanne55/E-Greetings
1. Nếu SQL Server không nằm ở `localhost` (ví dụ bản Express là `localhost\SQLEXPRESS`), sửa phần `Server=` của `ConnectionStrings:Default` trong file `src/EGreetings.Web/appsettings.json`. Trong file JSON, dấu `\` phải viết thành `\\`.
1. Chạy ứng dụng:
    dotnet run --project src/EGreetings.Web --launch-profile http
1. Mở `http://localhost:5248` trên trình duyệt.

Lần chạy đầu, ứng dụng tự tạo CSDL `EGreetingsDb`, 6 danh mục, 24 mẫu thiệp và 1 tài khoản Admin. Bấm Ctrl+C trong PowerShell để dừng.
## 2.1 Tài khoản Admin
Email mặc định là `admin@egreetings.local`. Mật khẩu được sinh ngẫu nhiên ở lần chạy đầu và ghi vào file `src/EGreetings.Web/App_Data/admin-login.txt`.

Muốn tự chọn email và mật khẩu, đặt hai khoá này trước lần chạy đầu tiên:
    dotnet user-secrets set "Seed:AdminEmail" "EMAIL" --project src/EGreetings.Web
    dotnet user-secrets set "Seed:AdminPassword" "MATKHAU" --project src/EGreetings.Web
## 2.2 Tạo CSDL bằng script (không bắt buộc)
Ứng dụng tự tạo CSDL nên bước này chỉ dùng khi muốn tạo trước bằng tay.
1. Mở SQL Server Management Studio, kết nối tới máy chủ.
1. Mở file `database/EGreetingsDb.sql` rồi bấm **Execute**.
1. Chạy ứng dụng. Danh mục, mẫu thiệp và tài khoản Admin được thêm ở lần chạy đầu.
## 2.3 Chạy test
    dotnet test
Test tạo một CSDL tạm trên `localhost` và tự xoá khi xong.
# 3. Bật các dịch vụ bên ngoài
Ứng dụng chạy được khi chưa có khoá nào. Bảng dưới cho biết mỗi dịch vụ làm gì và khi thiếu thì sao.
| Dịch vụ | Dùng để | Khi chưa có khoá |
| Google | Đăng nhập | Ẩn nút Google |
| Gmail | Gửi email | Ghi email ra `src/EGreetings.Web/App_Data/outbox` |
| Cloudflare R2 | Lưu ảnh | Lưu vào `src/EGreetings.Web/wwwroot/uploads` |
| SePay | Tự xác nhận chuyển khoản | Người dùng nhập mã giao dịch, Admin duyệt tay |
Khoá lưu bằng User Secrets trên máy, không ghi vào mã nguồn. Mỗi khoá một lệnh, thay `TEN_KHOA` và `GIA_TRI`, rồi khởi động lại ứng dụng:
    dotnet user-secrets set "TEN_KHOA" "GIA_TRI" --project src/EGreetings.Web
User Secrets chỉ được đọc khi chạy bằng lệnh ở mục 2 (môi trường Development). Khi đưa lên máy chủ, đặt cùng các khoá đó bằng biến môi trường, thay dấu `:` bằng hai dấu gạch dưới.
## 3.1 Google
1. Vào Google Cloud Console, tạo OAuth client loại Web application.
1. Thêm redirect URI `https://localhost:7108/signin-google`.
1. Đặt khoá `Authentication:Google:ClientId` và `Authentication:Google:ClientSecret`.
1. Chạy bằng https rồi mở `https://localhost:7108`:
    dotnet run --project src/EGreetings.Web --launch-profile https
1. Nếu trình duyệt báo chứng chỉ không tin cậy, chạy lệnh sau một lần:
    dotnet dev-certs https --trust
## 3.2 Gmail
1. Bật xác minh 2 bước cho tài khoản Google dùng để gửi.
1. Tạo App Password trong phần bảo mật của tài khoản.
1. Đặt khoá `Email:Smtp:User` là địa chỉ Gmail và `Email:Smtp:Password` là App Password.

Có hai khoá này thì ứng dụng gửi email thật, kể cả thiệp hằng ngày của các gói đang hoạt động, ngay khi khởi động.
## 3.3 Cloudflare R2
1. Trong Cloudflare, mở R2 và tạo một bucket.
1. Tạo API token có quyền đọc và ghi bucket đó.
1. Đặt 4 khoá: `Storage:R2:AccountId`, `Storage:R2:AccessKeyId`, `Storage:R2:SecretAccessKey`, `Storage:R2:Bucket`.
## 3.4 SePay và tài khoản ngân hàng
1. Đặt tài khoản nhận tiền: `Subscription:BankName`, `Subscription:AccountNumber`, `Subscription:AccountName`. Tên ngân hàng dùng tên ngắn hoặc mã của VietQR, ví dụ `MBBank`, `VCB`, `970436`.
1. Trên `my.sepay.vn`, liên kết tài khoản ngân hàng đó.
1. Tạo một chuỗi ngẫu nhiên dài làm khoá, đặt vào `Sepay:ApiKey`.
1. Trong mục Webhooks của SePay, tạo webhook tới `https://TENMIEN/sepay/webhook`, kiểu xác thực API Key, dùng đúng chuỗi trên.
1. Khi chạy trên máy cá nhân, SePay không gọi được `localhost`. Mở một đường hầm rồi dùng địa chỉ nó cấp làm TENMIEN:
    cloudflared tunnel --url http://localhost:5248

Phí gói đổi ở `Subscription:MonthlyFee` trong `appsettings.json`.
# 4. Sao lưu CSDL
1. Trong SQL Server Management Studio, bấm chuột phải vào `EGreetingsDb`, chọn **Tasks** rồi **Back Up**.
1. Chọn kiểu Full, bấm **OK**. File `.bak` nằm trong thư mục Backup của SQL Server.

Ảnh người dùng tải lên nằm ngoài CSDL: chép thêm thư mục `wwwroot/uploads` hoặc bucket R2.
## 4.1 Khôi phục bản sao lưu trong bài nộp
`Database/EGreetingsDb.bak` chỉ chứa dữ liệu mẫu. File này cần SQL Server 2022 trở lên; với SQL Server 2019, dùng script ở mục 2.2 hoặc để ứng dụng tự tạo CSDL.
1. Dừng ứng dụng. Chép file `.bak` vào thư mục Backup của SQL Server, vì SQL Server thường không đọc được thư mục cá nhân.
1. Bấm chuột phải vào **Databases**, chọn **Restore Database**. Chọn **Device** rồi chọn file `.bak`.
1. Ở ô **Database** của phần Destination, sửa tên thành `EGreetingsDb`. Ứng dụng chỉ dùng CSDL có tên này.
1. Nếu máy đã có `EGreetingsDb`, vào trang **Options**, đánh dấu **Overwrite the existing database**. Dữ liệu cũ sẽ mất.
1. Bấm **OK**, chạy ứng dụng, rồi đăng nhập Admin bằng tài khoản trong `Database/admin-login.txt`.
# 5. Đưa lên máy chủ
- Đặt `AllowedHosts` trong `appsettings.json` thành tên miền của trang.
- Luôn dùng https.
- Giữ ứng dụng chạy liên tục. Bộ lập lịch gửi thiệp nằm trong ứng dụng, nên ứng dụng tắt thì không có thiệp hằng ngày.
- Không chép thư mục `App_Data` và `logs` từ máy phát triển.
# 6. Lỗi thường gặp
| Hiện tượng | Nguyên nhân và cách xử lý |
| Ứng dụng dừng, báo không kết nối được SQL Server | Dịch vụ SQL Server chưa chạy, hoặc sai tên máy chủ. Xem lại bước 2 của mục 2 |
| Báo cổng 5248 đang được dùng | Một bản khác của ứng dụng còn chạy. Dừng nó bằng Ctrl+C |
| Báo thiếu .NET 10 | Cài .NET SDK 10, rồi mở lại PowerShell |
| Không thấy file `admin-login.txt` | Mật khẩu Admin đã đặt ở `Seed:AdminPassword`, hoặc CSDL đã có Admin từ trước. Dùng Quên mật khẩu; chưa có Gmail thì mở email trong `App_Data/outbox` |
| Email không tới | Xem thư mục Thư rác. Xem cột Trạng thái ở Admin, Giao dịch gửi để biết lỗi. Kiểm tra lại App Password |
| Không thấy mã QR | Thiếu `Sepay:ApiKey`, `BankName` hoặc `AccountNumber`, hoặc máy không có mạng |
| Đã chuyển tiền mà gói chưa bật | Webhook chưa tới. Kiểm tra đường hầm còn chạy và địa chỉ trên SePay còn đúng; Admin duyệt tay được |
| Lỗi khác | Xem file mới nhất trong `src/EGreetings.Web/logs` |
