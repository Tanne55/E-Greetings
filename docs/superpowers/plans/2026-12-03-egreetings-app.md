# E-Greetings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the E-Greetings website: send personalised e-cards by email, sell a monthly daily-card package, and give Admin full control and daily reports.

**Architecture:** One ASP.NET Core MVC project with thin controllers over service classes, plus one xUnit project. Google, Stripe, Cloudflare R2 and SMTP each sit behind a small interface or a config switch. Without keys the app still runs end to end using local disk, bank transfer and an email outbox folder.

**Tech Stack:** .NET 10, EF Core 10 + SQL Server, ASP.NET Core Identity, Bootstrap 5, jQuery Validation, MailKit, Stripe.net, AWSSDK.S3 (R2), xUnit.

**Spec:** `E-Greetings_SRS_EN.docx` (Vietnamese: `E-Greetings_SRS_VI.docx`), original brief `E-Greetings.doc`. Vietnamese copy of this plan: `2026-12-03-egreetings-app.vi.md`.

## Decisions added on 03/12/2026

| Topic | Decision | Why |
| --- | --- | --- |
| Sign-in | Email + password, **Google**, and password reset by email | Built into ASP.NET Core Identity |
| Payment (15/12) | **Stripe removed.** Bank transfer only: SePay confirms, manual Admin approval is the fallback. Mentions of Stripe below are history | SePay works with real money; a Stripe account cannot be opened in Vietnam |
| Payment (09/12) | **SePay** confirms QR bank transfers automatically through a webhook; manual Admin approval stays as the fallback | SePay links a personal bank account, so real money can be collected without a registered business |
| Payment (03/12, Stripe part dropped) | **Stripe Checkout** (card, approved automatically) **and** bank transfer (Admin approves) | Vietnam is not on Stripe's account country list, so Stripe runs in test mode only; transfer stays as the real-money path |
| Billing | One payment per calendar month, no auto-renewal | The brief: unpaid at the end of the month means deactivated |
| Images | **Cloudflare R2** (10 GB free, no egress fee), local disk when not configured | S3-compatible, one extra package |
| Email | Gmail SMTP, `App_Data/outbox/*.eml` when not configured | Demo works without internet |

## Global Constraints

- Target `net10.0`; Microsoft packages on 10.0.x. Database `EGreetingsDb`.
- Every code block has a comment explaining its logic (eProject rule). Comments and UI text are Vietnamese; identifiers are English.
- Secrets live in User Secrets only: `Authentication:Google:*`, `Stripe:*`, `Storage:R2:*`, `Email:Smtp:*`, `Seed:AdminPassword`.
- An integration without keys is hidden in the UI and never throws.
- Times are stored in UTC; billing and scheduling use Vietnam time (UTC+7). Money is `decimal(12,2)` VND; VND is sent to Stripe without decimals.
- Limits: 2 MB JPG/PNG; message 1000; package message 500; 10 recipients per manual send; at least 10 package recipients.
- Every POST form carries an antiforgery token (the Stripe webhook verifies its signature instead).
- No git repository exists and none was requested, so tasks have no commit steps.

## Review Focus

1. Stripe's success redirect and webhook both report the same payment: record it once. (Task 6)
2. Admin approves last month's transfer after the package expired: the payment is approved but the package is not active. (Task 6)
3. A holiday in early January is picked on 28 December. (Task 1)
4. Someone registers another person's email with a password, then the owner signs in with Google: the old password stops working. (Task 3)
5. The app restarts while daily cards are going out: nobody receives a second card that day. (Task 7)

## File Structure

```
src/EGreetings.Web/
  Program.cs                    service registration, middleware
  Domain/                       pure logic, no database (Task 1)
  Data/                         entities, AppDbContext, DbSeeder, Migrations (Task 2)
  Services/                     account, storage, mail, card, subscription, payment, report
  Controllers/  Areas/Admin/    thin controllers
  Views/  wwwroot/              Razor pages, CSS, seed card images
tests/EGreetings.Tests/         unit, SQL Server and HTTP tests
database/EGreetingsDb.sql       script generated from the migration
```

---

### Task 1: Project skeleton and domain rules

**Files:** Create `EGreetings.sln`, `src/EGreetings.Web/Domain/{VnClock,EmailList,YouTubeLink,BillingPeriod,OccasionPicker}.cs`; Test `tests/EGreetings.Tests/DomainTests.cs`

