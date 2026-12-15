# 1. Giới thiệu
## 1.1 Phát biểu bài toán
Nhiều người muốn gửi lời chúc vào dịp sinh nhật, đám cưới hay lễ Tết nhưng ở xa, hoặc không kịp mua và gửi thiệp giấy. E-Greetings là website giải quyết việc này: người dùng chọn một mẫu thiệp theo dịp, thêm lời nhắn, ảnh hoặc video YouTube, rồi hệ thống gửi thiệp qua email tới người nhận.

Người muốn gửi thường xuyên có thể đăng ký gói Subscribe trả phí theo tháng. Hệ thống tự gửi thiệp mỗi ngày tới danh sách email của họ. Admin quản lý mẫu thiệp, người dùng, thanh toán và xem báo cáo theo ngày.

Tài liệu này dành cho nhóm phát triển và giảng viên hướng dẫn, dùng để đối chiếu khi code, test và nghiệm thu.
## 1.2 Phạm vi
**Trong phạm vi**
- Trang công khai: trang chủ, thiệp theo dịp (Sinh nhật, Đám cưới, Năm mới, Lễ hội…), Subscribe, Feedback, Đăng nhập, Đăng ký.
- Tài khoản: đăng nhập bằng email hoặc Google, đặt lại mật khẩu qua email.
- Người dùng: cá nhân hoá thiệp, xem trước, gửi qua cửa sổ To / Subject / Send.
- Gói Subscribe trả phí theo tháng: tối thiểu 10 email nhận, gửi thiệp mỗi ngày theo 2 chế độ (hệ thống tự chọn mẫu theo dịp, hoặc theo danh sách mẫu người dùng chọn trước).
- Thanh toán gói bằng chuyển khoản qua mã QR (SePay tự xác nhận khi tiền vào; chưa cấu hình thì Admin duyệt).
- Admin: quản lý danh mục, mẫu thiệp, người dùng, phản hồi, giao dịch, thanh toán, báo cáo theo ngày.
- Lưu ảnh trên Cloudflare R2 hoặc trên ổ đĩa máy chủ.

**Ngoài phạm vi**
- Tự động gia hạn gói và trừ tiền định kỳ.
- Tải video lên. Video chỉ là link YouTube.
- Ứng dụng mobile, giao diện nhiều ngôn ngữ, trình thiết kế thiệp kéo-thả.
## 1.3 Nhóm thực hiện
| Mã | Thành viên | Vai trò | Phụ trách trong tài liệu |
| TV1 | Nguyễn Duy Tân | Trưởng nhóm, BA, backend lõi | Mục 1–5, 10, 13 |
| TV2 | Phạm Thanh Nhân | CSDL, phân hệ Admin, test lead | Mục 6–8, 12 |
| TV3 | Phan Thị Phương Trúc | Giao diện, phân hệ Người dùng | Mục 9 |
## 1.4 Thuật ngữ
| Thuật ngữ | Ý nghĩa |
| Danh mục (Category) | Một dịp gửi thiệp: Sinh nhật, Đám cưới, Năm mới… |
| Mẫu thiệp (Template) | Ảnh nền và lời chúc mặc định do Admin đăng |
| Thiệp (Card) | Một mẫu đã được cá nhân hoá: lời nhắn, ảnh, link YouTube |
| Giao dịch gửi (Transaction) | Một lần gửi một thiệp tới một email, kèm thời gian và kết quả |
| Gói Subscribe | Dịch vụ trả phí theo tháng, tự gửi thiệp mỗi ngày tới danh sách email |
| Thanh toán (Payment) | Khoản phí của một tháng: chuyển khoản, SePay tự xác nhận hoặc Admin duyệt |
| Mã thanh toán (PayCode) | Mã dạng EG + 8 ký tự, người dùng ghi vào nội dung chuyển khoản để hệ thống nhận ra khoản tiền |
| Bộ lập lịch (Scheduler) | Tác vụ nền trong ứng dụng, chạy mỗi 15 phút để gửi thiệp và tắt gói hết hạn |
| Webhook | Lời gọi SePay gửi tới ứng dụng để báo đã thu tiền |
## 1.5 Tác nhân
| Tác nhân | Mô tả | Loại |
| Khách (Guest) | Người chưa đăng nhập: xem thiệp, đăng ký, gửi phản hồi | Chính |
| Người dùng (User) | Đã có tài khoản: gửi thiệp, đăng ký và quản lý gói Subscribe | Chính |
| Admin | Quản trị nội dung, người dùng, thanh toán, báo cáo | Chính |
| Bộ lập lịch | Gửi thiệp hằng ngày, tắt gói hết hạn | Phụ (hệ thống) |
| Dịch vụ email (Gmail SMTP) | Chuyển email tới người nhận | Phụ (bên ngoài) |
| Google | Xác nhận danh tính khi đăng nhập | Phụ (bên ngoài) |
| SePay | Theo dõi tài khoản ngân hàng, báo khi có tiền chuyển vào | Phụ (bên ngoài) |
## 1.6 Giả định và ràng buộc
- Đề bài vừa nói Khách đăng ký gói được, vừa nói phải có tài khoản. Nhóm chọn: Khách bấm Subscribe sẽ được chuyển sang đăng nhập hoặc đăng ký, rồi quay lại form gói.
- Phí gói là 50.000 đ mỗi tháng dương lịch, đổi được trong `appsettings.json`. Đăng ký giữa tháng vẫn trả trọn phí tháng đó. Được trả trước tối đa một tháng.
- Hết ngày cuối tháng mà chưa có thanh toán tháng sau được duyệt thì gói tự tắt.
- SePay liên kết được tài khoản ngân hàng cá nhân, không cần đăng ký doanh nghiệp. Gói miễn phí của SePay giới hạn khoảng 50 giao dịch mỗi tháng, đủ cho demo. Thu tiền bán hàng thật vẫn phải đăng ký kinh doanh và kê khai thuế theo quy định.
- Ảnh tải lên: JPG hoặc PNG, tối đa 2 MB. Video: link YouTube hợp lệ.
- Email gửi qua Gmail SMTP bằng App Password. Tài khoản Gmail miễn phí bị giới hạn khoảng 500 email mỗi ngày, đủ cho demo.
- Bộ lập lịch nằm trong ứng dụng, nên ứng dụng phải đang chạy thì thiệp hằng ngày mới được gửi.
- Google, SePay, R2 và Gmail đều là tuỳ chọn. Thiếu khoá của dịch vụ nào thì phần đó tự ẩn hoặc dùng cách thay thế trên máy (mục 13.2).
# 2. Sơ đồ use case
Hệ thống có 22 use case chia cho 7 tác nhân. Người dùng kế thừa mọi use case của Khách. Các bảng dưới đây đủ thông tin để vẽ lại sơ đồ bằng StarUML, draw.io hoặc Visio.
## 2.1 Đặc tả để vẽ lại
Khung hệ thống tên “E-Greetings” ở giữa. Tác nhân chính (Khách, Người dùng, Admin) đặt bên trái, tác nhân phụ đặt bên phải. Mỗi use case là một hình elip có mã và tên.
| Tác nhân | Use case nối trực tiếp (association) |
| Khách | UC01, UC03, UC04, UC07 |
| Người dùng | UC02, UC05, UC06, UC08, UC09, UC10, UC21, UC22 |
| Admin | UC02, UC11, UC12, UC13, UC14, UC15, UC16, UC17, UC18, UC22 |
| Bộ lập lịch | UC19, UC20 |
| Dịch vụ email | UC06, UC19, UC22 |
| Google | UC21 |
| SePay | UC10 |

