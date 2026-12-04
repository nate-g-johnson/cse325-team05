namespace HireLine.Components.Account;

/// <summary>Holds the passkey credential data submitted by an account component.</summary>
public class PasskeyInputModel
{
    public string? CredentialJson { get; set; }
    public string? Error { get; set; }
}
