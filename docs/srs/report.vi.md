# Certificate of Completion
Xác nhận dự án **E-Greetings** (website gửi thiệp điện tử, ASP.NET Core MVC và SQL Server) do nhóm dưới đây thực hiện từ ngày 26/11/2026 đến ngày 17/12/2026.
| Họ tên | Mã sinh viên | Vai trò |
| Nguyễn Duy Tân | | Trưởng nhóm, BA, backend lõi |
| Phạm Thanh Nhân | | CSDL, phân hệ Admin, test lead |
| Phan Thị Phương Trúc | | Giao diện, phân hệ Người dùng |

| Thông tin | Nội dung |
| Trung tâm | ............................................................ |
| Giảng viên hướng dẫn | ............................................................ |
| Ngày | ............................................................ |
| Chữ ký | ............................................................ |
[[toc]]
# Problem Definition
Các mục có số (ví dụ 1.1 hay 7.2) giữ đúng số của tài liệu SRS, để tiện đối chiếu.
[[include:srs#1.1+]]
[[include:srs#1.2+]]
[[include:srs#1.6+]]
# Customer Requirement Specification
[[include:srs#1.4+]]
[[include:srs#1.5+]]
[[include:srs#2+]]
[[include:srs#3+]]
[[include:srs#4+]]
[[include:srs#5+]]
[[include:srs#6+]]
# Project Plan
Dự án kéo dài 22 ngày, chia thành 4 tuần. Mỗi tuần kết thúc bằng một mốc để kiểm tra tiến độ.
| Tuần | Thời gian | Mục tiêu | Mốc |
| 1 | 26/11 – 29/11 | Phân tích đề bài, SRS, thiết kế CSDL và màn hình | Nộp tài liệu 29/11 |
| 2 | 30/11 – 03/12 | Tài khoản, trang công khai, cá nhân hoá và gửi thiệp | Demo phần 1, 03/12 |
| 3 | 04/12 – 10/12 | Gói Subscribe, thanh toán, gửi hằng ngày, phân hệ Admin, báo cáo | Demo toàn bộ 10/12 |
| 4 | 11/12 – 17/12 | Kiểm thử, sửa lỗi, tài liệu, đóng gói | Nộp bài 17/12 |
## Công nghệ
| Phần | Lựa chọn |
| Ngôn ngữ, nền tảng | C#, ASP.NET Core MVC (.NET 10), Entity Framework Core 10 |
| CSDL | SQL Server 2019 trở lên |
| Giao diện | Razor, Bootstrap 5, jQuery |
| Kiểm thử | xUnit, Chrome |
| Dịch vụ bên ngoài | Gmail SMTP, Google, SePay, Cloudflare R2 |
| Quản lý mã nguồn | Git, GitHub |
[[include:srs#1.3+]]
# E-R Diagrams
[[include:srs#7+]]
[[include:srs#8+]]
# Algorithms
[[include:srs#10]]
# GUI Standards Document
[[include:srs#9.2]]
# Interface Design Document
[[include:srs#9.1+]]
[[include:srs#9.3+]]
# Task Sheet
[[include:srs#11.1]]
# Project Review and Monitoring Report
| Tuần | Kế hoạch | Thực tế | Lệch | Cách xử lý |
| 1 (26/11 – 29/11) | SRS, thiết kế CSDL, thiết kế màn hình, tạo kho Git | Nộp SRS đúng hạn 29/11 | Chưa có kho Git chung | Tạo kho GitHub ngày 15/12, chia lịch sử theo từng phần |
| 2 (30/11 – 03/12) | Tài khoản, trang công khai, gửi thiệp, demo phần 1 | Demo phần 1 đúng ngày 03/12 | Không | – |
| 3 (04/12 – 10/12) | Gói Subscribe, thanh toán, phân hệ Admin, demo toàn bộ, lập bug list | Đủ chức năng, demo ngày 10/12 có chuyển khoản thật, Google thật và Gmail thật. Email STATUS lần 1 gửi 04/12 | Không ghi lại lỗi được nêu ở demo | Kiểm thử lại toàn bộ ngày 15/12 và lập danh sách lỗi mới |
| 4 (11/12 – 17/12) | Kiểm thử xong 13/12, email STATUS lần 2 ngày 14/12, tài liệu, nộp bài | Đến 15/12: bỏ Stripe, sửa 10 lỗi, 103 test đạt, xong các tài liệu | Kiểm thử trễ 2 ngày; email STATUS lần 2 chưa gửi đúng hạn | Làm gộp kiểm thử và tài liệu trong ngày 15/12; email đã soạn, chờ gửi |
## Thay đổi so với kế hoạch
| Ngày | Thay đổi | Lý do |
| 09/12 | Thêm SePay để tự xác nhận chuyển khoản | Admin không phải đối chiếu từng khoản bằng tay |
| 15/12 | Bỏ trả thẻ qua Stripe | Chuyển khoản qua SePay đã đủ dùng, bớt một dịch vụ phải cấu hình và kiểm thử |
## Bài học
- Tạo kho Git ngay ngày đầu để cả nhóm làm chung một bản.
- Ghi lỗi ngay trong buổi demo. Không ghi lại thì sau đó không còn cách nào kiểm tra lỗi đã sửa hay chưa.
- Kiểm tra phiên bản thư viện có lỗ hổng trước khi nộp, không chỉ lúc bắt đầu dự án.
# Unit Testing Check List
[[include:srs#12]]
# Final Check List
## Yêu cầu của đề bài
| # | Yêu cầu | Chức năng | Kiểm tra bằng | Kết quả |
| 1 | Mẫu thiệp chia theo dịp: sinh nhật, đám cưới, năm mới… | FR-03 | TC03.1 | Đạt |
| 2 | Trang chủ có header, footer, đủ liên kết điều hướng và đăng nhập | FR-01, FR-02 | Đi hết luồng trên Chrome | Đạt |
| 3 | Menu có HOME, các dịp, FESTIVALS, SUBSCRIBE, FEEDBACK, LOGIN, Register | FR-02 | Đi hết luồng trên Chrome | Đạt |
| 4 | Admin thêm và xóa mẫu thiệp | FR-20 | TC12.1, TC12.3 | Đạt |
| 5 | Admin xem phản hồi | FR-21 | TC13.1 | Đạt |
| 6 | Admin xem mọi giao dịch: gửi gì, tới đâu, lúc nào | FR-22 | TC14.1 | Đạt |
| 7 | Phải đăng ký tài khoản mới dùng được | FR-05, FR-06 | TC01.1, TC02.1 | Đạt |
| 8 | Cá nhân hoá thiệp bằng lời nhắn, ảnh, video | FR-07, FR-10 | TC05.1 | Đạt, video là link YouTube |
| 9 | Nút Gửi ở link bên cạnh và dưới thiệp, mở cửa sổ To, Subject, Send | FR-08 | TC06.1 | Đạt, là cửa sổ trong trang |
| 10 | Gửi thiệp qua email tới người nhận | FR-09 | TC06.1, email thật ở demo 10/12 | Đạt |
| 11 | Gói gửi thiệp hằng ngày, ít nhất 10 email | FR-12, FR-16 | TC08.1, TC08.2, TC19.1 | Đạt |
| 12 | Khách cũng đăng ký gói được, trả phí theo tháng | FR-12, FR-14 | TC08.1, TC10.1 | Đạt, khách phải tạo tài khoản trước |
| 13 | Admin kiểm tra thanh toán | FR-23, FR-32 | TC15.1, TC15.2 | Đạt, SePay tự xác nhận khoản khớp mã |
| 14 | Chưa trả tiền hoặc hết tháng thì dịch vụ tắt | FR-17 | TC20.1 | Đạt |
| 15 | Admin tắt được gói của người dùng | FR-24 | TC16.1 | Đạt |
| 16 | Báo cáo giao dịch theo ngày | FR-26 | TC18.1 | Đạt |
| 17 | Chỉ Admin cập nhật dữ liệu động của trang | NFR-04 | TC02.3, test 15 trang Admin | Đạt |
| 18 | Người dùng gửi phản hồi | FR-11 | TC07.1 | Đạt |
| 19 | Kiểm tra kiểu dữ liệu ở các ô nhập | FR-27 | TC01.2, TC08.2, TC11.2, TC12.2 | Đạt |
| 20 | Điều hướng mượt | NFR-01, NFR-07 | Đo thời gian tải trang, xem 21 trang ở 375 px | Đạt |
## Yêu cầu phi chức năng
| Mã | Cách kiểm tra | Kết quả |
| NFR-01 | Đo trên Chrome với 100 mẫu thiệp, bỏ bộ nhớ đệm: 4 trang công khai, mỗi trang 5 lần, chậm nhất 0,37 giây | Đạt |
| NFR-02 | 10 email qua Gmail thật mất 11,0 và 12,3 giây (10/12) | Đạt phần 10 người nhận; lượt 50 gói chưa đo |
| NFR-03 | Mật khẩu do ASP.NET Core Identity băm | Đạt |
| NFR-04 | Test 15 trang Admin, test form thiếu mã chống giả mạo, test mã hoá lời nhắn | Đạt |
| NFR-05 | Quét lịch sử Git, không thấy khoá hay số tài khoản ngân hàng | Đạt |
| NFR-06 | TC05.2, test tải ảnh | Đạt |
| NFR-07 | 21 trang ở 375 px không tràn ngang; gửi một thiệp trong 5 bước | Đạt ở 375 px và 1280 px; chưa xem ở 360 px và 1920 px |
| NFR-08 | Chrome 159, Edge | Đạt với Chrome và Edge; Firefox chưa test |
| NFR-09 | TC06.3, test kho ảnh lỗi | Đạt |
| NFR-10 | Test báo cáo theo ngày Việt Nam | Đạt |
| NFR-11 | Test mọi hàm có comment; hàm một dòng dùng chung comment của lớp | Đạt |
| NFR-12 | Cài theo Installation Guide trên bản tải mới, Windows 11 | Đạt; máy test còn dùng Runtime 10.0.12, chưa kiểm tra với 10.0.16 |
| NFR-13 | Test webhook với khoá đúng và sai | Đạt |
## Tài liệu và sản phẩm nộp
| Mục | Trạng thái ngày 15/12/2026 |
| Mã nguồn có comment | Xong |
| Script CSDL và bản sao lưu | Xong |
| Project Report đủ 13 phần | Xong, chờ điền và ký Certificate |
| SRS, User Guide, Installation Guide (tiếng Việt và tiếng Anh) | Xong |
| Email STATUS lần 1 | Đã gửi 04/12 |
| Email STATUS lần 2 | Đã soạn, chưa gửi |
| Feedback form và email nộp bài | Làm khi nộp, 17/12 |