| Từ | Quan hệ | Tới | Ý nghĩa |
| Người dùng | Kế thừa (tam giác rỗng) | Khách | Người dùng làm được mọi việc của Khách |
| UC06 Gửi thiệp | «include» | UC05 Cá nhân hoá thiệp | Luôn cá nhân hoá trước khi gửi |
| UC04 Xem chi tiết mẫu | «extend» | UC03 Xem thiệp theo dịp | Chỉ xảy ra khi bấm vào một mẫu |
| UC08 Đăng ký gói | «include» | UC10 Thanh toán tháng | Đăng ký gói phải kèm thanh toán tháng đầu |
| UC15 Duyệt thanh toán | «include» | UC16 Kích hoạt / tắt gói | Duyệt xong thì gói được kích hoạt |
| UC21 Đăng nhập bằng Google | «extend» | UC02 Đăng nhập | Một cách đăng nhập khác |
| UC22 Đặt lại mật khẩu | «extend» | UC02 Đăng nhập | Chỉ xảy ra khi quên mật khẩu |

Các use case của Người dùng và Admin đều yêu cầu đã đăng nhập. Điều này ghi ở tiền điều kiện (mục 3), không vẽ «include» UC02 để sơ đồ gọn.
## 2.2 Sơ đồ
![Sơ đồ use case tổng quát: 7 tác nhân, 22 use case](vi-usecase)
# 3. Đặc tả use case
11 use case quan trọng nhất được đặc tả chi tiết. Các use case còn lại là thao tác xem hoặc thêm, sửa, xóa đơn giản, đủ rõ qua bảng dưới. Cột Demo cho biết use case được trình bày ở demo 1 (03/12) hay demo 2 (10/12).
## 3.1 Danh sách use case
| Mã | Tên | Tác nhân | Mô tả ngắn | Demo |
| UC01 | Đăng ký tài khoản | Khách | Tạo tài khoản bằng họ tên, email, mật khẩu | 1 |
| UC02 | Đăng nhập / Đăng xuất | Người dùng, Admin | Đăng nhập bằng email và mật khẩu, chuyển trang theo vai trò | 1 |
| UC03 | Xem thiệp theo dịp | Khách, Người dùng | Danh sách mẫu theo danh mục, phân trang, tìm theo tên | 1 |
| UC04 | Xem chi tiết mẫu thiệp | Khách, Người dùng | Ảnh lớn, lời chúc mặc định, nút “Dùng mẫu này” | 1 |
| UC05 | Cá nhân hoá thiệp | Người dùng | Sửa lời nhắn, thêm ảnh, link YouTube, xem trước ngay khi gõ | 1 |
| UC06 | Gửi thiệp | Người dùng, Dịch vụ email | Cửa sổ To / Subject / Send, gửi email, lưu giao dịch | 1 |
| UC07 | Gửi phản hồi | Khách, Người dùng | Form họ tên, email, nội dung | 2 |
| UC08 | Đăng ký gói Subscribe | Người dùng | Nhập tối thiểu 10 email, chọn chế độ chọn mẫu, lời nhắn chung, giờ gửi | 2 |
| UC09 | Quản lý gói của tôi | Người dùng | Xem trạng thái, hạn gói, sửa danh sách email và mẫu, lịch sử thanh toán | 2 |
| UC10 | Thanh toán tháng | Người dùng, SePay | Chuyển khoản qua mã QR hoặc khai báo chuyển khoản | 2 |
| UC11 | Quản lý danh mục | Admin | Thêm, sửa, ẩn danh mục dịp | 1 |
| UC12 | Quản lý mẫu thiệp | Admin | Thêm, sửa, ẩn, xóa mẫu, tải ảnh | 1 |
| UC13 | Xem phản hồi | Admin | Danh sách phản hồi, đánh dấu đã đọc | 2 |
| UC14 | Xem giao dịch gửi thiệp | Admin | Lọc theo ngày, người gửi, trạng thái, nguồn | 2 |
| UC15 | Duyệt thanh toán | Admin | Duyệt hoặc từ chối khai báo chuyển khoản | 2 |
| UC16 | Kích hoạt / tắt gói | Admin | Bật hoặc tắt gói thủ công, kèm lý do | 2 |
| UC17 | Quản lý người dùng | Admin | Xem danh sách, khoá hoặc mở khoá tài khoản | 2 |
| UC18 | Xem báo cáo theo ngày | Admin | Số thiệp gửi theo ngày và danh mục, tiền gói đã duyệt | 2 |
| UC19 | Gửi thiệp hằng ngày | Bộ lập lịch, Dịch vụ email | Gửi thiệp tới danh sách email của mọi gói đang hoạt động | 2 |
| UC20 | Tự tắt gói hết hạn | Bộ lập lịch | Tắt gói có ngày hết hạn trước hôm nay | 2 |
| UC21 | Đăng nhập bằng Google | Người dùng, Google | Đăng nhập hoặc tạo tài khoản bằng tài khoản Google | 2 |
| UC22 | Đặt lại mật khẩu | Người dùng, Admin, Dịch vụ email | Nhận link qua email để đặt mật khẩu mới | 2 |
## 3.2 UC01 – Đăng ký tài khoản
- **Tác nhân:** Khách
- **Tiền điều kiện:** chưa đăng nhập.
- **Hậu điều kiện:** có tài khoản vai trò User, đang hoạt động và đã đăng nhập.

**Luồng chính**
1. Khách bấm “Đăng ký” trên menu.
1. Hệ thống hiện form: họ tên, email, số điện thoại (không bắt buộc), mật khẩu, nhập lại mật khẩu.
1. Khách nhập và bấm “Đăng ký”.
1. Hệ thống kiểm tra dữ liệu.
1. Hệ thống tạo tài khoản vai trò User, đăng nhập luôn và quay về trang trước đó (mặc định trang chủ).

**Ngoại lệ**
- 4a. Email đã tồn tại: báo lỗi ngay dưới ô email.
- 4b. Mật khẩu dưới 8 ký tự, thiếu chữ hoặc số, hoặc nhập lại không khớp: báo lỗi, giữ các ô đã nhập.
## 3.3 UC02 – Đăng nhập / Đăng xuất
- **Tác nhân:** Người dùng, Admin
- **Tiền điều kiện:** đã có tài khoản.
- **Hậu điều kiện:** có phiên đăng nhập gắn vai trò User hoặc Admin.

**Luồng chính**
1. Tác nhân bấm “Đăng nhập”.
1. Hệ thống hiện form: email, mật khẩu, ô “Ghi nhớ đăng nhập”, nút “Đăng nhập bằng Google” (khi đã cấu hình) và link “Quên mật khẩu”.
1. Tác nhân nhập và bấm “Đăng nhập”.
1. Hệ thống xác thực.
1. Admin được chuyển tới trang quản trị. Người dùng quay về trang trước đó.
1. Khi bấm “Đăng xuất”, hệ thống huỷ phiên và về trang chủ.

**Ngoại lệ**
- 4a. Sai email hoặc mật khẩu: báo “Email hoặc mật khẩu không đúng”.
- 4b. Tài khoản bị Admin khoá: báo tài khoản đã bị khoá, liên hệ quản trị.
- 4c. Sai 5 lần liên tiếp: tạm khoá đăng nhập 5 phút.
## 3.4 UC05 – Cá nhân hoá thiệp
- **Tác nhân:** Người dùng
- **Tiền điều kiện:** đã đăng nhập. Mẫu thiệp đang hiển thị.
- **Hậu điều kiện:** có bản thiệp xem trước, sẵn sàng gửi.

**Luồng chính**
1. Người dùng bấm “Dùng mẫu này” ở trang chi tiết mẫu.
1. Hệ thống mở trang chỉnh sửa: ảnh mẫu, ô lời nhắn điền sẵn lời chúc mặc định.
1. Người dùng sửa lời nhắn (tối đa 1000 ký tự), có thể tải lên một ảnh và dán một link YouTube.
1. Khung xem trước đổi theo ngay khi gõ: ảnh mẫu, lời nhắn, ảnh đính kèm, video.
1. Người dùng bấm “Gửi” (sang UC06).

