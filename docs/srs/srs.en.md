# 1. Introduction
## 1.1 Problem Definition
Many people want to send wishes for a birthday, a wedding or a holiday, but live far away or have no time to buy and post a paper card. E-Greetings is a website that solves this: the user picks a card template for the occasion, adds a message, a photo or a YouTube video, and the system emails the card to the recipient.

People who send cards often can subscribe to a paid monthly package. The system then sends a card every day to their list of email addresses. The Admin manages templates, users and payments, and reads a daily report.

This document is for the development team and the instructor, to check against while coding, testing and accepting the product.
## 1.2 Scope
**In scope**
- Public pages: home, cards by occasion (Birthday, Wedding, New Year, Festivals…), Subscribe, Feedback, Login, Register.
- Accounts: sign in with email or Google, reset a password by email.
- User: personalise a card, preview it, send it from the To / Subject / Send window.
- Paid monthly Subscribe package: at least 10 recipients, one card a day, in 2 modes (the system picks a template by occasion, or follows a list the user chose).
- Package payment by bank transfer with a QR code (confirmed automatically by SePay when the money arrives; approved by the Admin when SePay is not set up).
- Admin: manage categories, templates, users, feedback, transactions, payments and the daily report.
- Image storage on Cloudflare R2 or on the server disk.

**Out of scope**
- Automatic renewal and recurring charges.
- Video upload. A video is only a YouTube link.
- Mobile app, multi-language interface, drag-and-drop card designer.
## 1.3 Team
| Code | Member | Role | Sections |
| TV1 | Nguyễn Duy Tân | Leader, BA, core backend | 1–5, 10, 13 |
| TV2 | Phạm Thanh Nhân | Database, Admin module, test lead | 6–8, 12 |
| TV3 | Phan Thị Phương Trúc | User interface, User module | 9 |
## 1.4 Terms
| Term | Meaning |
| Category | An occasion for sending cards: Birthday, Wedding, New Year… |
| Template | Background image and default message published by the Admin |
| Card | A personalised template: message, photo, YouTube link |
| Transaction | One card sent to one email address, with time and result |
| Subscribe package | Paid monthly service that sends a card every day to a list of emails |
| Payment | The fee for one month: a bank transfer, confirmed by SePay or approved by the Admin |
| Payment code (PayCode) | A code of EG + 8 characters that the User writes in the transfer note, so the system can recognise the money |
| Scheduler | Background task in the application; runs every 15 minutes to send cards and stop expired packages |
| Webhook | A call from SePay telling the application that money was collected |
## 1.5 Actors
| Actor | Description | Type |
| Guest | Not signed in: views cards, registers, sends feedback | Primary |
| User | Has an account: sends cards, subscribes and manages the package | Primary |
| Admin | Manages content, users, payments and reports | Primary |
| Scheduler | Sends daily cards, stops expired packages | Secondary (system) |
| Email service (Gmail SMTP) | Delivers email to recipients | Secondary (external) |
| Google | Confirms identity at sign-in | Secondary (external) |
| SePay | Watches the bank account and reports incoming transfers | Secondary (external) |
## 1.6 Assumptions and constraints
- The brief says a Guest can subscribe, and also that an account is required. The team decided: a Guest who clicks Subscribe is sent to sign in or register, then returns to the package form.
- The fee is 50,000 VND per calendar month and can be changed in `appsettings.json`. Subscribing mid-month still costs the full month. One month can be paid in advance.
- If no payment for the next month is approved by the last day of the month, the package stops by itself.
- SePay can link a personal bank account; no business registration is needed. Its free plan allows about 50 transactions a month, enough for the demo. Selling for real still requires business registration and tax declaration under Vietnamese law.
- Uploaded images: JPG or PNG, up to 2 MB. Video: a valid YouTube link.
- Email goes through Gmail SMTP with an App Password. A free Gmail account is limited to about 500 emails a day, enough for the demo.
- The scheduler lives inside the application, so the application must be running for daily cards to be sent.
- Google, SePay, R2 and Gmail are all optional. If a key is missing, that part is hidden or replaced by a local alternative (section 13.2).
# 2. Use Case Diagram
The system has 22 use cases for 7 actors. A User inherits every use case of a Guest. The tables below are enough to redraw the diagram in StarUML, draw.io or Visio.
## 2.1 Specification for redrawing
The system boundary, named “E-Greetings”, is in the middle. Primary actors (Guest, User, Admin) are on the left, secondary actors on the right. Each use case is an ellipse with its code and name.
| Actor | Directly associated use cases |
| Guest | UC01, UC03, UC04, UC07 |
| User | UC02, UC05, UC06, UC08, UC09, UC10, UC21, UC22 |
| Admin | UC02, UC11, UC12, UC13, UC14, UC15, UC16, UC17, UC18, UC22 |
| Scheduler | UC19, UC20 |
| Email service | UC06, UC19, UC22 |
| Google | UC21 |
| SePay | UC10 |

| From | Relationship | To | Meaning |
| User | Generalisation (hollow triangle) | Guest | A User can do everything a Guest can |
| UC06 Send card | «include» | UC05 Personalise card | A card is always personalised before sending |
| UC04 View template details | «extend» | UC03 Browse cards by occasion | Only when a template is clicked |
| UC08 Subscribe | «include» | UC10 Pay for a month | Subscribing includes the first month’s payment |
| UC15 Review payments | «include» | UC16 Turn package on / off | Approval activates the package |
| UC21 Sign in with Google | «extend» | UC02 Sign in | Another way to sign in |
| UC22 Reset password | «extend» | UC02 Sign in | Only when the password is forgotten |

