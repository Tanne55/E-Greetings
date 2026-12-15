# Kế hoạch hoàn tất E-Greetings

> **Cho agent thực hiện:** BẮT BUỘC dùng superpowers:subagent-driven-development hoặc superpowers:executing-plans để làm từng task. Các bước dùng ô đánh dấu (`- [ ]`) để theo dõi.

**Mục tiêu:** Làm xong mọi việc quá hạn và việc còn lại để nộp eProject: vá thư viện, đủ comment, bug list, kiểm thử, hai bản hướng dẫn, project report, email STATUS lần 2 và gói nộp.

**Cách làm:** Sửa code trước (task 2–4), kiểm thử và chụp ảnh sau (task 5–6), rồi mới viết tài liệu (task 7–9), để tài liệu mô tả đúng bản cuối. Tài liệu viết bằng Markdown hai thứ tiếng và tạo Word bằng bộ `docs/srs/build.py` có sẵn.

**Công nghệ:** .NET 10, EF Core 10 + SQL Server, xUnit, Python (python-docx), Word COM, Git + GitHub.

**Đặc tả:** `docs/srs/srs.vi.md` (bản Word: `E-Greetings_SRS_VI.docx`) và hai file đề bài `E-Greetings.doc`, `E-greetings-Project Specification.doc` (chỉ có trên máy trưởng nhóm, không đưa lên kho công khai).

## Đối chiếu việc quá hạn (kiểm tra ngày 15/12/2026)

Số việc theo task sheet, mục 11.1 của SRS.

| # | Việc | Hạn | Tình trạng thực tế | Làm ở |
| --- | --- | --- | --- | --- |
| 8 | Tạo kho Git | 29/11 | Đã tạo và đẩy lên `Tanne55/E-Greetings` ngày 15/12 | Task 1 |
| 27 | Bug list | 10/12 | Chưa có | Task 4 |
| 28 | Test case, checklist, test toàn bộ | 13/12 | 84 test tự động đạt. Thiếu bảng test case theo use case và test trên Chrome, Firefox | Task 5 |
| 32 | Email STATUS lần 2 | 14/12 | Chưa gửi | Task 9 |
| 29 | Sửa lỗi theo bug list | 15/12 | Phụ thuộc bug list | Task 2, 3, 4 |
| 30 | User Guide | 15/12 | Chưa có | Task 7 |
| 31 | Installation Guide | 15/12 | Mới có trong README, chưa thành tài liệu nộp | Task 7 |
| 33 | Project report | 16/12 | Thiếu Certificate, Review and Monitoring, Final Check List | Task 8 |
| 34 | Rà comment, đóng gói | 16/12 | Nhiều hàm chưa có comment, trong khi đề bài bắt buộc | Task 3, 10 |
| 35 | Nộp bài, feedback form | 17/12 | Chưa làm | Task 10 |

## Ràng buộc chung

- Mọi khối code phải có comment giải thích logic (đề bài). Comment và chữ trên giao diện bằng tiếng Việt, tên trong code bằng tiếng Anh.
- Microsoft package giữ nhánh 10.0.x, không lên 11.
- Kho GitHub là công khai. Không commit: khoá dịch vụ, số tài khoản ngân hàng, email cá nhân, `App_Data/`, `logs/`, file đề bài của Aptech.
- Tài liệu nộp có hai bản tiếng Việt và tiếng Anh, cùng nội dung.
- Chỉ ghi kết quả test đã chạy thật. Việc chưa làm thì ghi "Chưa test".
- Khi chạy thử ứng dụng: dùng CSDL tạm, để trống Gmail và R2, `DailyCards:Enabled=false`, để không gửi email thật.
- Mỗi task kết thúc bằng `dotnet test` đạt toàn bộ (với task có sửa code), commit và push.

## Trọng tâm rà soát

Năm tình huống đặc tả có nhắc tới nhưng chưa test nào chạm vào. Test nằm ở task 4.

1. Đã tạo khoản chờ trả có mã QR rồi cấu hình ngân hàng bị bỏ trống: trang "Gói của tôi" vẫn mở được và không hiện mã QR sai.
2. Tiêu đề email chứa ký tự xuống dòng (gửi thẳng bằng POST): không chèn được header lạ vào email.
3. Mọi mẫu thiệp đều bị ẩn vào giờ gửi: bỏ qua gói và không đánh dấu đã gửi hôm đó.
4. Gửi thiệp tới 11 người nhận: báo lỗi trên form, không gửi cho ai.
5. Admin tự khoá tài khoản của chính mình: bị từ chối, vẫn đăng nhập được.

---

### Task 1: Kho Git (đã làm ngày 15/12)