**Ngoại lệ**
- 1a. Chưa đăng nhập: chuyển sang UC02, đăng nhập xong quay lại mẫu đang chọn.
- 3a. Ảnh không phải JPG/PNG thật hoặc lớn hơn 2 MB: báo lỗi.
- 3b. Link không phải YouTube: báo lỗi.
- 5a. Kho ảnh (R2) không lưu được ảnh: giữ nguyên form, báo lỗi cạnh ô chọn ảnh, chưa gửi email nào; người dùng thử lại hoặc gửi không kèm ảnh.
## 3.5 UC06 – Gửi thiệp
- **Tác nhân:** Người dùng, Dịch vụ email
- **Tiền điều kiện:** đã có thiệp cá nhân hoá (UC05).
- **Hậu điều kiện:** lưu 1 thiệp (Card) và 1 giao dịch cho mỗi người nhận. Email đã được chuyển cho Gmail SMTP.

**Luồng chính**
1. Người dùng bấm “Gửi” ở link bên cạnh hoặc nút dưới thiệp.
1. Hệ thống mở cửa sổ gồm: To, Subject, nút Send.
1. Người dùng nhập email người nhận (tối đa 10 địa chỉ, cách nhau dấu phẩy) và tiêu đề.
1. Người dùng bấm “Send”.
1. Hệ thống lưu thiệp, dựng email HTML và gửi tới từng người nhận.
1. Hệ thống lưu giao dịch (người nhận, tiêu đề, thời gian, trạng thái) và báo số người đã nhận.

**Ngoại lệ**
- 3a. Có email sai định dạng hoặc vượt 10 địa chỉ: báo lỗi, không gửi.
- 5a. Lỗi với một người nhận: giao dịch đó lưu trạng thái Failed kèm lỗi, vẫn gửi tiếp người khác, cuối cùng báo số thành công và thất bại.
## 3.6 UC08 – Đăng ký gói Subscribe
- **Tác nhân:** Người dùng
- **Tiền điều kiện:** đã đăng nhập. Chưa có gói nào ở trạng thái Chờ duyệt hoặc Đang hoạt động.
- **Hậu điều kiện:** có 1 gói. Gói chờ thanh toán, hoạt động khi tiền vào (SePay) hoặc khi Admin duyệt.

**Luồng chính**
1. Người dùng bấm “Subscribe” trên menu.
1. Hệ thống hiện phí gói, thông tin chuyển khoản và form đăng ký.
1. Người dùng nhập danh sách email nhận, mỗi dòng một email, tối thiểu 10.
1. Người dùng chọn chế độ chọn mẫu: “Tự động theo dịp” hoặc “Theo danh sách mẫu tôi chọn” (ít nhất 1 mẫu).
1. Người dùng nhập lời nhắn chung (tối đa 500 ký tự) và giờ gửi mỗi ngày (05:00–22:00, mặc định 08:00).
1. Người dùng bấm “Đăng ký gói”.
1. Hệ thống kiểm tra, lưu gói và chuyển sang bước thanh toán tháng đầu (UC10).

**Ngoại lệ**
- 1a. Khách chưa đăng nhập: chuyển sang đăng nhập hoặc đăng ký, xong quay lại form gói.
- 1b. Đã có gói Chờ duyệt hoặc Đang hoạt động: chuyển sang trang “Gói của tôi” (UC09).
- 3a. Ít hơn 10 email hợp lệ, có email sai định dạng hoặc trùng: báo lỗi và chỉ rõ dòng lỗi.
- 4a. Chọn “Theo danh sách mẫu” mà chưa chọn mẫu nào: báo lỗi.
## 3.7 UC10 – Thanh toán tháng
- **Tác nhân:** Người dùng, SePay
- **Tiền điều kiện:** có gói Chờ duyệt hoặc Đang hoạt động. Chưa trả trước hết tháng sau.
- **Hậu điều kiện:** có 1 thanh toán cho tháng đầu tiên chưa trả.

**Luồng chính: chuyển khoản qua mã QR (SePay)**
1. Người dùng bấm “Thanh toán”.
1. Hệ thống tạo thanh toán Chờ duyệt kèm mã thanh toán mới (ví dụ EG7KQ2M9XA), rồi hiện mã QR có sẵn số tài khoản, số tiền và nội dung là mã đó.
1. Người dùng quét mã bằng app ngân hàng và chuyển tiền.
1. SePay thấy tiền vào và gọi webhook `/sepay/webhook` kèm khoá API.
1. Hệ thống tìm mã thanh toán trong nội dung chuyển khoản, kiểm tra đủ tiền, chuyển khoản đó sang Đã duyệt và bật gói (thuật toán 10.4).
1. Trang “Gói của tôi” hỏi lại máy chủ mỗi 5 giây và tự tải lại khi gói đã bật.

**Luồng thay thế: chưa cấu hình SePay**
- 1a. Người dùng chuyển khoản ngoài hệ thống, rồi nhập mã giao dịch ngân hàng.
- 1b. Hệ thống lưu thanh toán ở trạng thái Chờ duyệt, số tiền lấy theo phí cấu hình. Admin duyệt ở UC15.

**Ngoại lệ**
- Đang có khoản chuyển khoản chờ duyệt: không cho khai báo thêm.
- 5a. Chuyển thiếu tiền, sai nội dung, hoặc tiền vào tài khoản khác: khoản vẫn Chờ duyệt, hệ thống ghi log để Admin đối chiếu và duyệt tay ở UC15.
- 5b. SePay báo cùng một giao dịch nhiều lần: chỉ ghi một lần.
- 5c. Tiền tới sau khi Admin đã từ chối khoản đó, hoặc tới trễ sang tháng sau: tiền vẫn được ghi cho tháng đầu tiên chưa trả.
## 3.8 UC12 – Quản lý mẫu thiệp
- **Tác nhân:** Admin
- **Tiền điều kiện:** đã đăng nhập vai trò Admin. Đã có ít nhất 1 danh mục.
- **Hậu điều kiện:** mẫu được thêm, sửa, ẩn/hiện hoặc xóa. Trang công khai chỉ hiện mẫu đang hoạt động.

**Luồng chính**
1. Admin mở “Mẫu thiệp”.
1. Hệ thống hiện danh sách có ảnh nhỏ, lọc theo danh mục và tìm theo tiêu đề.
1. Thêm: Admin nhập tiêu đề, chọn danh mục, tải ảnh (JPG/PNG, tối đa 2 MB), nhập lời chúc mặc định, bấm “Lưu”.
1. Sửa: Admin đổi thông tin (ảnh có thể giữ nguyên), bấm “Lưu”.
1. Ẩn/hiện: Admin đổi trạng thái của mẫu.
1. Xóa: Admin bấm “Xóa” và xác nhận.

**Ngoại lệ**
- 3a. Thiếu tiêu đề, danh mục hoặc ảnh; ảnh sai định dạng hoặc quá 2 MB: báo lỗi tại ô tương ứng.
- 3b. Kho ảnh (R2) không lưu được ảnh: giữ nguyên form, báo lỗi tại ô ảnh, mẫu chưa bị thay đổi.
- 6a. Mẫu đã được dùng trong thiệp hoặc gói Subscribe: không cho xóa, gợi ý ẩn mẫu.
## 3.9 UC15 – Duyệt thanh toán
- **Tác nhân:** Admin
- **Tiền điều kiện:** đã đăng nhập vai trò Admin. Có chuyển khoản Chờ duyệt (chưa cấu hình SePay, hoặc SePay không khớp được khoản tiền).
- **Hậu điều kiện:** khoản đó Đã duyệt hoặc Từ chối. Nếu Đã duyệt và kỳ chưa qua, gói hoạt động tới hết kỳ.

**Luồng chính**
1. Admin mở “Thanh toán”.
1. Hệ thống liệt kê: người dùng, kỳ tháng, số tiền, mã chuyển khoản, ngày khai báo.
1. Admin đối chiếu với sao kê ngân hàng (ngoài hệ thống).
1. Admin bấm “Duyệt”.
1. Hệ thống ghi trạng thái, người duyệt, thời gian duyệt và kích hoạt gói (UC16).