All User and Admin use cases require sign-in. This is a precondition (section 3) and is not drawn as «include» UC02, to keep the diagram clean.
## 2.2 Diagram
![Use case diagram: 7 actors, 22 use cases](en-usecase)
# 3. Use Case Specifications
The 11 most important use cases are specified in detail. The others are simple view or add, edit, delete actions, covered by the table below. The Demo column shows whether the use case is presented at demo 1 (03/12) or demo 2 (10/12).
## 3.1 Use case list
| Code | Name | Actors | Short description | Demo |
| UC01 | Register account | Guest | Create an account with name, email and password | 1 |
| UC02 | Sign in / Sign out | User, Admin | Sign in with email and password, redirect by role | 1 |
| UC03 | Browse cards by occasion | Guest, User | Templates by category, paging, search by title | 1 |
| UC04 | View template details | Guest, User | Large image, default message, “Use this template” button | 1 |
| UC05 | Personalise card | User | Edit the message, add a photo and a YouTube link, live preview | 1 |
| UC06 | Send card | User, Email service | To / Subject / Send window, send email, save transactions | 1 |
| UC07 | Send feedback | Guest, User | Form with name, email, content | 2 |
| UC08 | Subscribe to a package | User | Enter at least 10 emails, choose the template mode, shared message and sending time | 2 |
| UC09 | Manage my package | User | View status and end date, edit recipients and templates, payment history | 2 |
| UC10 | Pay for a month | User, SePay | Transfer with a QR code, or declare a bank transfer | 2 |
| UC11 | Manage categories | Admin | Add, edit, hide occasion categories | 1 |
| UC12 | Manage templates | Admin | Add, edit, hide, delete templates, upload images | 1 |
| UC13 | View feedback | Admin | Feedback list, mark as read | 2 |
| UC14 | View transactions | Admin | Filter by date, sender, status, source | 2 |
| UC15 | Review payments | Admin | Approve or reject declared transfers | 2 |
| UC16 | Turn package on / off | Admin | Turn a package on or off by hand, with a reason | 2 |
| UC17 | Manage users | Admin | View the list, lock or unlock accounts | 2 |
| UC18 | View daily report | Admin | Cards sent by day and category, approved package revenue | 2 |
| UC19 | Send daily cards | Scheduler, Email service | Send a card to the email list of every active package | 2 |
| UC20 | Stop expired packages | Scheduler | Stop packages whose end date is before today | 2 |
| UC21 | Sign in with Google | User, Google | Sign in or create an account with a Google account | 2 |
| UC22 | Reset password | User, Admin, Email service | Get a link by email to set a new password | 2 |
## 3.2 UC01 – Register account
- **Actor:** Guest
- **Precondition:** not signed in.
- **Postcondition:** an active account with the User role exists and is signed in.

**Main flow**
1. The Guest clicks “Register” in the menu.
1. The system shows a form: full name, email, phone (optional), password, repeat password.
1. The Guest fills it in and clicks “Register”.
1. The system checks the data.
1. The system creates the account with the User role, signs it in and returns to the previous page (home by default).

**Exceptions**
- 4a. The email already exists: error shown under the email field.
- 4b. The password has fewer than 8 characters, lacks a letter or a digit, or does not match: error shown, entered fields are kept.
## 3.3 UC02 – Sign in / Sign out
- **Actors:** User, Admin
- **Precondition:** has an account.
- **Postcondition:** a session with the User or Admin role exists.

**Main flow**
1. The actor clicks “Sign in”.
1. The system shows a form: email, password, “Remember me”, the “Sign in with Google” button (when configured) and the “Forgot password” link.
1. The actor fills it in and clicks “Sign in”.
1. The system authenticates.
1. The Admin is sent to the admin area. The User returns to the previous page.
1. On “Sign out”, the system ends the session and returns to the home page.

**Exceptions**
- 4a. Wrong email or password: one message for both cases.
- 4b. Account locked by the Admin: the user is told the account is locked and to contact the administrator.
- 4c. 5 wrong attempts in a row: sign-in is blocked for 5 minutes.
## 3.4 UC05 – Personalise card
- **Actor:** User
- **Precondition:** signed in. The template is visible.
- **Postcondition:** a previewed card is ready to send.

**Main flow**
1. The User clicks “Use this template” on the template page.
1. The system opens the editor: template image, message box filled with the default message.
1. The User edits the message (up to 1000 characters), and may upload one photo and paste one YouTube link.
1. The preview changes while typing: template image, message, attached photo, video.
1. The User clicks “Send” (goes to UC06).

**Exceptions**
- 1a. Not signed in: go to UC02, then return to the chosen template.
- 3a. The file is not a real JPG/PNG or is larger than 2 MB: error shown.
- 3b. The link is not a YouTube link: error shown.
- 5a. The image store (R2) cannot save the photo: the form stays filled in, an error appears next to the photo field and no email is sent; the User tries again or sends without the photo.
## 3.5 UC06 – Send card
- **Actors:** User, Email service
- **Precondition:** a personalised card exists (UC05).
- **Postcondition:** 1 card and 1 transaction per recipient are saved. The email has been handed to Gmail SMTP.

