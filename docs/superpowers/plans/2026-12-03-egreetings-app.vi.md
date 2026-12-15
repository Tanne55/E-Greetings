# Kế hoạch thực hiện E-Greetings

Bản tiếng Việt của `2026-12-03-egreetings-app.md`. Tên file, tên hàm và tên test giữ nguyên tiếng Anh để khớp với code.

**Mục tiêu:** Xây website E-Greetings: gửi thiệp điện tử cá nhân hoá qua email, bán gói gửi thiệp hằng ngày theo tháng, và cho Admin quản lý toàn bộ kèm báo cáo theo ngày.

**Kiến trúc:** Một project ASP.NET Core MVC, controller mỏng gọi các lớp service, cộng một project test xUnit. Google, Stripe, Cloudflare R2 và SMTP đều nằm sau một interface nhỏ hoặc một công tắc cấu hình. Chưa có khoá thì ứng dụng vẫn chạy trọn luồng bằng ổ đĩa máy, chuyển khoản và thư mục email đi.

**Công nghệ:** .NET 10, EF Core 10 + SQL Server, ASP.NET Core Identity, Bootstrap 5, jQuery Validation, MailKit, Stripe.net, AWSSDK.S3 (R2), xUnit.

**Đặc tả:** `E-Greetings_SRS_VI.docx` (tiếng Anh: `E-Greetings_SRS_EN.docx`), đề bài gốc `E-Greetings.doc`.

## Quyết định bổ sung ngày 03/12/2026

| Chủ đề | Quyết định | Lý do |
| --- | --- | --- |
| Đăng nhập | Email + mật khẩu, **Google**, và đặt lại mật khẩu qua email | ASP.NET Core Identity hỗ trợ sẵn |
| Thanh toán (15/12) | **Bỏ Stripe.** Chỉ còn chuyển khoản: SePay tự xác nhận, Admin duyệt tay làm dự phòng. Các mục nhắc Stripe bên dưới là lịch sử | SePay đã chạy được với tiền thật; Stripe không mở được tài khoản ở Việt Nam |
| Thanh toán (09/12) | **SePay** tự xác nhận chuyển khoản qua mã QR bằng webhook; Admin duyệt tay vẫn giữ làm dự phòng | SePay liên kết được tài khoản ngân hàng cá nhân, nên thu được tiền thật mà không cần đăng ký doanh nghiệp |
| Thanh toán (03/12, đã bỏ phần Stripe) | **Stripe Checkout** (thẻ, tự duyệt) **và** chuyển khoản (Admin duyệt) | Việt Nam không có trong danh sách quốc gia mở tài khoản Stripe, nên Stripe chỉ chạy chế độ test; chuyển khoản là đường thu tiền thật |
| Kỳ phí | Mỗi tháng dương lịch trả một lần, không tự gia hạn | Đề bài: hết tháng chưa trả thì tắt dịch vụ |
| Lưu ảnh | **Cloudflare R2** (miễn phí 10 GB, không tính phí tải ra), chưa cấu hình thì lưu ổ đĩa máy | Tương thích S3, chỉ thêm một gói thư viện |
| Email | Gmail SMTP, chưa cấu hình thì ghi `App_Data/outbox/*.eml` | Demo được cả khi không có mạng |

## Ràng buộc chung

- Nền `net10.0`; gói của Microsoft dùng 10.0.x. CSDL tên `EGreetingsDb`.
- Khối code nào cũng có comment giải thích logic (quy định eProject). Comment và giao diện bằng tiếng Việt, tên biến và hàm bằng tiếng Anh.
- Khoá bí mật chỉ nằm trong User Secrets: `Authentication:Google:*`, `Stripe:*`, `Storage:R2:*`, `Email:Smtp:*`, `Seed:AdminPassword`.
- Tích hợp nào chưa có khoá thì ẩn trên giao diện và không gây lỗi.
- Thời gian lưu UTC; tính kỳ phí và giờ gửi theo giờ Việt Nam (UTC+7). Tiền là `decimal(12,2)` VNĐ; gửi sang Stripe không có phần thập phân.
- Giới hạn: ảnh JPG/PNG 2 MB; lời nhắn 1000 ký tự; lời nhắn của gói 500; gửi thủ công tối đa 10 người nhận; gói cần tối thiểu 10 người nhận.
- Form POST nào cũng có antiforgery token (riêng webhook Stripe kiểm tra chữ ký).
- Thư mục chưa phải kho Git và chưa có yêu cầu tạo, nên các task không có bước commit.

