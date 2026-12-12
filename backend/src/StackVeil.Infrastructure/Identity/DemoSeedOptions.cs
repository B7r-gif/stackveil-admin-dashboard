namespace StackVeil.Infrastructure.Identity;

public sealed class DemoSeedOptions
{
    public const string SectionName = "DemoSeed";

    public bool Enabled { get; set; }
    public string AdminEmail { get; set; } = "admin@stackveil.local";
    public string AdminPassword { get; set; } = string.Empty;
}
