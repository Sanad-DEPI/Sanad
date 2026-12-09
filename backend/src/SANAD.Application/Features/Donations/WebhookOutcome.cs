namespace SANAD.Application.Features.Donations;

public enum WebhookOutcome
{
    Processed,
    Duplicate,
    Ignored,
    InvalidSignature,
    UnknownReference
}
