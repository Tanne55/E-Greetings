Run on Chrome 159 on 15/12/2026 with a newly created database. Cases checked another way say so in the Result column.
| Code | Use case | Steps | Expected result | Result |
| TC01.1 | UC01 Register | On a template page choose “Use this template”, then Register, and fill in the form | Account created, signed in, back at the chosen template | Passed |
| TC01.2 | UC01 | Password `12345678`, a different repeat, phone `abc` | Errors beside all 3 fields, other fields kept | Passed |
| TC01.3 | UC01 | Register with an email that already has an account | “Email already has an account” is shown | Passed |
| TC02.1 | UC02 Sign in | Sign in as Admin, then sign out | Admin area opens; signing out returns to the home page | Passed |
| TC02.2 | UC02 | One wrong password, then 5 wrong passwords in a row | Wrong email or password; the fifth attempt reports a 5-minute block | Passed |
| TC02.3 | UC02 | A normal user opens `/Admin` | Refused, no admin data shown | Passed |
| TC02.4 | UC02 | Sign in with an account locked by the Admin | Refused | Passed (automated test) |
| TC03.1 | UC03 Browse by occasion | Open Birthday, search for “bóng” | Only the balloon template remains | Passed |
| TC03.2 | UC03 | Search “zzz”; open an unknown category | “No template matches” message; 404 page | Passed |
| TC04.1 | UC04 Template details | Open a template | Large image, message, “Use this template”, same-category templates | Passed |
| TC04.2 | UC04 | Open a hidden template by its address | 404 page | Passed (automated test) |
| TC05.1 | UC05 Personalise | Edit the message, choose a photo, paste a YouTube link | The preview changes at once | Passed |
| TC05.2 | UC05 | Choose a .txt file; an image over 2 MB; a fake .png file | All 3 refused with an error | Passed |
| TC05.3 | UC05 | Paste a Vimeo link | Error shown, no email sent | Passed |
| TC05.4 | UC05 | The image store cannot save the photo | Form stays open, error beside the photo field | Passed (automated test) |
| TC06.1 | UC06 Send card | Send to 2 people with a photo and a video | 2 recipients reported; 2 transactions saved | Passed |
| TC06.2 | UC06 | Enter a wrong email; enter 11 emails | Error shown, nothing sent | Passed |
| TC06.3 | UC06 | Sending fails for one address | That transaction is Failed, the others are sent | Passed (automated test) |
| TC07.1 | UC07 Feedback | A guest sends feedback; a signed-in user opens the form | Thank-you message; name and email filled in | Passed |
| TC07.2 | UC07 | Submit an empty form | Errors beside each field | Passed |
| TC08.1 | UC08 Subscribe | Enter 10 emails, choose 2 templates, sending time 05:00 | A package waiting for payment, “My package” opens | Passed |
| TC08.2 | UC08 | Empty list; 9 emails; 1 wrong email; 1 duplicate; no template chosen | Each case shows the right error and names the wrong or duplicate email | Passed |
| TC08.3 | UC08 | Open Subscribe again with an existing package | “My package” opens | Passed |
| TC09.1 | UC09 My package | Edit the message of an active package | Saved, chosen templates kept, package still active | Passed |
| TC10.1 | UC10 Payment | QR code, simulated SePay report with the full amount, then pay the next month | Page refreshes itself, package active until 31/12, then until 31/01 | Passed |
| TC10.2 | UC10 | SePay reports too little money; reports the same transaction twice | Still pending; only one payment recorded | Passed |
| TC10.3 | UC10 | SePay not configured: leave the code empty, then enter it | Error when empty; then the payment is pending and no second one can be declared | Passed |
| TC10.4 | UC10 | Real 50,000 VND transfer through SePay | Approved and package started automatically | Passed (demo 10/12) |
| TC11.1 | UC11 Categories | Add “Ngày của Mẹ” (Mother’s Day), 10/5 | Shown in the table and on the public site | Passed |
| TC11.2 | UC11 | Day without a month; duplicate name | Error shown, not saved | Passed |
| TC12.1 | UC12 Templates | Add with an image, edit the title, hide, then delete | All 4 actions work; editing keeps the image | Passed |
| TC12.2 | UC12 | Leave title, category and image empty | Errors beside the fields | Passed |
| TC12.3 | UC12 | Delete a used template | Refused, hiding is suggested | Passed |
| TC13.1 | UC13 Feedback list | Filter unread, mark as read | The item leaves the unread list | Passed |
| TC14.1 | UC14 Transactions | Search by email, filter by source | The count matches the filter | Passed |
| TC14.2 | UC14 | Filter with the dates 31/12/9999 and 01/01/0001 | The page still opens | Passed (automated test) |
| TC15.1 | UC15 Review payments | Approve a payment | Payment Approved, package active to the end of the month | Passed |
| TC15.2 | UC15 | Reject with a reason | The user sees the reason and can declare again | Passed |
| TC15.3 | UC15 | Approve a past month; approve while the owner has another open package | Old package not started; approval refused | Passed (automated test) |
| TC16.1 | UC16 Package on / off | Turn a package off with a reason, then on again | Status correct, the paid end date is not shortened | Passed |
| TC16.2 | UC16 | Leave the reason empty | Cannot be submitted | Passed |
| TC17.1 | UC17 Users | Lock, then unlock a user who has a package | Their package stops; unlocking works | Passed |
| TC17.2 | UC17 | The Admin tries to lock their own account | No button; a direct request is refused | Passed |
| TC18.1 | UC18 Report | Open the 7-day report, export CSV | Correct card count and revenue; CSV downloads | Passed |
| TC18.2 | UC18 | Start date after end date | The two dates are swapped | Passed |
| TC19.1 | UC19 Daily cards | Run the scheduler with 2 packages due | 10 emails per package, sending date saved | Passed (scheduler, emails written to files) |
| TC19.2 | UC19 | Run again the same day; stop the application midway | Nobody gets a second card | Passed (automated test) |
| TC20.1 | UC20 Expiry | A package that ended the day before | Package stopped, no email sent | Passed (scheduler) |
| TC21.1 | UC21 Google | Sign in with a real Google account | Signed in, account with the User role | Passed (demo 10/12) |
| TC21.2 | UC21 | The email has an unconfirmed account | Linked, the old password is removed | Passed (automated test) |
| TC21.3 | UC21 | Cancel on the Google page | Back to the sign-in page | Not tested |
| TC22.1 | UC22 Reset password | Open the link from the email, set a new password | Sign-in works with the new password | Passed |
| TC22.2 | UC22 | Email without an account; reuse an old link | Same message; the old link is reported as expired | Passed |
