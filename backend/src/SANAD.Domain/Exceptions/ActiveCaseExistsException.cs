namespace SANAD.Domain.Exceptions;

/// <summary>
/// Raised when the database rejects a second active case for the same family. The filtered unique
/// index is the authority; the application check only gives a friendly early response.
/// </summary>
public sealed class ActiveCaseExistsException : Exception
{
    public ActiveCaseExistsException()
        : base("An active case already exists for this family. A new case can be submitted only after the previous case is closed.")
    {
    }
}