- [x] Chuyển số tài khoản ngân hàng từ `appsettings.json` sang User Secrets, sửa README.
- [x] Thêm vào `.gitignore` file đề bài, bản SRS nháp cũ và `.claude/`; thêm `.gitattributes`.
- [x] Chia commit theo từng phần, đẩy lên nhánh `main`.

### Task 2: Vá thư viện có lỗ hổng

**File:** sửa `src/EGreetings.Web/EGreetings.Web.csproj`, `tests/EGreetings.Tests/EGreetings.Tests.csproj`

- [x] **Bước 1:** Đổi mọi package Microsoft `10.0.15` thành `10.0.16` (Google, Identity.EntityFrameworkCore, EF Design, EF SqlServer, Mvc.Testing). Bản này vá CVE-2026-133289 (mức cao) và CVE-2026-136581.
- [x] **Bước 2:** Chạy `dotnet list package --vulnerable --include-transitive`. Kết quả cần có: cả hai project báo không có package lỗi.
- [x] **Bước 3:** Chạy `dotnet test`. Kết quả cần có: 84 đạt, 0 lỗi.
- [x] **Bước 4:** Chạy `dotnet --list-runtimes`. Lỗ hổng nằm cả trong ASP.NET Core Runtime, nên nếu máy còn 10.0.15 trở xuống thì ghi vào Installation Guide yêu cầu runtime 10.0.16 trở lên.
- [x] **Bước 5:** Commit `fix: vá lỗ hổng Identity bằng bản 10.0.16`.

### Task 3: Comment cho mọi khối code

**File:** sửa `Controllers/*.cs`, `Areas/Admin/Controllers/*.cs`, `Services/{Accounts,Mailer,DailyCards,Storage,PaymentService}.cs`, `Data/{AppDbContext,DbSeeder}.cs`, `Infrastructure/Display.cs`, các file trong `tests/EGreetings.Tests`; tạo `tests/EGreetings.Tests/CommentTests.cs`

- [x] **Bước 1:** Viết test `Every_method_has_a_comment`. Đọc mọi file `.cs` trong `src` và `tests` (trừ `bin`, `obj`, `Migrations`). Mỗi phương thức phải có `//` hoặc `///` ở dòng ngay trên (bỏ qua dòng attribute) hoặc trong thân hàm. Hàm một dòng `=>` nằm trong class đã có `<summary>` được miễn. Test liệt kê `file:dòng` của mọi hàm thiếu, và `Assert.Empty(missing)`.
- [x] **Bước 2:** Chạy `dotnet test --filter Every_method_has_a_comment`. Kết quả cần có: lỗi, kèm danh sách hàm thiếu.
- [x] **Bước 3:** Viết comment cho từng hàm trong danh sách. Mỗi comment nói lý do hoặc quy tắc nghiệp vụ, không chép lại tên hàm. Không đổi logic.
- [x] **Bước 4:** Chạy `dotnet test`. Kết quả cần có: 85 đạt, 0 lỗi.
- [x] **Bước 5:** Commit `docs: thêm comment giải thích cho mọi hàm`.

### Task 4: Bug list và sửa lỗi

**File:** tạo `docs/srs/bugs.vi.md`, `docs/srs/bugs.en.md`; sửa `tests/EGreetings.Tests/{PageTests,ServiceTests}.cs` và file có lỗi

**Cung cấp cho task sau:** bảng bug list có cột `# | Mô tả | Mức độ | Ngày tìm | Cách sửa | Test | Trạng thái`.

- [x] **Bước 1:** Viết năm test cho mục Trọng tâm rà soát:
  - `My_page_opens_without_qr_when_bank_is_not_configured`: gói có khoản chờ với `PayCode` khác null, ngân hàng trống. GET `/Subscribe/My` trả 200 và HTML không chứa `vietqr.app`.
  - `Subject_with_line_break_cannot_add_a_header`: POST `Subject = "Chào\r\nBcc: x@x.com"`. Email trong `FakeMailer.Sent` (nếu có) không có người nhận `Bcc` và không có header `Bcc`.
  - `No_visible_template_skips_package_without_claiming`: ẩn mọi mẫu rồi gọi `DailyCardRunner.RunAsync`. Trả 0 và `LastSentDate` vẫn null.
  - `Eleven_recipients_are_refused`: HTML có "Tối đa 10 người nhận mỗi lần." và `Sent` rỗng.
  - `Admin_cannot_lock_own_account`: sau khi POST khoá chính mình, `IsActive` vẫn là true.