**Ngoại lệ**
- 4a. Admin bấm “Từ chối” và nhập lý do: gói giữ nguyên trạng thái. Người dùng thấy lý do ở “Gói của tôi” và khai báo lại.
- 4b. Kỳ đã qua: khoản được duyệt nhưng gói không bật.
- 4c. Chủ gói đang bị khoá hoặc đã có gói khác đang mở: không cho duyệt, báo lý do.
## 3.10 UC19 – Gửi thiệp hằng ngày
- **Tác nhân:** Bộ lập lịch, Dịch vụ email
- **Kích hoạt:** bộ lập lịch kiểm tra mỗi 15 phút.
- **Tiền điều kiện:** ứng dụng đang chạy.
- **Hậu điều kiện:** mỗi gói đến giờ được gửi không quá 1 lần trong ngày. Mỗi email nhận có 1 giao dịch nguồn “Subscription”.

**Luồng chính**
1. Bộ lập lịch lấy các gói Đang hoạt động, chưa hết hạn, đã tới giờ gửi và chưa gửi hôm nay.
1. Hệ thống chọn một mẫu cho từng gói (thuật toán ở mục 10.2).
1. Hệ thống ghi ngày gửi của gói, rồi tạo thiệp từ mẫu và lời nhắn chung.
1. Hệ thống gửi email tới từng email nhận và lưu giao dịch.

**Ngoại lệ**
- 1a. Gói đã qua ngày hết hạn: không gửi, UC20 tắt gói.
- 4a. Gửi lỗi tới một email: giao dịch đó lưu Failed kèm lỗi, tiếp tục các email khác.
- 4b. Ứng dụng tắt giữa chừng: hôm đó gói không gửi lại, để không ai nhận hai thiệp.
## 3.11 UC21 – Đăng nhập bằng Google
- **Tác nhân:** Người dùng, Google
- **Tiền điều kiện:** ứng dụng đã có khoá Google.
- **Hậu điều kiện:** đã đăng nhập. Lần đầu thì có thêm tài khoản vai trò User.

**Luồng chính**
1. Người dùng bấm “Đăng nhập bằng Google”.
1. Google xác nhận danh tính và trả về họ tên, email.
1. Hệ thống tìm tài khoản theo Google hoặc theo email. Không có thì tạo mới.
1. Hệ thống đăng nhập và quay về trang trước đó.

**Ngoại lệ**
- 2a. Người dùng huỷ trên trang Google: quay lại trang đăng nhập.
- 3a. Email đã có tài khoản nhưng chưa từng xác nhận: hệ thống gỡ mật khẩu cũ khi liên kết, phòng trường hợp người khác đã đăng ký bằng email này.
- 4a. Tài khoản bị Admin khoá: không cho vào.
## 3.12 UC22 – Đặt lại mật khẩu
- **Tác nhân:** Người dùng, Admin, Dịch vụ email
- **Tiền điều kiện:** đã có tài khoản.
- **Hậu điều kiện:** mật khẩu mới có hiệu lực.

**Luồng chính**
1. Người dùng bấm “Quên mật khẩu” và nhập email.
1. Hệ thống gửi email chứa link đặt lại mật khẩu.
1. Người dùng mở link, nhập mật khẩu mới hai lần.
1. Hệ thống đổi mật khẩu.

