// SC09: đếm email hợp lệ, hiện lưới chọn mẫu theo lựa chọn
$(function () {
    $('#Emails').on('input', function () {
        const unique = new Set(splitEmails(this.value).filter(isEmail).map(e => e.toLowerCase()));
        $('#email-count').text(`${unique.size} email hợp lệ, cần tối thiểu 10`);
    }).trigger('input');
    const sync = () => {
        $('#picker').toggle($('[name=Mode]:checked').val() === 'Selected');
    };
    $('[name=Mode]').on('change', sync);
    sync();
});