- [x] **Bước 2:** Chạy năm test. Test nào lỗi là một bug thật: ghi vào bug list rồi sửa tới khi đạt. Test nào đạt ngay thì giữ lại làm test chống lỗi cũ.
- [x] **Bước 3:** Đi hết 22 use case trên CSDL tạm, gồm mọi luồng ngoại lệ ở mục 3 của SRS. Ghi từng lỗi tìm được vào bug list.
- [x] **Bước 4:** Ghi các lỗi đã biết, mỗi lỗi một dòng: thư viện Identity có lỗ hổng (task 2), hàm thiếu comment (task 3). Hỏi nhóm lỗi nào được nêu trong buổi demo 03/12 và 10/12 để thêm vào, không tự đoán.
- [x] **Bước 5:** Với mỗi lỗi từ bước 3: viết test tái hiện, thấy test lỗi, sửa, thấy test đạt.
- [x] **Bước 6:** Chạy `dotnet test`, đạt toàn bộ. Commit mỗi lỗi một commit `fix: …`, cuối cùng `docs: bug list`.

### Task 5: Hoàn tất kiểm thử

**File:** sửa `docs/srs/srs.vi.md`, `docs/srs/srs.en.md` (mục 12)

- [x] **Bước 1:** Thêm mục 12.3 "Test case theo use case", cột `Mã | Use case | Bước làm | Kết quả mong đợi | Kết quả`. Mỗi use case UC01–UC22 có ít nhất một dòng luồng chính và một dòng ngoại lệ (nếu SRS có ngoại lệ).
- [x] **Bước 2:** Chạy luồng người dùng và Admin trên Chrome (máy đã có), ở 1280 px và 375 px. Ghi kết quả vào mục 12.2.
- [x] **Bước 3:** Firefox chưa cài trên máy này. Hỏi trưởng nhóm: cài Firefox để test, hoặc nhờ thành viên khác test. Không có kết quả thì giữ "Chưa test".
- [x] **Bước 4:** Sửa số test ở mục 12 và 12.1 theo `dotnet test`; tổng các dòng phải bằng số test. Commit `docs: test case theo use case`.

### Task 6: Chụp lại màn hình đã đổi

**File:** ghi đè `docs/srs/img/{SC09,SC10,SC16}.png`; sửa mục 9.2 của hai file SRS

- [x] **Bước 1:** Chạy ứng dụng trên CSDL tạm với `Sepay:ApiKey` thử, ngân hàng `MBBank`, số tài khoản `0000000000`, chủ tài khoản `TEST`.
- [x] **Bước 2:** Chụp ở bề rộng 1280 px: SC09 trang đăng ký gói, SC10 "Gói của tôi" có mã QR, SC16 trang duyệt thanh toán. Ảnh không được chứa số tài khoản thật.
- [x] **Bước 3:** Xoá câu "khi chưa có khoá Google và SePay", thay bằng ngày chụp của từng ảnh. Commit `docs: chụp lại màn hình thanh toán SePay`.

### Task 7: User Guide và Installation Guide

**File:** sửa `docs/srs/build.py`, `docs/srs/finalize.ps1`; tạo `docs/srs/user-guide.{vi,en}.md`, `docs/srs/install-guide.{vi,en}.md`

**Cung cấp cho task 8:** `Book(lang, doc="srs")` đọc `docs/srs/{doc}.{lang}.md` và ghi `E-Greetings_{TÊN}_{LANG}.docx`, với `DOCS = {"srs": "SRS", "user-guide": "UserGuide", "install-guide": "InstallationGuide", "report": "ProjectReport"}`. Lệnh: `python docs/srs/build.py [--doc TÊN]`, `finalize.ps1 [-Doc TÊN]`. Không có tham số thì tạo SRS như cũ.

- [x] **Bước 1:** Sửa `build.py` và `finalize.ps1` theo giao diện trên; tiêu đề phụ trang bìa theo từng tài liệu. Kiểm tra: chạy không tham số vẫn ra SRS VI 39 trang, EN 40 trang (cộng phần thêm ở task 5).
- [x] **Bước 2:** User Guide, mỗi mục có các bước đánh số và ảnh SCxx: đăng ký và đăng nhập (cả Google, quên mật khẩu); tìm mẫu; cá nhân hoá và gửi thiệp; đăng ký gói, trả tiền bằng mã QR, sửa gói; gửi phản hồi; phần Admin: danh mục, mẫu thiệp, duyệt thanh toán, gói, người dùng, giao dịch, phản hồi, báo cáo; mục "Câu hỏi thường gặp" (chuyển sai nội dung, email vào thư rác, gói tự tắt).
- [x] **Bước 3:** Installation Guide lấy từ README: yêu cầu máy, tạo CSDL (tự động hoặc bằng script), chạy ứng dụng, tài khoản Admin đầu tiên, từng khoá dịch vụ, webhook SePay, sao lưu, lỗi thường gặp. Dùng PowerShell để chạy script SQL vì `sqlcmd` trên máy này lỗi ODBC.
- [x] **Bước 4:** Làm theo Installation Guide trên một bản `git clone` mới, với CSDL tạm. Kết quả cần có: ứng dụng mở được và đăng nhập Admin được, không cần bước nào ngoài tài liệu.
- [x] **Bước 5:** Tạo Word, xuất PDF, xem từng trang. Commit `docs: User Guide và Installation Guide`.