**Ngoại lệ**
- 2a. Email không có tài khoản: hiện cùng một thông báo, để người lạ không dò được ai đã đăng ký.
- 4a. Link hết hạn hoặc đã dùng: báo lỗi, yêu cầu lấy link mới.
# 4. Yêu cầu chức năng
Có 31 yêu cầu chức năng, mỗi yêu cầu gắn với use case để test lại. “Bắt buộc” là phải có khi nộp, “Nên có” là phần bổ sung.
| Mã | Phân hệ | Yêu cầu | UC | Ưu tiên |
| FR-01 | Công khai | Trang chủ có header (logo, menu), banner, mẫu nổi bật theo từng danh mục, footer (liên hệ, liên kết) | UC03 | Bắt buộc |
| FR-02 | Công khai | Menu gồm HOME, các danh mục dịp (lấy từ CSDL), SUBSCRIBE, FEEDBACK, LOGIN, Register; khi đã đăng nhập hiện tên và Đăng xuất | – | Bắt buộc |
| FR-03 | Công khai | Danh sách mẫu theo danh mục, 12 mẫu mỗi trang, tìm theo tiêu đề, chỉ hiện mẫu đang hoạt động | UC03 | Bắt buộc |
| FR-04 | Công khai | Trang chi tiết mẫu: ảnh lớn, lời chúc mặc định, nút “Dùng mẫu này” | UC04 | Bắt buộc |
| FR-05 | Tài khoản | Đăng ký bằng email duy nhất, mật khẩu tối thiểu 8 ký tự gồm chữ và số | UC01 | Bắt buộc |
| FR-06 | Tài khoản | Đăng nhập bằng email và mật khẩu, ghi nhớ đăng nhập, khoá tạm 5 phút sau 5 lần sai, phân quyền Admin / User | UC02 | Bắt buộc |
| FR-07 | Gửi thiệp | Cá nhân hoá: lời nhắn tối đa 1000 ký tự, 1 ảnh JPG/PNG tối đa 2 MB, 1 link YouTube, xem trước trước khi gửi | UC05 | Bắt buộc |
| FR-08 | Gửi thiệp | Nút Gửi ở link bên cạnh và dưới thiệp, mở cửa sổ gồm To, Subject, Send | UC06 | Bắt buộc |
| FR-09 | Gửi thiệp | Gửi email HTML tới tối đa 10 người nhận mỗi lần; lưu thiệp và 1 giao dịch cho mỗi người nhận | UC06 | Bắt buộc |
| FR-10 | Gửi thiệp | Email thiệp hiển thị ảnh mẫu, lời nhắn, ảnh đính kèm; video hiện dạng ảnh thu nhỏ bấm vào mở YouTube | UC06, UC19 | Bắt buộc |
| FR-11 | Phản hồi | Form phản hồi: họ tên, email, nội dung tối đa 2000 ký tự; điền sẵn họ tên và email nếu đã đăng nhập | UC07 | Bắt buộc |
| FR-12 | Subscribe | Đăng ký gói: tối thiểu 10 email hợp lệ, không trùng; chọn 1 trong 2 chế độ chọn mẫu; lời nhắn chung; giờ gửi | UC08 | Bắt buộc |
| FR-13 | Subscribe | Mỗi người dùng có tối đa 1 gói ở trạng thái Chờ duyệt hoặc Đang hoạt động | UC08 | Bắt buộc |
| FR-14 | Subscribe | Khai báo chuyển khoản theo tháng: nhập mã giao dịch, kỳ và số tiền do hệ thống tính | UC10 | Bắt buộc |
| FR-15 | Subscribe | Trang “Gói của tôi”: trạng thái, ngày hết hạn, danh sách email, mẫu đã chọn, lịch sử thanh toán, lý do bị từ chối | UC09 | Bắt buộc |
| FR-16 | Subscribe | Tự gửi thiệp tối đa 1 lần mỗi gói mỗi ngày, theo giờ đã chọn | UC19 | Bắt buộc |
| FR-17 | Subscribe | Tự tắt gói khi ngày hết hạn đã qua | UC20 | Bắt buộc |
| FR-18 | Admin | Trang tổng quan: số người dùng, thiệp gửi hôm nay, thanh toán chờ duyệt, phản hồi chưa đọc | – | Nên có |
| FR-19 | Admin | Thêm, sửa, ẩn danh mục: tên, mô tả, ngày dịp (ngày/tháng, có thể trống), thứ tự hiển thị | UC11 | Bắt buộc |
| FR-20 | Admin | Thêm, sửa, ẩn, xóa mẫu thiệp; không cho xóa mẫu đã được dùng | UC12 | Bắt buộc |
| FR-21 | Admin | Xem phản hồi, lọc chưa đọc, đánh dấu đã đọc | UC13 | Bắt buộc |
| FR-22 | Admin | Xem giao dịch: thời gian, người gửi, người nhận, mẫu, nguồn, trạng thái; lọc theo ngày, trạng thái, nguồn; tìm theo email | UC14 | Bắt buộc |
| FR-23 | Admin | Duyệt hoặc từ chối thanh toán, ghi người duyệt, thời gian và lý do | UC15 | Bắt buộc |
| FR-24 | Admin | Bật hoặc tắt gói thủ công, kèm lý do; gói bật thủ công chạy tới hết tháng | UC16 | Bắt buộc |
| FR-25 | Admin | Danh sách người dùng, tìm kiếm, khoá hoặc mở khoá; tài khoản bị khoá không đăng nhập được và gói của họ bị tắt | UC17 | Bắt buộc |
| FR-26 | Admin | Báo cáo theo khoảng ngày: số thiệp gửi mỗi ngày (thành công, lỗi, nguồn), theo danh mục, tổng tiền đã duyệt; xuất CSV | UC18 | Bắt buộc |
| FR-27 | Chung | Kiểm tra dữ liệu ở trình duyệt (jQuery Validation) và máy chủ (DataAnnotations) cho mọi form, báo lỗi ngay cạnh ô nhập | – | Bắt buộc |
| FR-28 | Tài khoản | Đăng nhập hoặc tạo tài khoản bằng Google | UC21 | Nên có |
| FR-29 | Tài khoản | Đặt lại mật khẩu bằng link gửi qua email | UC22 | Nên có |
| FR-31 | Chung | Lưu ảnh trên Cloudflare R2; chưa cấu hình thì lưu trên ổ đĩa máy chủ | UC05, UC12 | Nên có |
| FR-32 | Subscribe | Chuyển khoản qua mã QR có mã thanh toán riêng; SePay báo tiền vào thì tự duyệt và bật gói, không cần Admin | UC10 | Nên có |
# 5. Yêu cầu phi chức năng
Mỗi yêu cầu có tiêu chí đo được để đưa vào checklist test tuần 4.
| Mã | Nhóm | Yêu cầu |
| NFR-01 | Hiệu năng | Trang công khai tải dưới 2 giây với 100 mẫu thiệp trên máy chạy demo; danh sách dài đều phân trang |
| NFR-02 | Hiệu năng | Gửi 1 thiệp tới 10 người nhận xong trong 15 giây; bộ lập lịch xử lý được 50 gói × 10 email trong một lượt |
| NFR-03 | Bảo mật | Mật khẩu được băm bằng ASP.NET Core Identity, không lưu mật khẩu thô |
| NFR-04 | Bảo mật | Khu vực /Admin chỉ cho vai trò Admin; mọi form POST có mã chống giả mạo; nội dung người dùng nhập được mã hoá khi hiển thị (chống XSS) |
| NFR-05 | Bảo mật | Khoá của Google, SePay, R2 và Gmail nằm trong User Secrets, không nằm trong mã nguồn |
| NFR-06 | Bảo mật | File tải lên: chỉ JPG/PNG, kiểm tra cả đuôi file và nội dung file, tối đa 2 MB, đổi tên ngẫu nhiên trước khi lưu |
| NFR-07 | Dễ dùng | Giao diện co giãn từ 360 px đến 1920 px; từ trang chủ tới khi gửi xong một thiệp không quá 5 bước; báo lỗi bằng tiếng Việt cạnh ô nhập |
| NFR-08 | Tương thích | Chạy đúng trên Chrome, Edge, Firefox bản mới nhất |
| NFR-09 | Tin cậy | Lỗi gửi một email không ảnh hưởng các email khác; mọi lần gửi đều có bản ghi giao dịch; lỗi hệ thống được ghi log ra file |
| NFR-10 | Dữ liệu | Thời gian lưu theo UTC, hiển thị theo giờ Việt Nam (UTC+7); tiền lưu kiểu decimal, đơn vị VNĐ |
| NFR-11 | Bảo trì | Kiến trúc MVC và lớp Service; mọi khối code có comment; đặt tên theo chuẩn C# |
| NFR-12 | Triển khai | Chạy trên Windows 10/11 với .NET 10 SDK và SQL Server 2019 trở lên; CSDL tự tạo khi chạy lần đầu, hoặc tạo bằng script SQL nộp kèm |
| NFR-13 | Bảo mật | Webhook SePay phải có đúng khoá API; hệ thống không nhận và không lưu thông tin thẻ hay mật khẩu ngân hàng |
# 6. Luồng dữ liệu (DFD)
DFD vẽ theo ký hiệu Yourdon/DeMarco: tác nhân ngoài là hình chữ nhật, tiến trình là hình chữ nhật bo góc, kho dữ liệu là hai đường kẻ ngang có mã D1…D9, luồng dữ liệu là mũi tên có nhãn.
## 6.1 Thành phần
| Loại | Mã và tên |
| Tác nhân ngoài | E1 Khách · E2 Người dùng · E3 Admin · E4 Dịch vụ email (Gmail SMTP) · E5 Người nhận thiệp · E6 Google · E7 SePay |
| Tiến trình | 1.0 Quản lý tài khoản · 2.0 Quản lý và hiển thị mẫu · 3.0 Cá nhân hoá và gửi thiệp · 4.0 Gói Subscribe và thanh toán · 5.0 Gửi thiệp hằng ngày · 6.0 Xử lý phản hồi · 7.0 Giao dịch và báo cáo |
| Kho dữ liệu | D1 Người dùng · D2 Danh mục · D3 Mẫu thiệp · D4 Thiệp · D5 Giao dịch gửi · D6 Gói Subscribe (kèm email nhận, mẫu đã chọn) · D7 Thanh toán · D8 Phản hồi · D9 Kho ảnh (R2 hoặc ổ đĩa) |
Ở sơ đồ mức 1, mỗi tiến trình nằm trên một hàng để các đường không cắt nhau, nên một tác nhân hoặc kho có thể xuất hiện nhiều lần. Mũi tên từ kho vào tiến trình là đọc, từ tiến trình vào kho là ghi. Khi vẽ lại kiểu truyền thống, đặt D3 và D5 ở giữa vì nhiều tiến trình dùng chung.

Tiến trình 5.0 không có tác nhân người kích hoạt: bộ lập lịch gọi nó mỗi 15 phút.
## 6.2 Mức 0 – Sơ đồ ngữ cảnh
![DFD mức 0: một tiến trình, 7 tác nhân ngoài](vi-dfd0)
| Từ | Tới | Luồng dữ liệu |
| Khách | Hệ thống | Thông tin đăng ký; yêu cầu xem thiệp; phản hồi |
| Hệ thống | Khách | Danh mục và mẫu thiệp |
| Người dùng | Hệ thống | Thông tin đăng nhập; nội dung thiệp và email người nhận; thông tin gói; khai báo thanh toán; phản hồi |
| Hệ thống | Người dùng | Thiệp xem trước; kết quả gửi; trạng thái gói và thanh toán |
| Admin | Hệ thống | Danh mục, mẫu thiệp; quyết định duyệt; khoá người dùng, bật/tắt gói |
| Hệ thống | Admin | Phản hồi; danh sách giao dịch; báo cáo theo ngày |
| Google | Hệ thống, hai chiều | Yêu cầu đăng nhập; hồ sơ đã xác thực |
| SePay | Hệ thống | Giao dịch tiền vào tài khoản (số tiền, nội dung chuyển khoản) |
| Dịch vụ email | Hệ thống, hai chiều | Email thiệp, email đặt lại mật khẩu; kết quả gửi |
| Dịch vụ email | Người nhận | Email thiệp |
## 6.3 Mức 1
![DFD mức 1: 7 tiến trình, 9 kho dữ liệu](vi-dfd1)
# 7. ERD
Mô hình có 10 thực thể nghiệp vụ, vẽ theo ký hiệu Crow’s Foot. Người dùng và Vai trò dùng bảng có sẵn của ASP.NET Core Identity. ERD là mô hình logic, chỉ gồm thực thể, thuộc tính chính và quan hệ. Toàn bộ cột, kiểu dữ liệu và ràng buộc nằm ở mục 8.
## 7.1 Sơ đồ
![ERD: 10 thực thể, ký hiệu Crow’s Foot](vi-erd)
## 7.2 Thực thể và thuộc tính chính
| Thực thể | Bảng | Thuộc tính chính |
| Người dùng | AspNetUsers | Id (PK), FullName, Email, PhoneNumber, IsActive, CreatedAt |
| Vai trò | AspNetRoles | Id (PK), Name (Admin, User) |
| Danh mục | Categories | CategoryId (PK), Name, Slug, EventDay, EventMonth, DisplayOrder, IsActive |
| Mẫu thiệp | Templates | TemplateId (PK), CategoryId (FK), Title, ImagePath, DefaultMessage, IsActive, CreatedById (FK) |
| Thiệp | Cards | CardId (PK), TemplateId (FK), SenderId (FK), SubscriptionId (FK, null), Message, PhotoPath, YoutubeUrl |
| Giao dịch gửi | CardTransactions | TransactionId (PK), CardId (FK), RecipientEmail, Subject, SentAt, Status |
| Gói Subscribe | Subscriptions | SubscriptionId (PK), UserId (FK), Mode, Message, SendTime, Status, StartDate, EndDate, LastSentDate |
| Email nhận | SubscriptionRecipients | RecipientId (PK), SubscriptionId (FK), Email |
| Thanh toán | Payments | PaymentId (PK), SubscriptionId (FK), PeriodStart, PeriodEnd, Amount, Provider, Status, ReviewedById (FK) |
| Phản hồi | Feedbacks | FeedbackId (PK), UserId (FK, null), FullName, Email, Content, IsRead |

