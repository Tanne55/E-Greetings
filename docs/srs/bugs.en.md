Bugs the team found while testing on 15/12/2026. Bugs raised at the two demos were not written down, so they are not listed.
| # | Description | Severity | Found | Fix | Test | Status |
| 1 | ASP.NET Core Identity 10.0.15 has a published security vulnerability | High | 15/12 | Microsoft packages upgraded to 10.0.16 | `dotnet list package --vulnerable` reports nothing | Fixed |
| 2 | The log file contained password reset links with tokens that still worked | High | 15/12 | Only framework warnings and errors go to the log file | `Reset_token_is_not_written_to_the_log_file` | Fixed |
| 3 | Filtering transactions or the report by year 0001 or 9999 caused error 500 | Medium | 15/12 | Filter dates are limited to 2000–2100 | `Admin_date_filters_accept_extreme_dates` | Fixed |
| 4 | An unreadable image store while sending caused error 500 and no transaction was saved | Medium | 15/12 | A Failed transaction is saved for each recipient | `Unreadable_image_records_every_recipient_as_failed` | Fixed |
| 5 | Deleting a template while the image store was down caused error 500 although the template was gone | Low | 15/12 | The image clean-up error is logged and ignored | `Template_is_deleted_even_when_its_image_cannot_be_removed` | Fixed |
| 6 | With SePay on, the “Đăng ký gói” (Subscribe) button was inside the Payment box | Low | 15/12 | HTML tags are closed for both payment methods | `Subscribe_page_closes_every_div` | Fixed |
| 7 | About 110 methods had no comment, which NFR-11 requires | Low | 15/12 | Comments added to every method | `Every_method_has_a_comment` | Fixed |
