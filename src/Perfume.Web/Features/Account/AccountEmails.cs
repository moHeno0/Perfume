using System.Net;

namespace Perfume.Web.Features.Account;

public sealed record EmailContent(string Subject, string Html, string Text);

/// <summary>Bilingual e-mail bodies. Everything user-supplied is HTML-encoded.</summary>
public static class AccountEmails
{
    public static EmailContent Confirm(string name, string link, bool ar)
    {
        var greeting = ar ? $"أهلًا {name}،" : $"Hi {name},";
        var intro = ar
            ? "شكرًا لتسجيلك. اضغط على الزرار ده لتأكيد بريدك الإلكتروني وتفعيل حسابك."
            : "Thanks for signing up. Please confirm your email address to activate your account.";
        var button = ar ? "تأكيد البريد الإلكتروني" : "Confirm email";
        var outro = ar
            ? "لو ما سجلتش في الموقع، تجاهل الرسالة دي. لو الزرار مش شغال، انسخ الرابط التالي في المتصفح:"
            : "If you didn't create an account, you can ignore this message. If the button doesn't work, copy this link into your browser:";

        return new EmailContent(
            ar ? "تأكيد بريدك الإلكتروني" : "Confirm your email",
            Layout(ar, ar ? "تأكيد البريد الإلكتروني" : "Confirm your email", greeting, intro, button, link, outro),
            $"{greeting}\n\n{intro}\n\n{link}\n\n{outro}");
    }

    public static EmailContent ResetPassword(string name, string link, bool ar)
    {
        var greeting = ar ? $"أهلًا {name}،" : $"Hi {name},";
        var intro = ar
            ? "وصلنا طلب لإعادة تعيين كلمة المرور. الرابط ده شغال لمدة 3 ساعات بس."
            : "We received a request to reset your password. This link works for 3 hours only.";
        var button = ar ? "إعادة تعيين كلمة المرور" : "Reset password";
        var outro = ar
            ? "لو ما طلبتش ده، تجاهل الرسالة وكلمة مرورك هتفضل زي ما هي. لو الزرار مش شغال، انسخ الرابط التالي:"
            : "If you didn't ask for this, ignore this message and your password will stay the same. If the button doesn't work, copy this link:";

        return new EmailContent(
            ar ? "إعادة تعيين كلمة المرور" : "Reset your password",
            Layout(ar, ar ? "إعادة تعيين كلمة المرور" : "Reset your password", greeting, intro, button, link, outro),
            $"{greeting}\n\n{intro}\n\n{link}\n\n{outro}");
    }

    private static string Layout(bool ar, string heading, string greeting, string intro, string button, string link, string outro)
    {
        var dir = ar ? "rtl" : "ltr";
        var lang = ar ? "ar" : "en";
        var h = WebUtility.HtmlEncode(heading);
        var g = WebUtility.HtmlEncode(greeting);
        var i = WebUtility.HtmlEncode(intro);
        var b = WebUtility.HtmlEncode(button);
        var o = WebUtility.HtmlEncode(outro);
        var l = WebUtility.HtmlEncode(link);

        return $"""
<!DOCTYPE html>
<html lang="{lang}" dir="{dir}">
<body style="margin:0;background:#f6f3ee;font-family:Segoe UI,Tahoma,Arial,sans-serif;color:#15120e">
  <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:32px 16px">
    <table role="presentation" width="480" cellpadding="0" cellspacing="0" style="max-width:480px;width:100%;background:#ffffff;border-radius:16px">
      <tr><td style="padding:32px 32px 8px;font-size:22px;font-weight:700">{h}</td></tr>
      <tr><td style="padding:0 32px 8px;font-size:15px;line-height:1.7">{g}</td></tr>
      <tr><td style="padding:0 32px 20px;font-size:15px;line-height:1.7;color:#4a443b">{i}</td></tr>
      <tr><td style="padding:0 32px 24px"><a href="{l}" style="display:inline-block;background:#15120e;color:#ffffff;text-decoration:none;padding:12px 26px;border-radius:999px;font-weight:600">{b}</a></td></tr>
      <tr><td style="padding:0 32px 32px;font-size:12px;line-height:1.7;color:#8a8275">{o}<br><span dir="ltr" style="word-break:break-all">{l}</span></td></tr>
    </table>
  </td></tr></table>
</body>
</html>
""";
    }
}