Hai bảng nối không phải thực thể riêng: AspNetUserRoles (Người dùng – Vai trò) và SubscriptionTemplates (Gói – Mẫu thiệp).
## 7.3 Quan hệ
| Thực thể A | Bản số | Thực thể B | Khoá ngoại / bảng nối | Ý nghĩa |
| Người dùng | N – N | Vai trò | AspNetUserRoles | Mỗi tài khoản có vai trò Admin hoặc User |
| Danh mục | 1 – N | Mẫu thiệp | Templates.CategoryId | Mỗi mẫu thuộc đúng 1 danh mục |
| Mẫu thiệp | 1 – N | Thiệp | Cards.TemplateId | Mỗi thiệp được tạo từ 1 mẫu |
| Người dùng | 1 – N | Thiệp | Cards.SenderId | Người gửi thiệp |
| Thiệp | 1 – N | Giao dịch gửi | CardTransactions.CardId | Mỗi người nhận là 1 giao dịch |
| Người dùng | 1 – N | Gói Subscribe | Subscriptions.UserId | Tối đa 1 gói đang mở tại một thời điểm |
| Gói Subscribe | 1 – N (tối thiểu 10) | Email nhận | SubscriptionRecipients. SubscriptionId | Danh sách nhận thiệp hằng ngày |
| Gói Subscribe | N – N | Mẫu thiệp | SubscriptionTemplates | Mẫu đã chọn, chỉ dùng ở chế độ Danh sách |
| Gói Subscribe | 1 – N | Thanh toán | Payments.SubscriptionId | Mỗi tháng một khoản |
| Gói Subscribe | 0..1 – N | Thiệp | Cards.SubscriptionId | Null là thiệp gửi thủ công |
| Người dùng (Admin) | 0..1 – N | Thanh toán | Payments.ReviewedById | Người duyệt; null khi SePay tự duyệt |
| Người dùng | 0..1 – N | Phản hồi | Feedbacks.UserId | Null khi Khách gửi |
| Người dùng (Admin) | 0..1 – N | Mẫu thiệp | Templates.CreatedById | Null với mẫu có sẵn |
# 8. Thiết kế cơ sở dữ liệu
CSDL tên EGreetingsDb trên SQL Server, tạo bằng EF Core Code First. Quy ước: khoá chính là int tự tăng (trừ bảng Identity); thời gian là datetime2 lưu UTC; trạng thái lưu varchar kèm ràng buộc CHECK; xóa mặc định là Restrict, chỉ hai bảng con của gói dùng Cascade.
## 8.1 Sơ đồ CSDL (DB diagram)
Khác với ERD ở mục 7, đây là mô hình vật lý: tên bảng và cột đúng như trong SQL Server, kèm kiểu dữ liệu, khoá chính, khoá ngoại. Dấu ? sau kiểu dữ liệu nghĩa là cho phép null.
![Sơ đồ CSDL: 13 bảng, 16 khoá ngoại](vi-db)
## 8.2 AspNetUsers (Người dùng)
Bảng của Identity, mở rộng qua lớp `AppUser`. Chỉ liệt kê cột nghiệp vụ dùng tới; các cột chuẩn khác (UserName, LockoutEnd, AccessFailedCount…) giữ nguyên.
[[db:AspNetUsers]]
AspNetRoles có sẵn 2 dòng: Admin, User. AspNetUserRoles (UserId, RoleId) là bảng nối. AspNetUserLogins lưu liên kết với tài khoản Google.
## 8.3 Categories (Danh mục)
[[db:Categories]]
## 8.4 Templates (Mẫu thiệp)
[[db:Templates]]
Chỉ mục: (CategoryId, IsActive).
## 8.5 Cards (Thiệp)
[[db:Cards]]
## 8.6 CardTransactions (Giao dịch gửi)
[[db:CardTransactions]]
Chỉ mục: SentAt, dùng cho báo cáo theo ngày.
## 8.7 Subscriptions (Gói Subscribe)
[[db:Subscriptions]]
Chỉ mục duy nhất có lọc trên UserId với Status là Pending hoặc Active, đảm bảo FR-13.
## 8.8 SubscriptionRecipients (Email nhận)
[[db:SubscriptionRecipients]]
Cặp (SubscriptionId, Email) là duy nhất. Quy tắc tối thiểu 10 email được kiểm tra trong ứng dụng khi lưu gói.
## 8.9 SubscriptionTemplates (Mẫu của gói)
[[db:SubscriptionTemplates]]
## 8.10 Payments (Thanh toán)
[[db:Payments]]
Bốn chỉ mục duy nhất có lọc: (SubscriptionId, PeriodStart) với các khoản chưa bị từ chối, để mỗi tháng chỉ có 1 khoản còn hiệu lực; SepayId, để một lần trả tiền không bị ghi hai lần; PayCode, để hai khoản không dùng chung mã thanh toán.
## 8.11 Feedbacks (Phản hồi)
[[db:Feedbacks]]
## 8.12 Dữ liệu khởi tạo
- 1 tài khoản Admin. Mật khẩu đặt qua User Secrets hoặc được sinh ngẫu nhiên ở lần chạy đầu, không ghi trong code.
- 6 danh mục: Sinh nhật, Đám cưới, Năm mới (1/1), Giáng sinh (25/12), Ngày Phụ nữ Việt Nam (20/10), Ngày Nhà giáo Việt Nam (20/11).
- 24 mẫu thiệp, mỗi danh mục 4 mẫu.
## 8.13 Đặc tả DBML để vẽ lại
Dán đoạn dưới, hoặc file `docs/srs/EGreetingsDb.dbml`, vào dbdiagram.io để có sơ đồ kéo thả được và xuất PNG, PDF hoặc script SQL Server.
[[dbml]]
# 9. Thiết kế màn hình
Có 22 màn hình: 12 cho phần công khai và Người dùng, 9 cho Admin, 1 mẫu email. Ảnh ở mục 9.3 chụp từ ứng dụng thật ngày 03/12/2026; riêng SC09, SC10, SC16 và SC19 chụp lại ngày 15/12/2026, dùng số tài khoản ngân hàng giả. Nút Google ở màn hình Đăng nhập và Đăng ký chỉ hiện khi đã có khoá Google, nên không có trong ảnh.
## 9.1 Danh sách màn hình
| Mã | Màn hình | Ai dùng | Đường dẫn | Thành phần chính | UC |
| SC01 | Trang chủ | Mọi người | / | Header, banner, mỗi danh mục 4 mẫu, footer | UC03 |
| SC02 | Thiệp theo dịp | Mọi người | /Category/{slug} | Ô tìm, lưới 12 mẫu, phân trang | UC03 |
| SC03 | Chi tiết mẫu | Mọi người | /Template/{id} | Ảnh lớn, lời chúc, “Dùng mẫu này”, mẫu cùng danh mục | UC04 |
| SC04 | Đăng ký | Khách | /Account/Register | Họ tên, email, điện thoại, mật khẩu | UC01 |
| SC05 | Đăng nhập | Khách | /Account/Login | Email, mật khẩu, ghi nhớ, nút Google, quên mật khẩu | UC02, UC21 |
| SC06 | Cá nhân hoá thiệp | Người dùng | /Card/Personalize/{id} | Xem trước, lời nhắn, ảnh, YouTube, hai chỗ bấm Gửi | UC05 |
| SC07 | Cửa sổ gửi | Người dùng | trên SC06 | To, Subject, Send, Huỷ | UC06 |
| SC08 | Phản hồi | Mọi người | /Feedback | Họ tên, email, nội dung | UC07 |
| SC09 | Đăng ký gói | Người dùng | /Subscribe | Phí gói, ô email có đếm, chế độ chọn mẫu, giờ gửi, thông tin thanh toán | UC08, UC10 |
| SC10 | Gói của tôi | Người dùng | /Subscribe/My | Trạng thái, hạn gói, email, mẫu, lịch sử thanh toán | UC09, UC10 |
| SC11 | Admin – Tổng quan | Admin | /Admin | 4 số liệu, thanh toán chờ duyệt mới nhất | – |
| SC12 | Admin – Danh mục | Admin | /Admin/Categories | Bảng danh mục, form thêm và sửa | UC11 |
| SC13 | Admin – Mẫu thiệp | Admin | /Admin/Templates | Lọc, tìm, bảng có ảnh nhỏ, Thêm / Sửa / Ẩn / Xóa | UC12 |
| SC14 | Admin – Phản hồi | Admin | /Admin/Feedbacks | Bảng phản hồi, lọc chưa đọc | UC13 |
| SC15 | Admin – Giao dịch | Admin | /Admin/Transactions | Lọc ngày, trạng thái, nguồn; tìm email | UC14 |
| SC16 | Admin – Thanh toán | Admin | /Admin/Payments | Chờ duyệt / Đã xử lý, Duyệt / Từ chối | UC15 |
| SC17 | Admin – Gói Subscribe | Admin | /Admin/Subscriptions | Bảng gói, xem email nhận, bật/tắt kèm lý do | UC16 |
| SC18 | Admin – Người dùng | Admin | /Admin/Users | Bảng người dùng, tìm, khoá/mở khoá | UC17 |
| SC19 | Admin – Báo cáo | Admin | /Admin/Reports | Khoảng ngày, theo ngày, theo danh mục, tổng tiền, CSV | UC18 |
| SC20 | Email thiệp | Người nhận | (email HTML) | Ảnh mẫu, lời nhắn, ảnh đính kèm, ảnh YouTube | UC06, UC19 |
| SC21 | Quên mật khẩu | Khách | /Account/ForgotPassword | Email | UC22 |
| SC22 | Đặt mật khẩu mới | Khách | /Account/ResetPassword | Mật khẩu mới, nhập lại | UC22 |
## 9.2 Chuẩn giao diện (GUI standards)
- **Màu:** màu chính hồng đậm #C2185B (nút chính, liên kết), màu nhấn vàng #FFC107, nền #FFF8F5, chữ #212529. Màu thành công, cảnh báo, lỗi theo Bootstrap 5.
- **Phông chữ:** Be Vietnam Pro. Thân 16 px, H1 32 px, H2 24 px, H3 20 px.
- **Bố cục công khai:** nội dung rộng tối đa 1140 px, header cố định trên cùng, footer 3 cột.
- **Bố cục Admin:** menu bên trái 240 px, thanh trên có tên Admin và Đăng xuất.
- **Thẻ mẫu thiệp:** ảnh tỉ lệ 3:4, tiêu đề 1 dòng, bo góc 8 px.
- **Nút:** mỗi màn hình chỉ một nút chính; nút phụ dạng viền; nút Xóa màu đỏ và luôn hỏi xác nhận.
- **Form:** nhãn đặt trên ô, ô bắt buộc có dấu * đỏ, lỗi màu đỏ ngay dưới ô.
- **Thông báo:** hiện ở góc trên bên phải sau mỗi thao tác.
- **Bảng Admin:** 20 dòng mỗi trang, ô tìm kiếm trên bảng, cột thao tác ở cuối bên phải.
- **Định dạng:** ngày giờ dd/MM/yyyy HH:mm; tiền dạng 50.000 đ.
## 9.3 Ảnh màn hình
![SC01 Trang chủ](SC01)
![SC06 Cá nhân hoá thiệp](SC06)
![SC07 Cửa sổ gửi To / Subject / Send](SC07)
![SC13 Admin – Mẫu thiệp](SC13)
![SC16 Admin – Thanh toán](SC16)
![SC19 Admin – Báo cáo](SC19)
[[pair:SC02|SC02 Thiệp theo dịp|SC03|SC03 Chi tiết mẫu]]
[[pair:SC04|SC04 Đăng ký|SC05|SC05 Đăng nhập]]
[[pair:SC08|SC08 Phản hồi|SC10|SC10 Gói của tôi]]
[[pair:SC11|SC11 Admin – Tổng quan|SC12|SC12 Admin – Danh mục]]
[[pair:SC14|SC14 Admin – Phản hồi|SC15|SC15 Admin – Giao dịch]]
[[pair:SC17|SC17 Admin – Gói Subscribe|SC18|SC18 Admin – Người dùng]]
[[pair:SC09|SC09 Đăng ký gói|SC20|SC20 Email thiệp]]
# 10. Thuật toán
Năm đoạn xử lý quan trọng nhất, kèm file chứa code. Đường dẫn tính từ `src/EGreetings.Web`.
## 10.1 Gửi thiệp hằng ngày
File `Services/DailyCards.cs`, lớp `DailyCardRunner`. Chạy mỗi 15 phút.
1. Tắt các gói có ngày hết hạn trước hôm nay.
1. Lấy các gói Đang hoạt động, giờ gửi đã tới, ngày gửi gần nhất trước hôm nay.
1. Với mỗi gói: chọn mẫu (10.2). Không có mẫu nào thì bỏ qua gói.
1. Ghi ngày gửi gần nhất = hôm nay bằng một lệnh có điều kiện “chưa gửi hôm nay”. Lệnh không đổi dòng nào nghĩa là lượt khác đã nhận gói này, nên bỏ qua.
1. Tạo thiệp và gửi tới từng email. Một gói lỗi không chặn gói sau.

