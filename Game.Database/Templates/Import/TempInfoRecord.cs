namespace Game.Database.Templates.Import;

public sealed record TempInfoRecord(string Section, string Element, IReadOnlyList<KeyValuePair<string, string>> Attributes);
