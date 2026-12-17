# E-Greetings

A website for sending e-cards: pick a template, add a message, send it by email. It also has a daily card package and an admin area. Tiếng Việt: [README.vi.md](README.vi.md).

## Run the application

You need the .NET 10 SDK and SQL Server 2019 or later (Windows sign-in, server `localhost`). For another server, change `ConnectionStrings:Default` in `src/EGreetings.Web/appsettings.json`.

```powershell
dotnet run --project src/EGreetings.Web --launch-profile http
```

Open http://localhost:5248. The first run creates the `EGreetingsDb` database, 24 card templates and 1 Admin. The Admin email and password are in `src/EGreetings.Web/App_Data/admin-login.txt`.

Run the tests:

```powershell
dotnet test
```

## Turn on the external services

The application works without any key: the Google button is hidden, bank transfers are approved by the Admin by hand, images go to `wwwroot/uploads`, emails are written to `App_Data/outbox`. Keys are stored in User Secrets, not in the source code. One command per key:

```powershell
dotnet user-secrets set "KEY_NAME" "value" --project src/EGreetings.Web
```

| Service | Where to get it | Key names |
| --- | --- | --- |
| Google | Google Cloud Console → OAuth client of type Web, redirect URI `https://localhost:7108/signin-google` | `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret` |
| Cloudflare R2 | Cloudflare → R2 → create a bucket and an API token with read and write access | `Storage:R2:AccountId`, `Storage:R2:AccessKeyId`, `Storage:R2:SecretAccessKey`, `Storage:R2:Bucket` |
| Gmail | Google account with 2-step verification → App Password | `Email:Smtp:User`, `Email:Smtp:Password` |
| SePay | my.sepay.vn → link the bank account → create a webhook (see below) | `Sepay:ApiKey` |

- Google sign-in needs https: run with `--launch-profile https` and open https://localhost:7108.
- Package fee: `Subscription:MonthlyFee` in `appsettings.json`.
- Bank account for transfers: set `Subscription:BankName`, `Subscription:AccountNumber` and `Subscription:AccountName` with the User Secrets command above. Keep them out of `appsettings.json`, because the repository is public. `BankName` must be a VietQR short name or bank code (for example `MBBank`, `VCB`, `970436`) so the QR code can be drawn.

### Automatically confirmed transfers (SePay)

With `Sepay:ApiKey` set and both `BankName` and `AccountNumber` filled in, users see a QR code. The transfer note is a payment code of its own, `EG` + 8 characters. When the money arrives, SePay calls the webhook and the package starts. If either is missing, the old way applies: the user enters the transfer code and the Admin approves it.

1. On my.sepay.vn, link the bank account that receives the money. A personal account works.
2. Under Webhooks, create a webhook:
   - URL: `https://<your domain>/sepay/webhook`.
   - Authentication: API Key. Choose a long random string, and store exactly that string in `Sepay:ApiKey`.
   - Turn on resending when the server returns an error.
3. SePay cannot reach `localhost`. On a local machine, open a public tunnel to port 5248, for example Cloudflare Tunnel (`cloudflared tunnel --url http://localhost:5248`), and use the address it gives as the webhook URL.
4. To test without real money, use the "Gửi thử" (send test) button on SePay's webhook page, or send a fake transaction yourself. Replace `EGXXXXXXXX` with the code shown on the "My package" page, and `KEY` with `Sepay:ApiKey`:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5248/sepay/webhook -Headers @{ Authorization = "Apikey KEY" } -ContentType "application/json" -Body '{"id":1001,"transferType":"in","transferAmount":50000,"content":"EGXXXXXXXX chuyen tien","referenceCode":"FT001"}'
```

If too little money arrives or the note is wrong, the payment stays Pending for the Admin to approve by hand. The application writes a log entry for each such case.

## Database

To create the database from a script instead of letting the application do it, run `database/EGreetingsDb.sql`.

Back up the database in use (the file goes to SQL Server's default Backup folder):

```powershell
sqlcmd -S localhost -E -C -Q "BACKUP DATABASE EGreetingsDb TO DISK='EGreetingsDb.bak' WITH INIT"
```

This copy holds real users' emails, so do not submit it. `tools/pack.ps1` makes a backup with sample data only.

## Documents

Each one comes in Vietnamese (`_VI`) and English (`_EN`):

- `E-Greetings_SRS_*.docx`: requirements and design.
- `E-Greetings_UserGuide_*.docx`: how to use the website.
- `E-Greetings_InstallationGuide_*.docx`: how to install it.
- `E-Greetings_ProjectReport_*.docx`: project report.

Edit the `.md` files in `docs/srs`, then rebuild the Word files (this overwrites them):

```powershell
python docs/srs/build.py --doc all
```

```powershell
powershell -ExecutionPolicy Bypass -File docs/srs/finalize.ps1 -Doc all
```

Package the submission (source, database, documents) into one zip file:

```powershell
powershell -ExecutionPolicy Bypass -File tools/pack.ps1 -Out D:/submission
```

On a real server: set `AllowedHosts` to the domain name and use https.