**Interfaces — Produces:**
- `class VnClock(TimeProvider)`: `DateTime UtcNow`, `DateTime Now`, `DateOnly Today`, `static DateTime ToVn(DateTime utc)`
- `EmailList.Parse(string?) -> EmailList(IReadOnlyList<string> Valid, IReadOnlyList<string> Invalid, IReadOnlyList<string> Duplicates)`
- `YouTubeLink.GetVideoId(string?) -> string?`
- `record BillingPeriod(DateOnly Start, DateOnly End)`: `Of(DateOnly)`, `Next()`, `FirstUnpaid(DateOnly today, IEnumerable<DateOnly> paidStarts) -> BillingPeriod?` (this month or next month, otherwise null)
- `OccasionPicker.IsNear(int? day, int? month, DateOnly today, int days = 7) -> bool`

- [x] **Step 1: Write failing tests**

```csharp
[Fact] void EmailList_splits_lines_commas_semicolons_and_reports_bad_rows()
{   var r = EmailList.Parse("a@x.com\nB@x.com, a@X.com; wrong");
    Assert.Equal(["a@x.com", "B@x.com"], r.Valid);
    Assert.Equal(["a@X.com"], r.Duplicates); Assert.Equal(["wrong"], r.Invalid); }
[Theory] // evil.com must not pass as YouTube
[InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
[InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=3", "dQw4w9WgXcQ")]
[InlineData("https://evil.com/watch?v=dQw4w9WgXcQ", null)]
[Fact] void FirstUnpaid_returns_this_month_then_next_then_null()
[Fact] void IsNear_wraps_new_year() => Assert.True(OccasionPicker.IsNear(1, 1, new(2026, 12, 28)));
[Fact] void IsNear_handles_29_February_in_a_common_year()
```

- [x] **Step 2:** `dotnet test` → compile errors. **Step 3:** Implement the five types. **Step 4:** `dotnet test` → PASS.

### Task 2: Database and seed data

**Files:** Create `Data/Entities.cs`, `Data/AppDbContext.cs`, `Data/DbSeeder.cs`, `wwwroot/img/templates/*.jpg`; Test `tests/EGreetings.Tests/{SqlFixture,DatabaseTests}.cs`

**Interfaces — Produces:** entities exactly as SRS section 8, with `Payment.Provider` (`Transfer|Stripe`) and `Payment.StripeSessionId` (unique when not null); enums saved as strings.

- [x] **Step 1: Failing tests** on a throw-away SQL Server database: `Second_open_subscription_for_one_user_is_rejected`, `Same_stripe_session_is_rejected_twice`, `Seeder_creates_6_categories_24_templates_1_admin_and_is_idempotent`.
- [x] **Step 2:** Write entities, context (filtered unique indexes, CHECK constraints, Restrict deletes) and seeder.
- [x] **Step 3:** `dotnet ef migrations add Initial` → tests PASS.

### Task 3: Accounts and Google sign-in

**Files:** Create `Services/{AppSignInManager,ExternalLoginService}.cs`, `Controllers/AccountController.cs`, `Views/Account/*`; Test `AccountTests.cs`

**Interfaces — Produces:** `ExternalLoginService.FindOrCreateAsync(ExternalLoginInfo) -> Task<AppUser?>` (null without an email); `AppSignInManager.CanSignInAsync` refuses `IsActive == false`.

- [x] **Step 1: Failing tests:** `Google_creates_user_with_User_role`, `Google_link_to_unconfirmed_account_removes_old_password`, `Locked_user_cannot_sign_in`, `Password_needs_8_chars_letter_and_digit`.
- [x] **Step 2:** Implement register, login (lockout 5 tries / 5 minutes), logout, forgot/reset password, Google challenge and callback `/signin-google`. Only local return URLs are followed. Tests PASS.

### Task 4: Public pages and image storage

**Files:** Create `Services/Storage.cs`, `Controllers/{Home,Category,Template,Feedback}Controller.cs` and views; Test `StorageTests.cs`, `PublicPagesTests.cs`

**Interfaces — Produces:**
- `IFileStorage`: `Task<string> SaveAsync(Stream, string folder, string extension)`, `Task<byte[]?> ReadAsync(string key)`, `Task DeleteAsync(string key)`, `string Url(string key)`; `LocalFileStorage`, `R2FileStorage` (`DisablePayloadSigning = true`, `DisableDefaultChecksumValidation = true`)
- `ImageUpload.CheckAsync(IFormFile?) -> Task<(string? Extension, string? Error)>` checks size and file signature

- [x] **Step 1: Failing tests:** a text file renamed `.png` is refused; 2 MB + 1 byte is refused; `/`, `/Category/sinh-nhat`, `/Template/1`, `/Feedback` return 200; an unknown slug returns 404; a hidden template returns 404.
- [x] **Step 2:** Implement pages SC01–SC03 and SC08. Tests PASS.