### Task 8: Project report

**File:** tạo `docs/srs/report.{vi,en}.md`

- [x] **Bước 1:** Viết theo đúng thứ tự 13 phần của đề bài: Certificate of Completion, Table of Contents, Problem Definition, Customer Requirement Specification, Project Plan, E-R Diagrams, Algorithms, GUI Standards, Interface Design, Task Sheet, Project Review and Monitoring Report, Unit Testing Check List, Final Check List. Phần đã có trong SRS thì dẫn lại bằng lệnh `[[include:srs#số mục]]` của `build.py`, không chép tay.
- [x] **Bước 2:** Certificate để trống chỗ ký, mã sinh viên, tên trung tâm và giảng viên hướng dẫn. Hỏi trưởng nhóm các thông tin này và điền ở bản trên máy, không đẩy mã sinh viên lên kho công khai.
- [x] **Bước 3:** Review and Monitoring: mỗi tuần một dòng, cột `Tuần | Kế hoạch | Thực tế | Lệch | Cách xử lý`, lấy từ task sheet. Ghi đúng các việc trễ.
- [x] **Bước 4:** Final Check List: đối chiếu từng yêu cầu của đề bài với FR và test tương ứng. Yêu cầu nào không có test thì ghi rõ.
- [x] **Bước 5:** Tạo Word, xem từng trang. Commit `docs: project report`.

### Task 9: Email STATUS lần 2 và tiến độ

**File:** tạo `docs/status-2.md`; sửa `docs/srs/data.py`, mục 11.1 của hai file SRS

- [x] **Bước 1:** Soạn email tiếng Anh, tiêu đề `STATUS: E-Greetings eProject – status report 2`: việc đã xong, đang làm, trễ và lý do, việc tiếp theo, câu hỏi (nếu có). Đính kèm SRS bản tiếng Anh.
- [x] **Bước 2:** Trưởng nhóm duyệt nội dung và cho địa chỉ người nhận. Chỉ gửi khi có đồng ý rõ ràng, hoặc trưởng nhóm tự gửi.
- [x] **Bước 3:** Cập nhật trạng thái 35 việc trong `data.py`, tạo lại SRS. Cập nhật bản kế hoạch trên mạng (https://claude.ai/artifact/P9cBYHWCRLgwKBvGEvQthD) theo task sheet mới, bỏ Stripe. Commit `docs: cập nhật tiến độ`.

### Task 10: Đóng gói và nộp

**File:** tạo `tools/pack.ps1`

- [x] **Bước 1:** `pack.ps1 -Out <thư mục>` tạo `E-Greetings_Submission.zip` gồm `Source/` (lấy bằng `git archive HEAD`), `Database/EGreetingsDb.sql`, `Database/EGreetingsDb.bak`, `Documents/` (SRS, User Guide, Installation Guide, Project Report, mỗi loại hai thứ tiếng).
- [x] **Bước 2:** File `.bak` sao lưu từ CSDL mới tạo bằng script, chỉ có dữ liệu mẫu, không lấy CSDL thật vì có email người dùng thật.
- [x] **Bước 3:** Giải nén vào thư mục mới rồi chạy `dotnet test` và `dotnet run` từ đó. Kết quả cần có: test đạt toàn bộ, trang chủ mở được.
- [x] **Bước 4:** Quét gói nộp, không có khoá, số tài khoản ngân hàng hay `App_Data`.
- [x] **Bước 5:** Commit `build: script đóng gói bài nộp`, gắn tag `v1.0`. Trưởng nhóm điền feedback form và nộp, email có tiêu đề bắt đầu bằng `submission`.

## Việc cần trưởng nhóm cung cấp

- Lỗi được nêu trong hai buổi demo (task 4).
- Firefox: cài hay nhờ người khác test (task 5).
- Mã sinh viên, tên trung tâm, giảng viên cho Certificate (task 8).
- Địa chỉ nhận email STATUS và bài nộp, feedback form (task 9, 10).
