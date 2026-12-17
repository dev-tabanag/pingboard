using System.Net;
using System.Text;

namespace API.EmailTemplates
{
    // One row of the grey "details" box in an email, e.g. Workspace / Acme Rockets.
    public record EmailDetail(string Label, string Value, string? Note = null);

    public record EmailButton(string Text, string Url);

    // Everything that differs between emails. Plain strings are HTML-encoded by the layout;
    // IntroHtml is the one place that takes ready-made HTML, so callers must encode user values in it.
    public record EmailContent(
        string Subject,
        string Preheader,
        string Eyebrow,
        string Headline,
        string IntroHtml,
        IReadOnlyList<EmailDetail>? Details = null,
        EmailButton? Button = null,
        string? ButtonNote = null,
        // When true, the button's address is also printed as plain text below it, for mail apps that block buttons.
        bool ShowLinkFallback = false,
        string? FooterText = null);

    // The shared look of every PingBoard email. The HTML uses tables and inline styles because that is what email apps
    // support; the <style> block only adds dark mode and small-screen tweaks where they are supported.
    public static class EmailLayout
    {
        private const string Font = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

        public static string Render(EmailContent content)
        {
            var subject = Encode(content.Subject);
            var preheader = Encode(content.Preheader);
            var eyebrow = Encode(content.Eyebrow);
            var headline = Encode(content.Headline);

            return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light dark">
<meta name="supported-color-schemes" content="light dark">
<title>{{subject}}</title>
<style>
  @media (max-width: 600px) {
    .container { width: 100% !important; }
    .px { padding-left: 24px !important; padding-right: 24px !important; }
    .headline { font-size: 24px !important; line-height: 30px !important; }
  }
  @media (prefers-color-scheme: dark) {
    .bg-page { background-color: #121210 !important; }
    .bg-card { background-color: #1c1b18 !important; border-color: #2c2b27 !important; }
    .text-main { color: #f3f2ee !important; }
    .text-muted { color: #a3a199 !important; }
    .bg-soft { background-color: #26251f !important; border-color: #34332d !important; }
    .btn { background-color: #f3f2ee !important; }
    .btn-text { color: #1b1a17 !important; }
    .divider { border-color: #2c2b27 !important; }
  }
</style>
</head>
<body class="bg-page" style="margin:0;padding:0;background-color:#f4f3ee;-webkit-text-size-adjust:100%;">
  <!-- Preview text shown next to the subject in the inbox -->
  <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">{{preheader}}</div>

  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" class="bg-page" style="background-color:#f4f3ee;">
    <tr>
      <td align="center" style="padding:40px 16px;">

        <!-- Logo -->
        <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:24px;">
          <tr>
            <td style="padding-right:8px;vertical-align:middle;">
              <div style="width:10px;height:10px;border-radius:5px;background-color:#2dbb6d;font-size:0;line-height:0;">&nbsp;</div>
            </td>
            <td class="text-main" style="font-family:{{Font}};font-size:17px;font-weight:600;letter-spacing:-0.2px;color:#1b1a17;vertical-align:middle;">
              PingBoard
            </td>
          </tr>
        </table>

        <!-- Card -->
        <table role="presentation" width="560" cellpadding="0" cellspacing="0" border="0" class="container bg-card" style="width:560px;max-width:560px;background-color:#ffffff;border:1px solid #e8e6df;border-radius:20px;">
          <tr>
            <td class="px" style="padding:44px 44px 12px 44px;font-family:{{Font}};">
              <p class="text-muted" style="margin:0 0 12px 0;font-size:13px;font-weight:600;letter-spacing:0.6px;text-transform:uppercase;color:#6f6d65;">{{eyebrow}}</p>
              <h1 class="headline text-main" style="margin:0;font-size:28px;line-height:34px;font-weight:650;letter-spacing:-0.6px;color:#1b1a17;">{{headline}}</h1>
              <p class="text-muted" style="margin:16px 0 0 0;font-size:16px;line-height:25px;color:#55534c;">{{content.IntroHtml}}</p>
            </td>
          </tr>
{{RenderDetails(content.Details)}}
{{RenderButton(content.Button, content.ButtonNote)}}
{{RenderLinkFallback(content)}}
          <tr><td style="font-size:0;line-height:0;height:{{(content.ShowLinkFallback ? 0 : 36)}}px;">&nbsp;</td></tr>
        </table>

        <!-- Footer -->
{{RenderFooter(content.FooterText)}}

      </td>
    </tr>
  </table>
</body>
</html>
""";
        }

        private static string RenderDetails(IReadOnlyList<EmailDetail>? details)
        {
            if (details is null || details.Count == 0)
            {
                return string.Empty;
            }

            var rows = new StringBuilder();
            for (var i = 0; i < details.Count; i++)
            {
                var detail = details[i];
                var topSpace = i == 0 ? "0" : "14px";

                rows.Append($$"""
                    <p class="text-muted" style="margin:{{topSpace}} 0 0 0;font-size:12px;color:#6f6d65;">{{Encode(detail.Label)}}</p>
                    <p class="text-main" style="margin:2px 0 0 0;font-size:16px;font-weight:600;color:#1b1a17;">{{Encode(detail.Value)}}</p>
                    """);

                if (!string.IsNullOrEmpty(detail.Note))
                {
                    rows.Append($$"""
                        <p class="text-muted" style="margin:2px 0 0 0;font-size:14px;line-height:21px;color:#55534c;">{{Encode(detail.Note)}}</p>
                        """);
                }
            }

            return $$"""
          <!-- Details -->
          <tr>
            <td class="px" style="padding:24px 44px 0 44px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" class="bg-soft" style="background-color:#f7f6f2;border:1px solid #ebe9e2;border-radius:14px;">
                <tr>
                  <td style="padding:18px 20px;font-family:{{Font}};">
{{rows}}
                  </td>
                </tr>
              </table>
            </td>
          </tr>
""";
        }

        private static string RenderButton(EmailButton? button, string? note)
        {
            if (button is null)
            {
                return string.Empty;
            }

            var noteHtml = string.IsNullOrEmpty(note)
                ? string.Empty
                : $$"""
              <p class="text-muted" style="margin:14px 0 0 0;font-family:{{Font}};font-size:13px;color:#6f6d65;">{{Encode(note)}}</p>
""";

            return $$"""
          <!-- Button -->
          <tr>
            <td class="px" align="left" style="padding:32px 44px 8px 44px;">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                <tr>
                  <td class="btn" align="center" bgcolor="#1b1a17" style="border-radius:12px;background-color:#1b1a17;">
                    <a href="{{Encode(button.Url)}}" class="btn-text" style="display:inline-block;padding:15px 30px;font-family:{{Font}};font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:12px;">{{Encode(button.Text)}} &rarr;</a>
                  </td>
                </tr>
              </table>
{{noteHtml}}
            </td>
          </tr>
""";
        }

        private static string RenderLinkFallback(EmailContent content)
        {
            if (!content.ShowLinkFallback || content.Button is null)
            {
                return string.Empty;
            }

            var url = Encode(content.Button.Url);

            return $$"""
          <!-- Fallback link -->
          <tr>
            <td class="px" style="padding:28px 44px 44px 44px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                <tr>
                  <td class="divider" style="border-top:1px solid #ebe9e2;padding-top:20px;font-family:{{Font}};">
                    <p class="text-muted" style="margin:0 0 6px 0;font-size:13px;line-height:20px;color:#6f6d65;">Button not working? Copy this link into your browser:</p>
                    <p style="margin:0;font-size:13px;line-height:20px;word-break:break-all;"><a href="{{url}}" style="color:#2a8f58;text-decoration:underline;">{{url}}</a></p>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
""";
        }

        private static string RenderFooter(string? footerText)
        {
            if (string.IsNullOrEmpty(footerText))
            {
                return string.Empty;
            }

            return $$"""
        <table role="presentation" width="560" cellpadding="0" cellspacing="0" border="0" class="container" style="width:560px;max-width:560px;">
          <tr>
            <td class="px text-muted" align="center" style="padding:24px 24px 0 24px;font-family:{{Font}};font-size:12px;line-height:19px;color:#8a887f;">{{Encode(footerText)}}</td>
          </tr>
        </table>
""";
        }

        private static string Encode(string value) => WebUtility.HtmlEncode(value);
    }
}