Ghi ngày trước khi gửi giúp không ai nhận hai thiệp trong ngày, kể cả khi ứng dụng khởi động lại giữa chừng.
## 10.2 Chọn mẫu cho gói
File `Services/DailyCards.cs` và `Domain/OccasionPicker.cs`.
1. Chế độ Danh sách: lấy mẫu kế tiếp trong danh sách đã chọn, bỏ qua mẫu Admin đã ẩn, hết thì quay lại đầu.
1. Chế độ Tự động, hoặc danh sách không còn mẫu nào hiện: lấy ngẫu nhiên một mẫu thuộc danh mục có dịp trong 7 ngày tới.
1. Không có dịp nào gần: lấy ngẫu nhiên trong mọi mẫu đang hiện.

Dịp đã qua trong năm nay được tính sang năm sau, nên từ 25/12 đã chọn được thiệp Năm mới. Ngày 29/2 ở năm thường được lùi về 28/2.
## 10.3 Tìm kỳ phí cần trả
File `Domain/BillingPeriod.cs`.
1. Bắt đầu từ tháng hiện tại.
1. Nếu tháng đó chưa có thanh toán được duyệt thì trả về tháng đó.
1. Nếu đã trả, xét tháng kế tiếp. Đã trả trước 1 tháng thì không cho trả thêm.
## 10.4 Khớp chuyển khoản SePay
File `Services/PaymentService.cs`, hàm `RecordSepayAsync`. SePay có thể báo một giao dịch nhiều lần, có khi cùng lúc.
1. Không phải tiền vào, hoặc vào tài khoản khác tài khoản của gói: bỏ qua.
1. Mã giao dịch SePay đã có trong CSDL: dừng.
1. Tìm mọi chuỗi dạng `EG` + 8 chữ hoặc số trong nội dung (không phân biệt hoa thường, vì ngân hàng hay chèn thêm chữ và đổi chữ hoa). Không có khoản nào mang mã đó: ghi log, dừng.
1. Khoản đã duyệt: dừng. Số tiền nhỏ hơn phí: để nguyên Chờ duyệt, ghi log.
1. Mở giao dịch CSDL, tìm tháng đầu tiên chưa trả. Chuyển khoản đó sang Đã duyệt cho tháng này, chỉ khi nó chưa được duyệt, nên lần báo trùng cùng lúc chỉ có một lần thắng. Bật gói.
1. Luôn trả `{"success": true}` cho SePay sau khi đọc được dữ liệu, để SePay không gửi lại giao dịch không liên quan.
## 10.5 Tách danh sách email
File `Domain/EmailList.cs`.
1. Tách theo xuống dòng, dấu phẩy và dấu chấm phẩy, bỏ khoảng trắng và dòng trống.
1. Từng địa chỉ phải đúng dạng `ten@mien.duoi`, không kèm tên hiển thị.
1. Trả về danh sách hợp lệ không trùng và danh sách dòng sai để báo đúng chỗ.
# 11. Kế hoạch và phân công
Dự án kéo dài từ 26/11 đến 17/12/2026, gồm 4 mốc: nộp tài liệu (29/11), demo phần 1 (03/12), demo toàn bộ (10/12), nộp bài (17/12).
## 11.1 Task sheet
Trạng thái tính đến 15/12/2026: 26/35 việc đã xong. Toàn bộ chức năng đã code xong và đã demo ngày 10/12. Ngày 15/12 nhóm bỏ trả thẻ qua Stripe, chỉ thu phí bằng chuyển khoản qua SePay. Kho Git trên GitHub tạo ngày 15/12, trễ so với hạn 29/11. Các việc quá hạn: lập bug list (10/12), hoàn tất kiểm thử (13/12), gửi email STATUS lần 2 (14/12). Phần còn lại là tài liệu hướng dẫn, project report và đóng gói để nộp ngày 17/12.
| # | Tuần | Công việc | Người làm | Bắt đầu | Hạn | Trạng thái |
[[tasks]]
## 11.2 Các phần của báo cáo eProject
Báo cáo đầy đủ là file `E-Greetings_ProjectReport_VI.docx`, gồm cả các phần dưới đây.
| Phần bắt buộc | Ở đâu |
| Certificate of Completion | Project Report |
| Table of Contents | Đầu tài liệu |
| Problem Definition | Mục 1.1 |
| Customer Requirement Specification | Mục 1–5 |
| Project Plan, Task Sheet | Mục 11 |
| E-R Diagrams | Mục 7 và 8 |
| Algorithms | Mục 10 |
| GUI Standards, Interface Design | Mục 9 |
| Project Review and Monitoring Report | Project Report |
| Unit Testing Check List | Mục 12 |
| Final Check List | Project Report |
# 12. Kiểm thử
Có 100 test tự động (xUnit), chạy trên SQL Server thật bằng lệnh `dotnet test`. Lần chạy ngày 15/12/2026: 100 đạt, 0 lỗi.
## 12.1 Unit Testing Check List
| Nhóm | Kiểm tra điều gì | Số test | Kết quả |
| Danh sách email | Tách địa chỉ, báo dòng sai, từ chối địa chỉ kèm tên hiển thị | 4 | Đạt |
| Link YouTube | Nhận các dạng link đúng, chặn link giả | 8 | Đạt |
| Kỳ phí, ngày dịp, slug | Tháng chưa trả, dịp vắt qua năm mới, ngày 29/2, bỏ dấu tiếng Việt | 5 | Đạt |
| Tài khoản | Mật khẩu đủ mạnh, tạo và liên kết tài khoản Google | 6 | Đạt |
| CSDL | Dữ liệu khởi tạo, ảnh mẫu đủ file, mỗi người một gói đang mở | 3 | Đạt |
| Gửi thiệp | Một email lỗi không chặn email khác, lời nhắn được mã hoá, không đọc được ảnh thì ghi giao dịch Lỗi | 3 | Đạt |
| Thanh toán | Duyệt, duyệt muộn, khai báo hai lần, trả trước tháng sau; SePay khớp mã, báo trùng, thiếu tiền, tiền tới trễ, tiền tới sau khi bị từ chối; từ chối 9 email | 11 | Đạt |
| Gửi hằng ngày | Đúng giờ, một lần mỗi ngày, xoay vòng mẫu, gói hết hạn, không có mẫu nào hiện | 6 | Đạt |
| Báo cáo, tải ảnh | Gộp theo ngày Việt Nam; chỉ nhận ảnh thật tối đa 2 MB | 2 | Đạt |
| Webhook SePay, R2 | Khoá SePay đúng và sai, link ảnh có chữ ký, Account ID dán dạng mã hoặc nguyên địa chỉ S3 | 5 | Đạt |
| Trang web | Trang công khai, 15 trang Admin chỉ Admin vào được, form thiếu mã chống giả mạo bị từ chối, luồng gửi thiệp và đăng ký gói, kho ảnh lỗi, ngày lọc cực trị, tiêu đề có xuống dòng, mã đặt lại mật khẩu không nằm trong log | 46 | Đạt |
| Mã nguồn | Mọi hàm có comment | 1 | Đạt |
## 12.2 Kiểm thử bằng tay
| Nội dung | Kết quả |
| Đi hết luồng trên Edge: đăng ký, cá nhân hoá, gửi thiệp, phản hồi, đăng ký gói, Admin duyệt, xem báo cáo | Đạt |
| Giao diện ở 1280 px và 375 px | Đạt |
| Bộ lập lịch tự gửi 2 gói × 10 email (ghi ra thư mục email đi) | Đạt |
| Script `database/EGreetingsDb.sql` tạo CSDL mới | Đạt |
| Đăng nhập Google thật (demo 10/12/2026) | Đạt |
| Chuyển khoản qua mã QR: hiện mã, giả lập SePay báo tiền vào, trang tự cập nhật và gói gia hạn | Đạt |
| Chuyển khoản thật 50.000 đ qua SePay, webhook qua Cloudflare Tunnel: tự duyệt và bật gói (demo 10/12/2026) | Đạt |
| Lưu ảnh lên Cloudflare R2 thật: tải lên, đọc lại, mở link có chữ ký, xoá (10/12/2026) | Đạt |
| Gửi email thật qua Gmail (demo 10/12/2026) | Đạt |
| Chrome 159: 19 use case ở mục 12.3, 110 điểm kiểm tra, gồm 21 trang ở bề rộng 375 px | Đạt |
| Firefox | Chưa test |
## 12.3 Test case theo use case
[[include:testcases]]
## 12.4 Danh sách lỗi
[[include:bugs]]
# 13. Cài đặt và cấu hình
## 13.1 Chạy ứng dụng
1. Cài .NET 10 SDK và SQL Server 2019 trở lên.
1. Mở thư mục dự án, chạy `dotnet run --project src/EGreetings.Web`.
1. Mở `http://localhost:5248`. CSDL và dữ liệu mẫu được tạo ở lần chạy đầu.
1. Lấy tài khoản Admin trong file `src/EGreetings.Web/App_Data/admin-login.txt`.

Hướng dẫn chi tiết, gồm cách lấy khoá từng dịch vụ và sao lưu CSDL, nằm trong `E-Greetings_InstallationGuide_VI.docx`.
## 13.2 Dịch vụ bên ngoài
| Dịch vụ | Dùng để | Khi chưa có khoá |
| Google | Đăng nhập | Ẩn nút Google |
| SePay | Tự xác nhận chuyển khoản | Người dùng nhập mã giao dịch, Admin duyệt tay |
| Cloudflare R2 | Lưu ảnh | Lưu vào `wwwroot/uploads` |
| Gmail SMTP | Gửi email | Ghi email ra `App_Data/outbox` |
