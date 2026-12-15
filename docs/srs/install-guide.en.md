# 1. Prepare the Computer
| Software | Version | Notes |
| Windows | 10 or 11 | |
| .NET SDK | 10, with ASP.NET Core Runtime 10.0.16 or later | Lower versions have a published security vulnerability. Download from `https://dotnet.microsoft.com/download/dotnet/10.0` |
| SQL Server | 2019 or later, Express or Developer edition | Windows sign-in |
| SQL Server Management Studio | Any | Only needed to create the database from a script or to back it up |
| Browser | Recent Chrome or Edge | |
Check .NET in PowerShell. The list must contain `Microsoft.AspNetCore.App 10.0.16` or higher:
    dotnet --list-runtimes
An Internet connection is needed on the first run to download packages, and whenever a QR code is shown.
# 2. Install and Run
1. Unzip the submission and open PowerShell in the folder that contains `EGreetings.sln` (the `Source` folder). Or get it from GitHub:
    git clone https://github.com/Tanne55/E-Greetings
1. If SQL Server is not at `localhost` (the Express edition is usually `localhost\SQLEXPRESS`), change the `Server=` part of `ConnectionStrings:Default` in `src/EGreetings.Web/appsettings.json`. In a JSON file, `\` must be written as `\\`.
1. Run the application:
    dotnet run --project src/EGreetings.Web --launch-profile http
1. Open `http://localhost:5248` in the browser.

On the first run the application creates the `EGreetingsDb` database, 6 categories, 24 templates and 1 Admin account. Press Ctrl+C in PowerShell to stop it.
## 2.1 Admin account
The default email is `admin@egreetings.local`. The password is generated on the first run and written to `src/EGreetings.Web/App_Data/admin-login.txt`.

To choose your own, set these two keys before the first run:
    dotnet user-secrets set "Seed:AdminEmail" "EMAIL" --project src/EGreetings.Web
    dotnet user-secrets set "Seed:AdminPassword" "PASSWORD" --project src/EGreetings.Web
## 2.2 Create the database from the script (optional)
The application creates the database by itself, so this is only for creating it by hand beforehand.
1. Open SQL Server Management Studio and connect to the server.
1. Open `database/EGreetingsDb.sql` and click **Execute**.
1. Run the application. Categories, templates and the Admin account are added on the first run.
## 2.3 Run the tests
    dotnet test
The tests create a temporary database on `localhost` and delete it afterwards.
# 3. Turn On the External Services
The application works without any key. This table shows what each service does and what happens without it.
| Service | Used for | Without keys |
| Google | Sign-in | The Google button is hidden |
| Gmail | Sending email | Emails are written to `src/EGreetings.Web/App_Data/outbox` |
| Cloudflare R2 | Image storage | Images are saved in `src/EGreetings.Web/wwwroot/uploads` |
| SePay | Confirming bank transfers automatically | The user enters the transaction code, the Admin approves by hand |
Keys are kept in User Secrets on the computer, not in the source code. Use one command per key, replacing `KEY_NAME` and `VALUE`, then restart the application:
    dotnet user-secrets set "KEY_NAME" "VALUE" --project src/EGreetings.Web
User Secrets are only read when the application runs with the command in section 2 (the Development environment). On a server, set the same keys as environment variables, with two underscores instead of `:`.
## 3.1 Google
1. In Google Cloud Console, create an OAuth client of type Web application.
1. Add the redirect URI `https://localhost:7108/signin-google`.
1. Set `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret`.
1. Run with https and open `https://localhost:7108`:
    dotnet run --project src/EGreetings.Web --launch-profile https
1. If the browser does not trust the certificate, run this once:
    dotnet dev-certs https --trust
## 3.2 Gmail
1. Turn on 2-step verification for the Google account that sends the emails.
1. Create an App Password in the account’s security settings.
1. Set `Email:Smtp:User` to the Gmail address and `Email:Smtp:Password` to the App Password.

With these two keys the application sends real emails, including the daily cards of active packages, as soon as it starts.
## 3.3 Cloudflare R2
1. In Cloudflare, open R2 and create a bucket.
1. Create an API token that can read and write that bucket.
1. Set 4 keys: `Storage:R2:AccountId`, `Storage:R2:AccessKeyId`, `Storage:R2:SecretAccessKey`, `Storage:R2:Bucket`.
## 3.4 SePay and the bank account
1. Set the receiving account: `Subscription:BankName`, `Subscription:AccountNumber`, `Subscription:AccountName`. Use the VietQR short name or code of the bank, for example `MBBank`, `VCB`, `970436`.
1. On `my.sepay.vn`, link that bank account.
1. Make a long random string and store it in `Sepay:ApiKey`.
1. Under Webhooks in SePay, create a webhook to `https://DOMAIN/sepay/webhook` with API Key authentication and the same string.
1. On a personal computer, SePay cannot reach `localhost`. Open a tunnel and use the address it gives as DOMAIN:
    cloudflared tunnel --url http://localhost:5248

The package fee is `Subscription:MonthlyFee` in `appsettings.json`.
# 4. Back Up the Database
1. In SQL Server Management Studio, right-click `EGreetingsDb`, choose **Tasks**, then **Back Up**.
1. Choose the Full type and click **OK**. The `.bak` file is in SQL Server’s Backup folder.

Uploaded images are outside the database: also copy the `wwwroot/uploads` folder or the R2 bucket.
## 4.1 Restore the backup in the submission
`Database/EGreetingsDb.bak` has sample data only. It needs SQL Server 2022 or later; on SQL Server 2019, use the script in section 2.2 or let the application create the database.
1. Stop the application. Copy the `.bak` file to SQL Server’s Backup folder, because SQL Server usually cannot read personal folders.
1. Right-click **Databases** and choose **Restore Database**. Choose **Device**, then select the `.bak` file.
1. In the **Database** box under Destination, change the name to `EGreetingsDb`. The application only uses the database with this name.
1. If `EGreetingsDb` already exists, open the **Options** page and tick **Overwrite the existing database**. The old data is lost.
1. Click **OK**, run the application, and sign in as Admin with the account in `Database/admin-login.txt`.
# 5. Move to a Server
- Set `AllowedHosts` in `appsettings.json` to the site’s domain.
- Always use https.
- Keep the application running. The scheduler is part of it, so no daily cards are sent while it is stopped.
- Do not copy the `App_Data` and `logs` folders from a development computer.
# 6. Common Problems
| Symptom | Cause and solution |
| The application stops and reports that it cannot connect to SQL Server | The SQL Server service is not running, or the server name is wrong. See step 2 of section 2 |
| Port 5248 is already in use | Another copy of the application is running. Stop it with Ctrl+C |
| .NET 10 is missing | Install the .NET 10 SDK and open PowerShell again |
| There is no `admin-login.txt` | The password was set in `Seed:AdminPassword`, or the database already had an Admin. Use Forgot password; without Gmail, open the email in `App_Data/outbox` |
| Emails do not arrive | Check the Spam folder. The Status column under Admin, Transactions shows the error. Check the App Password |
| No QR code | `Sepay:ApiKey`, `BankName` or `AccountNumber` is missing, or the computer is offline |
| The money was sent but the package has not started | The webhook did not arrive. Check that the tunnel is running and the address in SePay is right; the Admin can approve by hand |
| Anything else | See the newest file in `src/EGreetings.Web/logs` |
