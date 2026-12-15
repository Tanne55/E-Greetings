Các lỗi nhóm tự tìm khi kiểm thử ngày 15/12/2026. Lỗi được nêu ở hai buổi demo không được ghi lại nên không có trong bảng.
| # | Mô tả | Mức độ | Ngày tìm | Cách sửa | Test | Trạng thái |
| 1 | Gói ASP.NET Core Identity 10.0.15 có lỗ hổng bảo mật đã công bố | Cao | 15/12 | Nâng các gói Microsoft lên 10.0.16; máy chạy cũng phải cài ASP.NET Core Runtime 10.0.16 | `dotnet list package --vulnerable` không còn cảnh báo | Đã sửa |
| 2 | File log ghi cả link đặt lại mật khẩu, kèm mã còn hiệu lực | Cao | 15/12 | Chỉ ghi cảnh báo và lỗi của nền tảng ra file log | `Reset_token_is_not_written_to_the_log_file` | Đã sửa |
| 3 | Lọc giao dịch hoặc báo cáo với năm 0001 hay 9999 gây lỗi 500 | Vừa | 15/12 | Kéo ngày lọc về khoảng 2000–2100 | `Admin_date_filters_accept_extreme_dates` | Đã sửa |
| 4 | Kho ảnh không đọc được lúc gửi thiệp gây lỗi 500, không có giao dịch nào được ghi | Vừa | 15/12 | Ghi giao dịch Lỗi cho từng người nhận | `Unreadable_image_records_every_recipient_as_failed` | Đã sửa |
| 5 | Xóa mẫu khi kho ảnh lỗi gây lỗi 500 dù mẫu đã xóa xong | Thấp | 15/12 | Ghi log và bỏ qua lỗi dọn ảnh | `Template_is_deleted_even_when_its_image_cannot_be_removed` | Đã sửa |
| 6 | Khi bật SePay, nút “Đăng ký gói” lọt vào trong khung Thanh toán | Thấp | 15/12 | Đóng đủ thẻ HTML ở cả hai cách trả | `Subscribe_page_closes_every_div` | Đã sửa |
| 7 | Khoảng 110 hàm chưa có comment theo yêu cầu NFR-11 | Thấp | 15/12 | Thêm comment cho từng hàm; hàm một dòng dùng chung comment của lớp | `Every_method_has_a_comment` | Đã sửa |
| 8 | Đăng nhập từ menu luôn về trang chủ, không quay lại trang đang xem | Thấp | 15/12 | Nút trên menu gửi kèm trang đang xem | `Header_sign_in_returns_to_the_current_page` | Đã sửa |
| 9 | Hệ thống email hỏng nhưng trang chỉ báo kiểm tra địa chỉ người nhận | Thấp | 15/12 | Không gửi được cho ai thì báo thử lại sau | `Sending_to_nobody_suggests_trying_again_later` | Đã sửa |
| 10 | Ô To chỉ có dấu phẩy thì báo đã gửi tới 0 người | Thấp | 15/12 | Báo lỗi ở ô To | `Recipient_box_with_only_separators_is_refused` | Đã sửa |
