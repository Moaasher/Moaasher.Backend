namespace EGX.Vision.Application.Common.Interfaces;

public sealed record EmailMessage(
    string Recipient,
    string Subject,
    string HtmlBody);