**Main flow**
1. The User clicks “Send” on the link beside the card or the button below it.
1. The system opens a window with To, Subject and a Send button.
1. The User enters the recipients (up to 10 addresses, separated by commas) and the subject.
1. The User clicks “Send”.
1. The system saves the card, builds the HTML email and sends it to each recipient.
1. The system saves the transactions (recipient, subject, time, status) and reports how many were sent.

**Exceptions**
- 3a. An address is invalid or there are more than 10: error shown, nothing is sent.
- 5a. Sending to one recipient fails: that transaction is saved as Failed with the error, the others are still sent, and the final message shows how many succeeded and failed.
## 3.6 UC08 – Subscribe to a package
- **Actor:** User
- **Precondition:** signed in. No package is waiting for approval or active.
- **Postcondition:** 1 package exists. It waits for payment, and becomes active when the money arrives (SePay) or the Admin approves.

**Main flow**
1. The User clicks “Subscribe” in the menu.
1. The system shows the fee, the bank details and the form.
1. The User enters the recipient list, one email per line, at least 10.
1. The User chooses the template mode: “Automatic by occasion” or “From the list I choose” (at least 1 template).
1. The User enters the shared message (up to 500 characters) and the daily sending time (05:00–22:00, default 08:00).
1. The User clicks “Subscribe”.
1. The system checks and saves the package, then continues to the payment for the first month (UC10).

**Exceptions**
- 1a. Guest not signed in: go to sign in or register, then return to the package form.
- 1b. A package is already waiting or active: go to “My package” (UC09).
- 3a. Fewer than 10 valid emails, or an invalid or duplicate email: error naming the wrong line.
- 4a. “From the list I choose” with no template chosen: error shown.
## 3.7 UC10 – Pay for a month
- **Actors:** User, SePay
- **Precondition:** a package is waiting or active. The next month is not paid yet.
- **Postcondition:** 1 payment exists for the first unpaid month.

**Main flow: bank transfer with a QR code (SePay)**
1. The User clicks “Pay”.
1. The system creates a Pending payment with a new payment code (for example EG7KQ2M9XA) and shows a QR code holding the account number, the amount and that code as the transfer note.
1. The User scans the code in a banking app and sends the money.
1. SePay sees the money arrive and calls the webhook `/sepay/webhook` with the API key.
1. The system finds the payment code in the transfer note, checks the amount, marks the payment Approved and activates the package (algorithm 10.4).
1. The “My package” page asks the server every 5 seconds and reloads itself once the package is active.

**Alternative flow: SePay not set up**
- 1a. The User makes the transfer outside the system, then enters the bank transfer code.
- 1b. The system saves the payment as Pending, with the configured fee as the amount. The Admin reviews it in UC15.

**Exceptions**
- A transfer is already pending: no second declaration is allowed.
- 5a. Too little money, a wrong note, or money sent to another account: the payment stays Pending; the system writes a log entry so the Admin can check and approve by hand in UC15.
- 5b. SePay reports the same transaction several times: it is recorded once.
- 5c. The money arrives after the Admin rejected the payment, or arrives in the next month: it is still recorded for the first unpaid month.
## 3.8 UC12 – Manage templates
- **Actor:** Admin
- **Precondition:** signed in as Admin. At least 1 category exists.
- **Postcondition:** the template is added, edited, hidden/shown or deleted. Public pages show active templates only.

**Main flow**
1. The Admin opens “Templates”.
1. The system shows a list with thumbnails, a category filter and a title search.
1. Add: the Admin enters a title, chooses a category, uploads an image (JPG/PNG, up to 2 MB), enters the default message and clicks “Save”.
1. Edit: the Admin changes the data (the image may stay the same) and clicks “Save”.
1. Hide/show: the Admin changes the template status.
1. Delete: the Admin clicks “Delete” and confirms.

**Exceptions**
- 3a. Title, category or image missing; image invalid or over 2 MB: error at the field.
- 3b. The image store (R2) cannot save the image: the form stays filled in, an error appears at the image field and the template is not changed.
- 6a. The template is used by a card or a package: deletion is refused, hiding is suggested.
## 3.9 UC15 – Review payments
- **Actor:** Admin
- **Precondition:** signed in as Admin. A transfer is pending (SePay is not set up, or SePay could not match the money).
- **Postcondition:** the payment is Approved or Rejected. If Approved and the month is not over, the package runs to the end of that month.

**Main flow**
1. The Admin opens “Payments”.
1. The system lists: user, month, amount, transfer code, declaration date.
1. The Admin checks the bank statement (outside the system).
1. The Admin clicks “Approve”.
1. The system saves the status, reviewer and time, and activates the package (UC16).

**Exceptions**
- 4a. The Admin clicks “Reject” and enters a reason: the package status does not change. The User sees the reason in “My package” and declares again.
- 4b. The month is already over: the payment is approved but the package is not activated.
- 4c. The owner is locked or already has another open package: approval is refused with the reason.
## 3.10 UC19 – Send daily cards
- **Actors:** Scheduler, Email service
- **Trigger:** the scheduler checks every 15 minutes.
- **Precondition:** the application is running.
- **Postcondition:** each package due is sent at most once a day. Each recipient has 1 transaction with the source “Subscription”.

**Main flow**
1. The scheduler takes the packages that are active, not expired, past their sending time and not yet sent today.
1. The system picks a template for each package (algorithm in section 10.2).
1. The system saves the package’s sending date, then creates a card from the template and the shared message.
1. The system emails each recipient and saves the transactions.

