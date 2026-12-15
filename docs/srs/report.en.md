# Certificate of Completion
This is to certify that the project **E-Greetings** (an e-card website, ASP.NET Core MVC and SQL Server) was carried out by the team below from 26/11/2026 to 17/12/2026.
| Name | Student ID | Role |
| Nguyễn Duy Tân | | Leader, BA, core backend |
| Phạm Thanh Nhân | | Database, Admin module, test lead |
| Phan Thị Phương Trúc | | User interface, User module |

| Item | Details |
| Centre | ............................................................ |
| Faculty | ............................................................ |
| Date | ............................................................ |
| Signature | ............................................................ |
[[toc]]
# Problem Definition
Numbered sections (such as 1.1 or 7.2) keep the numbers of the SRS document, so the two can be compared.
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
The project lasts 22 days, split into 4 weeks. Each week ends with a milestone that checks the progress.
| Week | Dates | Goal | Milestone |
| 1 | 26/11 – 29/11 | Analyse the brief, SRS, database and screen design | Documents, 29/11 |
| 2 | 30/11 – 03/12 | Accounts, public pages, personalising and sending cards | Demo part 1, 03/12 |
| 3 | 04/12 – 10/12 | Subscribe package, payments, daily cards, Admin module, report | Full demo, 10/12 |
| 4 | 11/12 – 17/12 | Testing, bug fixes, documents, packaging | Submission, 17/12 |
## Technology
| Part | Choice |
| Language and platform | C#, ASP.NET Core MVC (.NET 10), Entity Framework Core 10 |
| Database | SQL Server 2019 or later |
| User interface | Razor, Bootstrap 5, jQuery |
| Testing | xUnit, Chrome |
| External services | Gmail SMTP, Google, SePay, Cloudflare R2 |
| Source control | Git, GitHub |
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
| Week | Plan | Actual | Deviation | Action |
| 1 (26/11 – 29/11) | SRS, database design, screen design, Git repository | SRS submitted on time, 29/11 | No shared Git repository | GitHub repository created on 15/12, with the history split by part |
| 2 (30/11 – 03/12) | Accounts, public pages, sending cards, demo part 1 | Demo part 1 on time, 03/12 | None | – |
| 3 (04/12 – 10/12) | Subscribe package, payments, Admin module, full demo, bug list | All features done; demo on 10/12 with a real transfer, real Google sign-in and real Gmail. STATUS email 1 sent on 04/12 | Bugs raised at the demo were not written down | Everything tested again on 15/12 and a new bug list made |
| 4 (11/12 – 17/12) | Testing done by 13/12, STATUS email 2 on 14/12, documents, submission | By 15/12: Stripe removed, 10 bugs fixed, 103 tests passing, documents written | Testing 2 days late; STATUS email 2 not sent on time | Testing and documents done together on 15/12; the email is drafted and waiting to be sent |
## Changes to the plan
| Date | Change | Reason |
| 09/12 | SePay added to confirm transfers automatically | The Admin no longer checks every payment by hand |
| 15/12 | Card payment through Stripe removed | Bank transfer through SePay is enough, and there is one service less to set up and test |
## Lessons learned
- Create the Git repository on the first day, so the whole team works on one copy.
- Write bugs down during the demo. Without a record, nobody can check later whether they were fixed.
- Check libraries for known vulnerabilities before submission, not only at the start.
# Unit Testing Check List
[[include:srs#12]]
# Final Check List
## Requirements of the brief
| # | Requirement | Function | Checked by | Result |
| 1 | Templates grouped by occasion: birthday, wedding, new year… | FR-03 | TC03.1 | Passed |
| 2 | Home page with header, footer, navigation and sign-in links | FR-01, FR-02 | Full flow on Chrome | Passed |
| 3 | Menu with HOME, occasions, FESTIVALS, SUBSCRIBE, FEEDBACK, LOGIN, Register | FR-02 | Full flow on Chrome | Passed |
| 4 | The Admin adds and removes templates | FR-20 | TC12.1, TC12.3 | Passed |
| 5 | The Admin views feedback | FR-21 | TC13.1 | Passed |
| 6 | The Admin views all transactions: what, where, when | FR-22 | TC14.1 | Passed |
| 7 | Users must register before using the site | FR-05, FR-06 | TC01.1, TC02.1 | Passed |
| 8 | Personalise a card with a message, photo or video | FR-07, FR-10 | TC05.1 | Passed, video is a YouTube link |
| 9 | Send at the side link and below the card, opening a window with To, Subject, Send | FR-08 | TC06.1 | Passed, the window opens inside the page |
| 10 | Deliver the card by email | FR-09 | TC06.1, real email at the 10/12 demo | Passed |
| 11 | Daily card package with at least 10 emails | FR-12, FR-16 | TC08.1, TC08.2, TC19.1 | Passed |
| 12 | Guests can subscribe too, paying monthly | FR-12, FR-14 | TC08.1, TC10.1 | Passed, guests create an account first |
| 13 | The Admin checks payments | FR-23, FR-32 | TC15.1, TC15.2 | Passed, SePay confirms transfers with a matching code |
| 14 | The service stops when unpaid or after the last day of the month | FR-17 | TC20.1 | Passed |
| 15 | The Admin can stop a user’s package | FR-24 | TC16.1 | Passed |
| 16 | Daily transaction report | FR-26 | TC18.1 | Passed |
| 17 | Only the Admin updates the site’s dynamic data | NFR-04 | TC02.3, test of 15 Admin pages | Passed |
| 18 | Users send feedback | FR-11 | TC07.1 | Passed |
| 19 | Input fields accept only the right type of data | FR-27 | TC01.2, TC08.2, TC11.2, TC12.2 | Passed |
| 20 | Smooth navigation | NFR-01, NFR-07 | Page load times, 21 pages viewed at 375 px | Passed |
## Non-functional requirements
| Code | How it was checked | Result |
| NFR-01 | Measured on Chrome with 100 templates and no cache: 4 public pages, 5 loads each, slowest 0.37 seconds | Passed |
| NFR-02 | 10 emails through real Gmail took 11.0 and 12.3 seconds (10/12) | Passed for 10 recipients; a run of 50 packages was not measured |
| NFR-03 | Passwords are hashed by ASP.NET Core Identity | Passed |
| NFR-04 | Tests of 15 Admin pages, forms without an anti-forgery token, message encoding | Passed |
| NFR-05 | Git history scanned, no keys or bank account found | Passed |
| NFR-06 | TC05.2, image upload test | Passed |
| NFR-07 | 21 pages at 375 px without sideways scrolling; a card is sent in 5 steps | Passed at 375 px and 1280 px; not viewed at 360 px and 1920 px |
| NFR-08 | Chrome 159, Edge | Passed on Chrome and Edge; Firefox not tested |
| NFR-09 | TC06.3, storage failure tests | Passed |
| NFR-10 | Report test by Vietnam day | Passed |
| NFR-11 | Test that every method has a comment; one-line methods share the comment of their class | Passed |
| NFR-12 | Installed from a new copy by following the Installation Guide, Windows 11 | Passed; the test computer still has Runtime 10.0.12, not checked with 10.0.16 |
| NFR-13 | Webhook tests with right and wrong keys | Passed |
## Documents and deliverables
| Item | Status on 15/12/2026 |
| Source code with comments | Done |
| Database script and backup | Done |
| Project Report with all 13 parts | Done, the Certificate still needs details and signatures |
| SRS, User Guide, Installation Guide (Vietnamese and English) | Done |
| STATUS email 1 | Sent on 04/12 |
| STATUS email 2 | Drafted, not sent |
| Feedback form and submission email | At submission, 17/12 |