### Task 5: Personalise and send a card

**Files:** Create `Services/{Mailer,CardEmail,CardService}.cs`, `Controllers/CardController.cs`, `Views/Card/Personalize.cshtml`; Test `CardTests.cs`

**Interfaces — Produces:**
- `IMailer.SendAsync(MimeMessage, CancellationToken)`; `SmtpMailer`, `OutboxMailer`
- `CardService.SendAsync(Card card, IEnumerable<string> recipients, string subject, CancellationToken) -> Task<(int Sent, int Failed)>`

- [x] **Step 1: Failing tests:** `One_transaction_per_recipient`, `One_failed_address_does_not_stop_the_others`, `Message_is_html_encoded_in_email`, `Template_image_is_embedded_in_email`.
- [x] **Step 2:** Implement SC06 (live preview), SC07 (modal To / Subject / Send) and SC20. Tests PASS.

### Task 6: Subscription, bank transfer and Stripe

**Files:** Create `Services/{SubscriptionService,PaymentService,StripeGateway}.cs`, `Controllers/{Subscribe,StripeWebhook}Controller.cs`, `Views/Subscribe/*`; Test `PaymentTests.cs`

**Interfaces — Produces:**
- `IStripeGateway`: `bool Enabled`, `CreateCheckoutAsync(Subscription, BillingPeriod, string baseUrl) -> Task<string>`, `GetPaidAsync(string sessionId) -> Task<PaidCheckout?>`, `ParseWebhook(string json, string signature) -> PaidCheckout?`
- `record PaidCheckout(string SessionId, string PaymentIntentId, int SubscriptionId, decimal Amount)`
- `PaymentService`: `NextPeriodAsync(int subId)`, `DeclareTransferAsync(int subId, string code)`, `ApproveAsync(int id, string adminId)`, `RejectAsync(int id, string adminId, string reason)`, `RecordStripeAsync(PaidCheckout)`. The transfer and review methods return `Task<string?>` (error text or null).
- `SubscriptionService`: `SaveAsync(...)`, `SetStatusAsync(int id, bool active, string note)`, `ExpireOverdueAsync()`

- [x] **Step 1: Failing tests:** `Stripe_payment_recorded_once_when_reported_twice`, `Stripe_payment_activates_until_end_of_month`, `Stripe_payment_replaces_pending_transfer`, `Late_approval_of_past_month_does_not_activate`, `Approval_is_refused_when_user_has_another_open_package`, `Nine_recipients_are_refused`.
- [x] **Step 2:** Implement SC09, SC10 and `/stripe/webhook` (`checkout.session.completed`). Tests PASS.

### Task 7: Daily cards

**Files:** Create `Services/{DailyCardRunner,DailyCardJob}.cs`; Test `DailyCardTests.cs`

**Interfaces — Produces:** `DailyCardRunner.RunAsync(CancellationToken) -> Task<int>` (packages processed); `DailyCardJob` runs it every 15 minutes.

- [x] **Step 1: Failing tests:** `Sends_once_per_day`, `Waits_until_send_time`, `Selected_mode_rotates_and_skips_hidden_templates`, `Expired_package_is_deactivated_and_not_sent`, `Package_claimed_before_crash_is_not_sent_again`.
- [x] **Step 2:** Save `LastSentDate` before the first email goes out. Tests PASS.

### Task 8: Admin and reports

**Files:** Create `Areas/Admin/Controllers/*`, `Areas/Admin/Views/*`, `Services/ReportService.cs`; Test `AdminTests.cs`

**Interfaces — Produces:** `ReportService.BuildAsync(DateOnly from, DateOnly to) -> Task<DailyReport>`

- [x] **Step 1: Failing tests:** guest and User are refused at every `/Admin` page; Admin gets 200 on SC11–SC19; `Used_template_cannot_be_deleted`; `Locking_user_stops_package`; `Report_groups_by_Vietnam_day` (17:30 UTC counts for the next day).
- [x] **Step 2:** Implement SC11–SC19. CSV export is UTF-8 with BOM and neutralises cells that start with `= + - @`. Tests PASS.

### Task 9: Run, check, document

- [x] Run the app against `EGreetingsDb`; walk through register → send card → subscribe → approve → daily card → report in a browser at 1280 px and 375 px.
- [x] Generate `database/EGreetingsDb.sql`; write `README.md` (install, keys, accounts) in Vietnamese and English.
- [x] Rebuild both SRS files with real screenshots.