**Exceptions**
- 1a. The package is past its end date: nothing is sent, UC20 stops it.
- 4a. Sending to one email fails: that transaction is saved as Failed with the error, the others continue.
- 4b. The application stops halfway: the package is not sent again that day, so nobody gets two cards.
## 3.11 UC21 – Sign in with Google
- **Actors:** User, Google
- **Precondition:** the application has Google keys.
- **Postcondition:** signed in. The first time, an account with the User role is created.

**Main flow**
1. The User clicks “Sign in with Google”.
1. Google confirms the identity and returns the name and email.
1. The system looks for the account by Google identity or by email. If there is none, it creates one.
1. The system signs the User in and returns to the previous page.

**Exceptions**
- 2a. The User cancels on Google’s page: back to the sign-in page.
- 3a. The email has an account that was never confirmed: the old password is removed when linking, in case someone else registered with this email.
- 4a. The account is locked by the Admin: access is refused.
## 3.12 UC22 – Reset password
- **Actors:** User, Admin, Email service
- **Precondition:** has an account.
- **Postcondition:** the new password works.

**Main flow**
1. The User clicks “Forgot password” and enters the email.
1. The system sends an email with a reset link.
1. The User opens the link and enters the new password twice.
1. The system changes the password.

**Exceptions**
- 2a. No account has this email: the same message is shown, so strangers cannot find out who is registered.
- 4a. The link has expired or was used: error shown, a new link is needed.
# 4. Functional Requirements
There are 31 functional requirements, each linked to a use case for testing. “Must” is required at submission, “Should” is an addition.
| Code | Module | Requirement | UC | Priority |
| FR-01 | Public | Home page with header (logo, menu), banner, featured templates per category, footer (contact, links) | UC03 | Must |
| FR-02 | Public | Menu with HOME, occasion categories (from the database), SUBSCRIBE, FEEDBACK, LOGIN, Register; after sign-in, the name and Sign out | – | Must |
| FR-03 | Public | Templates by category, 12 per page, search by title, active templates only | UC03 | Must |
| FR-04 | Public | Template page: large image, default message, “Use this template” button | UC04 | Must |
| FR-05 | Account | Register with a unique email and a password of at least 8 characters with letters and digits | UC01 | Must |
| FR-06 | Account | Sign in with email and password, remember me, 5-minute block after 5 wrong attempts, Admin / User roles | UC02 | Must |
| FR-07 | Sending | Personalise: message up to 1000 characters, 1 JPG/PNG photo up to 2 MB, 1 YouTube link, preview before sending | UC05 | Must |
| FR-08 | Sending | Send link beside the card and button below it, opening a window with To, Subject, Send | UC06 | Must |
| FR-09 | Sending | Send HTML email to up to 10 recipients at a time; save the card and 1 transaction per recipient | UC06 | Must |
| FR-10 | Sending | The card email shows the template image, message and photo; a video appears as a thumbnail that opens YouTube | UC06, UC19 | Must |
| FR-11 | Feedback | Feedback form: name, email, content up to 2000 characters; name and email filled in when signed in | UC07 | Must |
| FR-12 | Subscribe | Subscribe: at least 10 valid, distinct emails; 1 of 2 template modes; shared message; sending time | UC08 | Must |
| FR-13 | Subscribe | Each user has at most 1 package waiting or active | UC08 | Must |
| FR-14 | Subscribe | Declare a monthly transfer: enter the transfer code; the system sets the month and the amount | UC10 | Must |
| FR-15 | Subscribe | “My package” page: status, end date, recipients, chosen templates, payment history, rejection reason | UC09 | Must |
| FR-16 | Subscribe | Send automatically at most once per package per day, at the chosen time | UC19 | Must |
| FR-17 | Subscribe | Stop a package automatically after its end date | UC20 | Must |
| FR-18 | Admin | Dashboard: number of users, cards sent today, pending payments, unread feedback | – | Should |
| FR-19 | Admin | Add, edit, hide categories: name, description, occasion date (day/month, may be empty), display order | UC11 | Must |
| FR-20 | Admin | Add, edit, hide, delete templates; a used template cannot be deleted | UC12 | Must |
| FR-21 | Admin | View feedback, filter unread, mark as read | UC13 | Must |
| FR-22 | Admin | View transactions: time, sender, recipient, template, source, status; filter by date, status, source; search by email | UC14 | Must |
| FR-23 | Admin | Approve or reject payments, saving reviewer, time and reason | UC15 | Must |
| FR-24 | Admin | Turn a package on or off by hand with a reason; a package turned on by hand runs to the end of the month | UC16 | Must |
| FR-25 | Admin | User list, search, lock or unlock; a locked account cannot sign in and its package is stopped | UC17 | Must |
| FR-26 | Admin | Report by date range: cards per day (sent, failed, source), by category, total approved revenue; CSV export | UC18 | Must |
| FR-27 | Common | Validation in the browser (jQuery Validation) and on the server (DataAnnotations) for every form, errors beside the field | – | Must |
| FR-28 | Account | Sign in or create an account with Google | UC21 | Should |
| FR-29 | Account | Reset the password with a link sent by email | UC22 | Should |
| FR-31 | Common | Store images on Cloudflare R2; on the server disk when not configured | UC05, UC12 | Should |
| FR-32 | Subscribe | Bank transfer with a QR code and its own payment code; when SePay reports the money, the payment is approved and the package starts without the Admin | UC10 | Should |
# 5. Non-functional Requirements
Each requirement has a measurable criterion for the week 4 test check list.
| Code | Group | Requirement |
| NFR-01 | Performance | Public pages load in under 2 seconds with 100 templates on the demo machine; long lists are paged |
| NFR-02 | Performance | 1 card to 10 recipients is sent within 15 seconds; the scheduler handles 50 packages × 10 emails in one run |
| NFR-03 | Security | Passwords are hashed by ASP.NET Core Identity, never stored in plain text |
| NFR-04 | Security | /Admin is for the Admin role only; every POST form has an anti-forgery token; user input is encoded on display (prevents XSS) |
| NFR-05 | Security | Google, SePay, R2 and Gmail keys are kept in User Secrets, not in the source code |
| NFR-06 | Security | Uploads: JPG/PNG only, both extension and file content are checked, up to 2 MB, random name before saving |
| NFR-07 | Usability | Responsive from 360 px to 1920 px; at most 5 steps from the home page to a sent card; error messages in Vietnamese beside the field |
| NFR-08 | Compatibility | Works on the latest Chrome, Edge and Firefox |
| NFR-09 | Reliability | One failed email does not affect the others; every send has a transaction record; system errors are logged to file |
| NFR-10 | Data | Time is stored in UTC and shown in Vietnam time (UTC+7); money is stored as decimal, in VND |
| NFR-11 | Maintainability | MVC with a service layer; every code block has comments; C# naming conventions |
| NFR-12 | Deployment | Runs on Windows 10/11 with the .NET 10 SDK and SQL Server 2019 or later; the database is created on first run, or from the SQL script supplied |
| NFR-13 | Security | The SePay webhook requires the right API key; the system never receives or stores card details or bank passwords |
# 6. Data Flow Diagrams (DFD)
The DFDs use Yourdon/DeMarco notation: external entities are rectangles, processes are rounded rectangles, data stores are two horizontal lines with codes D1…D9, data flows are labelled arrows.
## 6.1 Elements
| Type | Codes and names |
| External entities | E1 Guest · E2 User · E3 Admin · E4 Email service (Gmail SMTP) · E5 Card recipient · E6 Google · E7 SePay |
| Processes | 1.0 Manage accounts · 2.0 Manage and show templates · 3.0 Personalise and send cards · 4.0 Packages and payments · 5.0 Send daily cards · 6.0 Handle feedback · 7.0 Transactions and reports |
| Data stores | D1 Users · D2 Categories · D3 Templates · D4 Cards · D5 Transactions · D6 Subscriptions (with recipients and chosen templates) · D7 Payments · D8 Feedback · D9 Image store (R2 or disk) |
In the level 1 diagram, each process has its own row so that lines do not cross, which means an entity or a store can appear several times. An arrow from a store to a process is a read, from a process to a store is a write. When redrawing it the traditional way, put D3 and D5 in the middle because many processes share them.

