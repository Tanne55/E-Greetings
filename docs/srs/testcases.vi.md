Chạy trên Chrome 159 ngày 15/12/2026 với CSDL mới tạo. Dòng kiểm tra bằng cách khác có ghi rõ ở cột Kết quả.
| Mã | Use case | Bước làm | Kết quả mong đợi | Kết quả |
| TC01.1 | UC01 Đăng ký | Từ trang chi tiết mẫu bấm “Dùng mẫu này”, chọn Đăng ký, nhập đủ thông tin | Có tài khoản, đăng nhập luôn, quay lại đúng mẫu đang chọn | Đạt |
| TC01.2 | UC01 | Mật khẩu `12345678`, nhập lại khác, điện thoại `abc` | Báo lỗi cạnh cả 3 ô, giữ các ô đã nhập | Đạt |
| TC01.3 | UC01 | Đăng ký bằng email đã có tài khoản | Báo “Email này đã có tài khoản” | Đạt |
| TC02.1 | UC02 Đăng nhập | Đăng nhập bằng tài khoản Admin, rồi đăng xuất | Vào trang quản trị; đăng xuất thì về trang chủ | Đạt |
| TC02.2 | UC02 | Nhập sai mật khẩu 1 lần, rồi sai 5 lần liên tiếp | Báo sai email hoặc mật khẩu; lần thứ 5 báo tạm khoá 5 phút | Đạt |
| TC02.3 | UC02 | Người dùng thường mở `/Admin` | Bị từ chối, không thấy dữ liệu quản trị | Đạt |
| TC02.4 | UC02 | Đăng nhập bằng tài khoản bị Admin khoá | Không vào được | Đạt (test tự động) |
| TC03.1 | UC03 Xem thiệp theo dịp | Mở Sinh nhật, tìm “bóng” | Chỉ còn mẫu Bóng bay | Đạt |
| TC03.2 | UC03 | Tìm “zzz”; mở danh mục không tồn tại | Báo không có mẫu nào khớp; hiện trang 404 | Đạt |
| TC04.1 | UC04 Chi tiết mẫu | Mở một mẫu thiệp | Ảnh lớn, lời chúc, nút “Dùng mẫu này”, mẫu cùng danh mục | Đạt |
| TC04.2 | UC04 | Mở mẫu đã bị ẩn bằng đường dẫn | Trang 404 | Đạt (test tự động) |
| TC05.1 | UC05 Cá nhân hoá | Sửa lời nhắn, chọn ảnh, dán link YouTube | Khung xem trước đổi theo ngay | Đạt |
| TC05.2 | UC05 | Chọn file .txt; ảnh trên 2 MB; file giả đuôi .png | Cả 3 đều bị từ chối, có báo lỗi | Đạt |
| TC05.3 | UC05 | Dán link Vimeo | Báo lỗi, chưa gửi email nào | Đạt |
| TC05.4 | UC05 | Kho ảnh không lưu được ảnh | Ở lại form, báo lỗi cạnh ô ảnh | Đạt (test tự động) |
| TC06.1 | UC06 Gửi thiệp | Gửi cho 2 người, kèm ảnh và video | Báo đã gửi 2 người; có 2 giao dịch | Đạt |
| TC06.2 | UC06 | Nhập email sai; nhập 11 email | Báo lỗi, không gửi | Đạt |
| TC06.3 | UC06 | Một trong các địa chỉ gửi lỗi | Giao dịch đó ghi Lỗi, người khác vẫn nhận | Đạt (test tự động) |
| TC07.1 | UC07 Phản hồi | Khách gửi phản hồi; người dùng mở form khi đã đăng nhập | Báo cảm ơn; họ tên và email điền sẵn | Đạt |
| TC07.2 | UC07 | Để trống form rồi gửi | Báo lỗi cạnh từng ô | Đạt |
| TC08.1 | UC08 Đăng ký gói | Nhập 10 email, chọn 2 mẫu, giờ gửi 05:00 | Có gói Chờ thanh toán, chuyển sang “Gói của tôi” | Đạt |
| TC08.2 | UC08 | Để trống; 9 email; 1 email sai; 1 email trùng; chưa chọn mẫu | Mỗi trường hợp báo đúng lỗi, chỉ rõ email sai hoặc trùng | Đạt |
| TC08.3 | UC08 | Đã có gói mà mở lại trang Subscribe | Chuyển sang “Gói của tôi” | Đạt |
| TC09.1 | UC09 Gói của tôi | Sửa lời nhắn của gói đang hoạt động | Lưu được, mẫu đã chọn giữ nguyên, gói vẫn hoạt động | Đạt |
| TC10.1 | UC10 Thanh toán | Quét mã QR, giả lập SePay báo đủ tiền, rồi trả trước tháng sau | Trang tự cập nhật, gói hoạt động tới 31/12, rồi tới 31/01 | Đạt |
| TC10.2 | UC10 | SePay báo thiếu tiền; báo cùng giao dịch 2 lần | Vẫn chờ duyệt; chỉ ghi một khoản | Đạt |
| TC10.3 | UC10 | Chưa cấu hình SePay: bỏ trống rồi nhập mã giao dịch | Báo lỗi khi trống; có mã thì khoản ở Chờ duyệt, không khai báo thêm được | Đạt |
| TC10.4 | UC10 | Chuyển khoản thật 50.000 đ qua SePay | Tự duyệt và bật gói | Đạt (demo 10/12) |
| TC11.1 | UC11 Danh mục | Thêm “Ngày của Mẹ”, dịp 10/5 | Có trong bảng và trên trang công khai | Đạt |
| TC11.2 | UC11 | Nhập ngày mà thiếu tháng; trùng tên | Báo lỗi, không lưu | Đạt |
| TC12.1 | UC12 Mẫu thiệp | Thêm mẫu có ảnh, sửa tiêu đề, ẩn, rồi xóa | Cả 4 thao tác đúng; sửa không mất ảnh | Đạt |
| TC12.2 | UC12 | Bỏ trống tiêu đề, danh mục, ảnh | Báo lỗi tại ô tương ứng | Đạt |
| TC12.3 | UC12 | Xóa mẫu đã được dùng | Không cho xóa, gợi ý ẩn mẫu | Đạt |
| TC13.1 | UC13 Xem phản hồi | Lọc chưa đọc, đánh dấu đã đọc | Phản hồi rời khỏi danh sách chưa đọc | Đạt |
| TC14.1 | UC14 Giao dịch | Tìm theo email, lọc theo nguồn | Số giao dịch đúng với bộ lọc | Đạt |
| TC14.2 | UC14 | Lọc với ngày 31/12/9999 và 01/01/0001 | Trang vẫn mở được | Đạt (test tự động) |
| TC15.1 | UC15 Duyệt thanh toán | Duyệt một khoản | Khoản Đã duyệt, gói hoạt động tới hết tháng | Đạt |
| TC15.2 | UC15 | Từ chối kèm lý do | Người dùng thấy lý do và khai báo lại được | Đạt |
| TC15.3 | UC15 | Duyệt khoản của kỳ đã qua; duyệt khi chủ gói có gói khác đang mở | Không bật gói cũ; không cho duyệt | Đạt (test tự động) |
| TC16.1 | UC16 Bật, tắt gói | Tắt gói kèm lý do, rồi bật lại | Trạng thái đổi đúng, hạn đã trả không bị rút ngắn | Đạt |
| TC16.2 | UC16 | Không nhập lý do | Không gửi được | Đạt |
| TC17.1 | UC17 Người dùng | Khoá rồi mở khoá một người dùng có gói | Gói của họ bị tắt; mở khoá được | Đạt |
| TC17.2 | UC17 | Admin tìm cách khoá chính mình | Không có nút; gửi thẳng yêu cầu cũng bị từ chối | Đạt |
| TC18.1 | UC18 Báo cáo | Xem báo cáo 7 ngày, xuất CSV | Đúng số thiệp và số tiền; tải được CSV | Đạt |
| TC18.2 | UC18 | Nhập ngày bắt đầu sau ngày kết thúc | Tự đổi chỗ hai ngày | Đạt |
| TC19.1 | UC19 Gửi hằng ngày | Bật bộ lập lịch khi có 2 gói đã tới giờ | Mỗi gói gửi 10 email, ghi ngày đã gửi | Đạt (bộ lập lịch, email ghi ra file) |
| TC19.2 | UC19 | Chạy lại trong cùng ngày; ứng dụng tắt giữa chừng | Không ai nhận thiệp thứ hai | Đạt (test tự động) |
| TC20.1 | UC20 Tắt gói hết hạn | Gói hết hạn ngày hôm trước | Gói bị tắt, không gửi email nào | Đạt (bộ lập lịch) |
| TC21.1 | UC21 Google | Đăng nhập bằng tài khoản Google thật | Vào được, có tài khoản vai trò User | Đạt (demo 10/12) |
| TC21.2 | UC21 | Email đã có tài khoản nhưng chưa xác nhận | Liên kết được, mật khẩu cũ bị gỡ | Đạt (test tự động) |
| TC21.3 | UC21 | Bấm huỷ trên trang Google | Quay lại trang đăng nhập | Chưa test |
| TC22.1 | UC22 Đặt lại mật khẩu | Nhận link trong email, đặt mật khẩu mới | Đăng nhập được bằng mật khẩu mới | Đạt |
| TC22.2 | UC22 | Email không có tài khoản; dùng lại link cũ | Cùng một thông báo; link cũ báo hết hạn | Đạt |
