namespace PentisGame.Data;

/// <summary>
/// Rezultatul verificării unui nume înainte de salvare.
/// </summary>
public enum NameClaimResult
{
    /// <summary>Nu există nicio salvare cu acest nume; numele poate fi folosit.</summary>
    Available,

    /// <summary>Există o salvare cu acest nume, iar parola corespunde: aparține aceluiași jucător.</summary>
    Owned,

    /// <summary>Numele este folosit de alt jucător (parolă greșită sau salvare fără parolă).</summary>
    Taken,
}