No person triggers process 5.0: the scheduler calls it every 15 minutes.
## 6.2 Level 0 – Context diagram
![DFD level 0: one process, 7 external entities](en-dfd0)
| From | To | Data flow |
| Guest | System | Registration data; request to view cards; feedback |
| System | Guest | Categories and templates |
| User | System | Credentials; card content and recipients; package data; payment declaration; feedback |
| System | User | Card preview; sending result; package and payment status |
| Admin | System | Categories, templates; approval decisions; locking users, turning packages on/off |
| System | Admin | Feedback; transactions; daily report |
| Google | System, both ways | Sign-in request; verified profile |
| SePay | System | Incoming transfers (amount, transfer note) |
| Email service | System, both ways | Card email, password reset email; sending result |
| Email service | Recipient | Card email |
## 6.3 Level 1
![DFD level 1: 7 processes, 9 data stores](en-dfd1)
# 7. ERD
The model has 10 business entities, drawn in Crow’s Foot notation. User and Role use the built-in tables of ASP.NET Core Identity. The ERD is a logical model with entities, main attributes and relationships only. All columns, data types and constraints are in section 8.
## 7.1 Diagram
![ERD: 10 entities, Crow’s Foot notation](en-erd)
## 7.2 Entities and main attributes
| Entity | Table | Main attributes |
| User | AspNetUsers | Id (PK), FullName, Email, PhoneNumber, IsActive, CreatedAt |
| Role | AspNetRoles | Id (PK), Name (Admin, User) |
| Category | Categories | CategoryId (PK), Name, Slug, EventDay, EventMonth, DisplayOrder, IsActive |
| Template | Templates | TemplateId (PK), CategoryId (FK), Title, ImagePath, DefaultMessage, IsActive, CreatedById (FK) |
| Card | Cards | CardId (PK), TemplateId (FK), SenderId (FK), SubscriptionId (FK, null), Message, PhotoPath, YoutubeUrl |
| Transaction | CardTransactions | TransactionId (PK), CardId (FK), RecipientEmail, Subject, SentAt, Status |
| Subscription | Subscriptions | SubscriptionId (PK), UserId (FK), Mode, Message, SendTime, Status, StartDate, EndDate, LastSentDate |
| Recipient | SubscriptionRecipients | RecipientId (PK), SubscriptionId (FK), Email |
| Payment | Payments | PaymentId (PK), SubscriptionId (FK), PeriodStart, PeriodEnd, Amount, Provider, Status, ReviewedById (FK) |
| Feedback | Feedbacks | FeedbackId (PK), UserId (FK, null), FullName, Email, Content, IsRead |