## Năm tình huống dễ sai nhất

1. Stripe báo cùng một thanh toán hai lần (trang quay về và webhook): chỉ ghi một lần. (Task 6)
2. Admin duyệt khoản của tháng trước khi gói đã hết hạn: thanh toán được duyệt nhưng gói không bật. (Task 6)
3. Dịp đầu tháng 1 vẫn được chọn từ ngày 28/12. (Task 1)
4. Ai đó đăng ký bằng email của người khác, rồi chủ email đăng nhập bằng Google: mật khẩu cũ mất hiệu lực. (Task 3)
5. Ứng dụng khởi động lại khi đang gửi thiệp hằng ngày: không ai nhận thiệp thứ hai trong ngày. (Task 7)

## Các task

| Task | Nội dung | File chính | Kiểm chứng bằng test |
| --- | --- | --- | --- |
| 1. Khung dự án và luật nghiệp vụ | `VnClock`, `EmailList`, `YouTubeLink`, `BillingPeriod`, `OccasionPicker` | `src/EGreetings.Web/Domain/` | Tách email và báo dòng sai; chặn link giả YouTube; tìm tháng chưa trả; dịp vắt qua năm mới; ngày 29/2 |
| 2. CSDL và dữ liệu mẫu | Entity đúng mục 8 của SRS, migration, 6 danh mục, 24 mẫu thiệp, 1 Admin | `Data/` | Mỗi người một gói đang mở; không trùng phiên Stripe; chạy seed nhiều lần không nhân đôi |
| 3. Tài khoản và Google | Đăng ký, đăng nhập, quên mật khẩu, Google, khoá tài khoản | `Services/`, `Controllers/AccountController.cs` | Google tạo tài khoản vai trò User; gỡ mật khẩu cũ khi liên kết; tài khoản bị khoá không vào được |
| 4. Trang công khai và lưu ảnh | Trang chủ, danh mục, chi tiết mẫu, phản hồi; lưu ảnh R2 hoặc ổ đĩa | `Services/Storage.cs`, `Controllers/` | Từ chối file giả ảnh và file quá 2 MB; trang trả 200; mẫu ẩn trả 404 |
| 5. Cá nhân hoá và gửi thiệp | Xem trước, cửa sổ To / Subject / Send, email có ảnh nhúng | `Services/CardService.cs`, `Views/Card/` | Mỗi người nhận một giao dịch; một email lỗi không chặn email khác; lời nhắn được mã hoá HTML |
| 6. Gói Subscribe và thanh toán | Đăng ký gói, chuyển khoản, Stripe Checkout, webhook | `Services/PaymentService.cs`, `Services/StripeGateway.cs` | Tình huống 1 và 2; Stripe thay thế khai báo đang chờ; từ chối 9 email |
| 7. Gửi thiệp hằng ngày | Chạy mỗi 15 phút, chọn mẫu theo 2 chế độ, tắt gói hết hạn | `Services/DailyCardRunner.cs` | Gửi đúng 1 lần mỗi ngày; chờ tới giờ; xoay vòng mẫu; tình huống 5 |
| 8. Admin và báo cáo | 9 màn hình quản trị, báo cáo theo ngày, xuất CSV | `Areas/Admin/`, `Services/ReportService.cs` | Chỉ Admin vào được; không xoá mẫu đã dùng; khoá người dùng thì tắt gói; gộp theo ngày Việt Nam |
| 9. Chạy thử và tài liệu | Đi hết luồng trên trình duyệt ở 1280 px và 375 px; script SQL; README; SRS kèm ảnh chụp thật | `database/`, `README.md` | Xem bằng mắt |

Mỗi task làm theo thứ tự: viết test trước, chạy thấy lỗi, viết code, chạy lại thấy đạt. Chữ ký hàm chi tiết nằm ở bản tiếng Anh.
