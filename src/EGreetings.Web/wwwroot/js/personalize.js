// SC06 và SC07: khung xem trước cập nhật ngay khi người dùng sửa, cửa sổ gửi chỉ mở khi nội dung hợp lệ
$(function () {
    const $form = $('#card-form');
    const show = () => $('#p-message').text($('#Message').val());
    $('#Message').on('input', show);
    show();

    // Ảnh được đọc tại máy người dùng, chưa tải lên máy chủ
    $('#Photo').on('change', function () {
        const error = imageError(this.files[0]);
        $('#photo-error').text(error);
        if (error) this.value = '';
        const file = this.files[0];
        $('#p-photo').prop('hidden', !file).attr('src', file ? URL.createObjectURL(file) : '');
    });

    // Chỉ lấy 11 ký tự mã video, không nhúng nguyên địa chỉ người dùng dán vào
    $('#YoutubeUrl').on('input', function () {
        const id = /(?:v=|youtu\.be\/|shorts\/|embed\/)([\w-]{11})/.exec(this.value)?.[1];
        const src = id ? 'https://www.youtube-nocookie.com/embed/' + id : '';
        if ($('#p-video').attr('src') !== src) $('#p-video').prop('hidden', !id).attr('src', src);
    }).trigger('input');

    // Kiểm tra email người nhận trước khi gửi
    $.validator.addMethod('recipients', function (value) {
        const list = splitEmails(value);
        return list.length > 0 && list.length <= 10 && list.every(isEmail);
    }, 'Nhập 1 đến 10 email hợp lệ, cách nhau dấu phẩy.');
    $('#To').rules('add', { recipients: true });

    // jQuery Validation bỏ qua ô đang ẩn, nên lúc này chỉ kiểm tra lời nhắn và link video
    const modal = new bootstrap.Modal('#send-modal');
    $('.open-send').on('click', () => { if ($form.valid()) modal.show(); });
    $('#send-modal').on('shown.bs.modal', () => $('#To').trigger('focus'));
    // Máy chủ trả lỗi của cửa sổ gửi thì mở lại cửa sổ
    if ($('#send-modal .field-validation-error').length) modal.show();
});