Two join tables are not entities of their own: AspNetUserRoles (User – Role) and SubscriptionTemplates (Subscription – Template).
## 7.3 Relationships
| Entity A | Cardinality | Entity B | Foreign key / join table | Meaning |
| User | N – N | Role | AspNetUserRoles | Each account has the Admin or User role |
| Category | 1 – N | Template | Templates.CategoryId | Each template belongs to exactly 1 category |
| Template | 1 – N | Card | Cards.TemplateId | Each card is made from 1 template |
| User | 1 – N | Card | Cards.SenderId | The sender |
| Card | 1 – N | Transaction | CardTransactions.CardId | Each recipient is 1 transaction |
| User | 1 – N | Subscription | Subscriptions.UserId | At most 1 open package at a time |
| Subscription | 1 – N (at least 10) | Recipient | SubscriptionRecipients. SubscriptionId | Daily card recipients |
| Subscription | N – N | Template | SubscriptionTemplates | Chosen templates, used in Selected mode only |
| Subscription | 1 – N | Payment | Payments.SubscriptionId | One payment per month |
| Subscription | 0..1 – N | Card | Cards.SubscriptionId | Null means sent by hand |
| User (Admin) | 0..1 – N | Payment | Payments.ReviewedById | Reviewer; null when SePay approves |
| User | 0..1 – N | Feedback | Feedbacks.UserId | Null when sent by a Guest |
| User (Admin) | 0..1 – N | Template | Templates.CreatedById | Null for built-in templates |
# 8. Database Design
The database is EGreetingsDb on SQL Server, created with EF Core Code First. Conventions: primary keys are auto-increment int (except Identity tables); time is datetime2 in UTC; statuses are varchar with a CHECK constraint; deletes are Restrict by default, only the two child tables of a package use Cascade.
## 8.1 Database diagram
Unlike the ERD in section 7, this is the physical model: table and column names as in SQL Server, with data types, primary keys and foreign keys. A ? after the type means null is allowed.
![Database diagram: 13 tables, 16 foreign keys](en-db)
## 8.2 AspNetUsers (User)
Identity table, extended by the `AppUser` class. Only the columns used by the business are listed; the other standard columns (UserName, LockoutEnd, AccessFailedCount…) are unchanged.
[[db:AspNetUsers]]
AspNetRoles has 2 rows: Admin, User. AspNetUserRoles (UserId, RoleId) is the join table. AspNetUserLogins stores the link to a Google account.
## 8.3 Categories
[[db:Categories]]
## 8.4 Templates
[[db:Templates]]
Index: (CategoryId, IsActive).
## 8.5 Cards
[[db:Cards]]
## 8.6 CardTransactions
[[db:CardTransactions]]
Index: SentAt, used by the daily report.
## 8.7 Subscriptions
[[db:Subscriptions]]
Filtered unique index on UserId where Status is Pending or Active, which enforces FR-13.
## 8.8 SubscriptionRecipients
[[db:SubscriptionRecipients]]
The pair (SubscriptionId, Email) is unique. The minimum of 10 emails is checked by the application when a package is saved.
## 8.9 SubscriptionTemplates
[[db:SubscriptionTemplates]]
## 8.10 Payments
[[db:Payments]]
Three filtered unique indexes: (SubscriptionId, PeriodStart) for payments that are not rejected, so each month has only 1 valid payment; SepayId, so one payment is never recorded twice; and PayCode, so two payments never share a payment code.
## 8.11 Feedbacks
[[db:Feedbacks]]
## 8.12 Initial data
- 1 Admin account. The password comes from User Secrets or is generated on the first run; it is never in the code.
- 6 categories: Birthday, Wedding, New Year (1/1), Christmas (25/12), Vietnamese Women’s Day (20/10), Vietnamese Teachers’ Day (20/11).
- 24 templates, 4 per category.
## 8.13 DBML for redrawing
Paste the code below, or the file `docs/srs/EGreetingsDb.dbml`, into dbdiagram.io to get a drag-and-drop diagram that exports to PNG, PDF or a SQL Server script.
[[dbml]]
# 9. Interface Design
There are 22 screens: 12 for the public and User parts, 9 for the Admin, 1 email. The screenshots in section 9.3 were taken from the running application on 03/12/2026; SC09, SC10, SC16 and SC19 were taken again on 15/12/2026 with a made-up bank account. The Google button on the Sign in and Register screens only appears when the Google keys are set, so it is not in the pictures. The interface is in Vietnamese.
## 9.1 Screen list
| Code | Screen | Used by | Path | Main elements | UC |
| SC01 | Home | Everyone | / | Header, banner, 4 templates per category, footer | UC03 |
| SC02 | Cards by occasion | Everyone | /Category/{slug} | Search, grid of 12 templates, paging | UC03 |
| SC03 | Template details | Everyone | /Template/{id} | Large image, message, “Use this template”, same-category templates | UC04 |
| SC04 | Register | Guest | /Account/Register | Name, email, phone, password | UC01 |
| SC05 | Sign in | Guest | /Account/Login | Email, password, remember me, Google button, forgot password | UC02, UC21 |
| SC06 | Personalise card | User | /Card/Personalize/{id} | Preview, message, photo, YouTube, two Send controls | UC05 |
| SC07 | Send window | User | on SC06 | To, Subject, Send, Cancel | UC06 |
| SC08 | Feedback | Everyone | /Feedback | Name, email, content | UC07 |
| SC09 | Subscribe | User | /Subscribe | Fee, email box with counter, template mode, sending time, payment details | UC08, UC10 |
| SC10 | My package | User | /Subscribe/My | Status, end date, emails, templates, payment history | UC09, UC10 |
| SC11 | Admin – Dashboard | Admin | /Admin | 4 figures, latest pending payments | – |
| SC12 | Admin – Categories | Admin | /Admin/Categories | Category table, add and edit form | UC11 |
| SC13 | Admin – Templates | Admin | /Admin/Templates | Filter, search, table with thumbnails, Add / Edit / Hide / Delete | UC12 |
| SC14 | Admin – Feedback | Admin | /Admin/Feedbacks | Feedback table, unread filter | UC13 |
| SC15 | Admin – Transactions | Admin | /Admin/Transactions | Filter by date, status, source; email search | UC14 |
| SC16 | Admin – Payments | Admin | /Admin/Payments | Pending / Processed, Approve / Reject | UC15 |
| SC17 | Admin – Packages | Admin | /Admin/Subscriptions | Package table, recipients, on/off with reason | UC16 |
| SC18 | Admin – Users | Admin | /Admin/Users | User table, search, lock/unlock | UC17 |
| SC19 | Admin – Report | Admin | /Admin/Reports | Date range, by day, by category, revenue, CSV | UC18 |
| SC20 | Card email | Recipient | (HTML email) | Template image, message, photo, YouTube thumbnail | UC06, UC19 |
| SC21 | Forgot password | Guest | /Account/ForgotPassword | Email | UC22 |
| SC22 | Set new password | Guest | /Account/ResetPassword | New password, repeat | UC22 |
## 9.2 GUI Standards
- **Colours:** primary deep pink #C2185B (main buttons, links), accent yellow #FFC107, background #FFF8F5, text #212529. Success, warning and error colours follow Bootstrap 5.
- **Font:** Be Vietnam Pro. Body 16 px, H1 32 px, H2 24 px, H3 20 px.
- **Public layout:** content up to 1140 px wide, header fixed at the top, 3-column footer.
- **Admin layout:** 240 px menu on the left, top bar with the Admin name and Sign out.
- **Template card:** 3:4 image, one-line title, 8 px rounded corners.
- **Buttons:** one main button per screen; secondary buttons are outlined; Delete is red and always asks for confirmation.
- **Forms:** label above the field, red * on required fields, red error right under the field.
- **Notifications:** shown in the top right corner after each action.
- **Admin tables:** 20 rows per page, search above the table, actions in the last column.
- **Formats:** date and time dd/MM/yyyy HH:mm; money as 50.000 đ.
## 9.3 Screenshots
![SC01 Home](SC01)
![SC06 Personalise card](SC06)
![SC07 To / Subject / Send window](SC07)
![SC13 Admin – Templates](SC13)
![SC16 Admin – Payments](SC16)
![SC19 Admin – Report](SC19)
[[pair:SC02|SC02 Cards by occasion|SC03|SC03 Template details]]
[[pair:SC04|SC04 Register|SC05|SC05 Sign in]]
[[pair:SC08|SC08 Feedback|SC10|SC10 My package]]
[[pair:SC11|SC11 Admin – Dashboard|SC12|SC12 Admin – Categories]]
[[pair:SC14|SC14 Admin – Feedback|SC15|SC15 Admin – Transactions]]
[[pair:SC17|SC17 Admin – Packages|SC18|SC18 Admin – Users]]
[[pair:SC09|SC09 Subscribe|SC20|SC20 Card email]]
# 10. Algorithms
The five most important pieces of logic, with the file that contains the code. Paths are relative to `src/EGreetings.Web`.
## 10.1 Sending daily cards
File `Services/DailyCards.cs`, class `DailyCardRunner`. Runs every 15 minutes.
1. Stop the packages whose end date is before today.
1. Take the packages that are active, past their sending time, and last sent before today.
1. For each package, pick a template (10.2). If there is none, skip the package.
1. Set the last sending date to today with one command that requires “not sent today”. If no row changes, another run already took this package, so skip it.
1. Create the card and send it to each email. An error in one package does not block the next.

