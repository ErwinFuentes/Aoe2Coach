namespace Aoe2Coach.Core.Entities;

/// <summary>A playable civilization (e.g. Franks, Britons).</summary>
public class Civilization
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Main strength, e.g. "Cavalry", "Archers", "Infantry".</summary>
    public string Specialty { get; set; } = string.Empty;
}
