using Microsoft.Playwright;
using Npgsql;
using OtpNet;
using SecureManagement.Identity;
using static Microsoft.Playwright.Assertions;

public class MfaTests
{
    [DatabaseFact]
    public async Task Enroll_then_require_authenticator_on_fresh_sign_in()
    {
        await using var db = new NpgsqlConnection(DatabaseFact.Connection("Identity"));
        await db.OpenAsync();
        await using var reset = new NpgsqlCommand("""
            UPDATE auth."AspNetUsers" SET "TwoFactorEnabled" = false WHERE "UserName" = 'Viewer';
            DELETE FROM auth."AspNetUserTokens" WHERE "Name" = 'AuthenticatorKey' AND "UserId" IN
                (SELECT "Id" FROM auth."AspNetUsers" WHERE "UserName" = 'Viewer');
            """, db);
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var password = SignIn.Secret("Seed__Viewer");
        async Task<IPage> Login()
        {
            var page = await browser.NewPageAsync();
            await page.GotoAsync(IdentityModule.Issuer + "account/login");
            await page.GetByLabel("Username").FillAsync("Viewer");
            await page.GetByLabel("Password").FillAsync(password);
            await page.GetByRole(AriaRole.Button).ClickAsync();
            return page;
        }
        try
        {
            var enrollment = await Login();
            await enrollment.GetByLabel("Confirm password").FillAsync(password);
            await enrollment.GetByText("Show setup key").ClickAsync();
            var secret = await enrollment.Locator("code").InnerTextAsync();
            var totp = new Totp(Base32Encoding.ToBytes(secret));
            await enrollment.GetByLabel("Authenticator code").FillAsync(totp.ComputeTotp());
            await enrollment.GetByLabel("Confirm password").FillAsync(password);
            await enrollment.GetByText("Enable authenticator").ClickAsync();
            await Expect(enrollment.GetByText("Two-factor authentication is enabled.")).ToBeVisibleAsync();
            var challenge = await Login();
            await challenge.GetByLabel("Authenticator code").FillAsync(totp.ComputeTotp());
            await challenge.GetByRole(AriaRole.Button).ClickAsync();
            await Expect(challenge.GetByText("Two-factor authentication is enabled.")).ToBeVisibleAsync();
        }
        finally { await reset.ExecuteNonQueryAsync(); }
    }
}