Saving the date before sending means nobody gets two cards in a day, even if the application restarts halfway.
## 10.2 Picking a template for a package
Files `Services/DailyCards.cs` and `Domain/OccasionPicker.cs`.
1. Selected mode: take the next template in the chosen list, skip templates the Admin has hidden, and start again at the end.
1. Automatic mode, or no visible template left in the list: take a random template from a category whose occasion is within the next 7 days.
1. No occasion is near: take a random template among all visible ones.

An occasion that has passed this year counts for next year, so New Year cards are picked from 25/12. 29/2 becomes 28/2 in a common year.
## 10.3 Finding the month to pay
File `Domain/BillingPeriod.cs`.
1. Start from the current month.
1. If that month has no approved payment, return it.
1. If it is paid, look at the next month. Once 1 month is paid in advance, no further payment is allowed.
## 10.4 Matching a SePay transfer
File `Services/PaymentService.cs`, method `RecordSepayAsync`. SePay may report a transaction several times, sometimes at the same moment.
1. Not incoming money, or money into an account other than the package account: ignore it.
1. If the SePay transaction ID is already in the database, stop.
1. Find every string of `EG` + 8 letters or digits in the note, ignoring case, because banks add words and change capitals. If no payment has that code, write a log entry and stop.
1. If the payment is already approved, stop. If the amount is less than the fee, leave it Pending and write a log entry.
1. Open a database transaction and find the first unpaid month. Mark the payment Approved for that month, only if it is not approved yet, so of several reports at the same moment only one wins. Activate the package.
1. Always answer `{"success": true}` once the data has been read, so SePay does not resend transactions that are not ours.
## 10.5 Splitting the email list
File `Domain/EmailList.cs`.
1. Split on line breaks, commas and semicolons; drop spaces and empty lines.
1. Each address must have the form `name@domain.tld`, with no display name.
1. Return the valid addresses without duplicates, and the wrong lines so the error points to the right place.
# 11. Project Plan
The project runs from 26/11 to 17/12/2026 with 4 milestones: documents (29/11), demo part 1 (03/12), full demo (10/12), submission (17/12).
## 11.1 Task Sheet
Status as of 15/12/2026: 33 of 35 tasks are done. All features were demonstrated on 10/12. On 15/12 the team dropped card payment through Stripe and finished testing, the documents and the packaging script. Three tasks were finished late: the Git repository (due 29/11), the bug list (due 10/12) and testing (due 13/12). Still to do: send STATUS email 2 (due 14/12) and submit on 17/12.
| # | Week | Task | Owner | Start | Due | Status |
[[tasks]]
## 11.2 Parts of the eProject report
The full report is `E-Greetings_ProjectReport_EN.docx`, which also contains the parts below.
| Required part | Where |
| Certificate of Completion | Project Report |
| Table of Contents | Start of this document |
| Problem Definition | Section 1.1 |
| Customer Requirement Specification | Sections 1–5 |
| Project Plan, Task Sheet | Section 11 |
| E-R Diagrams | Sections 7 and 8 |
| Algorithms | Section 10 |
| GUI Standards, Interface Design | Section 9 |
| Project Review and Monitoring Report | Project Report |
| Unit Testing Check List | Section 12 |
| Final Check List | Project Report |
# 12. Testing
There are 103 automated tests (xUnit), run against a real SQL Server with `dotnet test`. Run on 15/12/2026: 103 passed, 0 failed.
## 12.1 Unit Testing Check List
| Group | What is checked | Tests | Result |
| Email list | Splits addresses, reports wrong lines, refuses addresses with a display name | 4 | Passed |
| YouTube link | Accepts the valid forms, blocks fake links | 8 | Passed |
| Month, occasion date, slug | Unpaid month, occasions across New Year, 29/2, removing Vietnamese marks | 5 | Passed |
| Accounts | Password strength, creating and linking Google accounts | 6 | Passed |
| Database | Initial data, every template has its image, one open package per user | 3 | Passed |
| Sending cards | One failed email does not stop the others, the message is encoded, an unreadable image is saved as Failed | 3 | Passed |
| Payments | Approval, late approval, declaring twice, paying the next month early; SePay code matching, duplicate reports, too little money, late money, money after a rejection; refusal of 9 emails | 11 | Passed |
| Daily cards | On time, once a day, template rotation, expired packages, no visible template | 6 | Passed |
| Report, image upload | Groups by Vietnam day; accepts real images up to 2 MB only | 2 | Passed |
| SePay webhook, R2 | Right and wrong SePay key, signed image links, Account ID given as the ID or the full S3 address | 5 | Passed |
| Web pages | Public pages, 15 Admin pages open to the Admin only, forms without an anti-forgery token are refused, sending and subscribing flows, storage failures, extreme filter dates, line breaks in the subject, reset tokens kept out of the log, returning to the current page | 49 | Passed |
| Source code | Every method has a comment (one-line methods share the comment of their class) | 1 | Passed |
## 12.2 Manual tests
| Test | Result |
| Full flow on Edge: register, personalise, send, feedback, subscribe, Admin approval, report | Passed |
| Layout at 1280 px and 375 px | Passed |
| The scheduler sent 2 packages × 10 emails by itself (written to the outbox folder) | Passed |
| The script `database/EGreetingsDb.sql` creates a new database | Passed |
| Real Google sign-in (demo 10/12/2026) | Passed |
| QR bank transfer: code shown, simulated SePay report, page refreshes itself and the package is extended | Passed |
| Real 50,000 VND transfer through SePay, webhook over Cloudflare Tunnel: approved and package started automatically (demo 10/12/2026) | Passed |
| Image upload to the real Cloudflare R2: upload, read back, open signed link, delete (10/12/2026) | Passed |
| Real email through Gmail (demo 10/12/2026) | Passed |
| Chrome 159: 19 use cases in section 12.3, 110 checks, including 21 pages at 375 px | Passed |
| Firefox | Not tested |
## 12.3 Test cases by use case
[[include:testcases]]
## 12.4 Bug list
[[include:bugs]]
# 13. Setup and Configuration
## 13.1 Running the application
1. Install the .NET 10 SDK and SQL Server 2019 or later.
1. Open the project folder and run `dotnet run --project src/EGreetings.Web`.
1. Open `http://localhost:5248`. The database and sample data are created on the first run.
1. Find the Admin account in `src/EGreetings.Web/App_Data/admin-login.txt`.

Detailed steps, including how to get the keys for each service and how to back up the database, are in `E-Greetings_InstallationGuide_EN.docx`.
## 13.2 External services
| Service | Used for | Without keys |
| Google | Sign-in | The Google button is hidden |
| SePay | Confirming bank transfers automatically | The User enters the transfer code, the Admin approves by hand |
| Cloudflare R2 | Image storage | Images are saved in `wwwroot/uploads` |
| Gmail SMTP | Sending email | Emails are written to `App_Data/outbox` |
