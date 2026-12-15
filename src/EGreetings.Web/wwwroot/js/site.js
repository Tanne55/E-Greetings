// Các xử lý dùng chung cho mọi trang
$(function () {
    // Câu báo lỗi mặc định của jQuery Validation bằng tiếng Việt
    $.extend($.validator.messages, { required: 'Không được để trống.', number: 'Chỉ nhập số.', email: 'Email không hợp lệ.' });

    // Hiện thông báo góc phải; Bootstrap tự ẩn sau 4 giây
    $('.toast').each(function () { new bootstrap.Toast(this).show(); });

    // Khoá nút sau khi gửi form để bấm hai lần không gửi hai lần.
    // Chờ một nhịp để giá trị của nút vừa bấm vẫn được gửi kèm.
    $('form[method=post]').on('submit', function (e) {
        const form = this;
        setTimeout(() => { if (!e.isDefaultPrevented()) $(form).find('button').prop('disabled', true); }, 0);
    });
    // Bấm nút Quay lại của trình duyệt thì mở khoá các nút
    window.addEventListener('pageshow', () => $('form button').prop('disabled', false));

    // Cửa sổ hỏi lại dùng chung: nút mở cửa sổ khai báo địa chỉ, câu hỏi và có cần nhập lý do không
    $('#confirm').on('show.bs.modal', function (e) {
        const data = e.relatedTarget.dataset;
        $(this).find('form').attr('action', data.action);
        $(this).find('.modal-title').text(data.title);
        $(this).find('.submit').text(data.button);
        $(this).find('.reason').toggle(!!data.reason).find('textarea').val('').prop('required', !!data.reason);
    });
});

// Kiểm tra ảnh ngay trên trình duyệt: JPG hoặc PNG, tối đa 2 MB. Trả về câu lỗi hoặc chuỗi rỗng.
function imageError(file) {
    if (!file) return '';
    if (!['image/jpeg', 'image/png'].includes(file.type)) return 'Chỉ nhận ảnh JPG hoặc PNG.';
    return file.size > 2 * 1024 * 1024 ? 'Ảnh lớn hơn 2 MB.' : '';
}
// Tách danh sách email theo xuống dòng, dấu phẩy hoặc chấm phẩy
const splitEmails = text => text.split(/[\r\n,;]+/).map(e => e.trim()).filter(Boolean);
const isEmail = text => /^[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+$/.test(text);
