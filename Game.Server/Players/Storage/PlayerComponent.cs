namespace Game.Server.Players.Storage;

public abstract class PlayerComponent
{
    private long _version;
    private long _savedVersion;

    public bool IsDirty => Interlocked.Read(ref _version) != Interlocked.Read(ref _savedVersion);

    internal long Version => Interlocked.Read(ref _version);

    protected void Changed() => Interlocked.Increment(ref _version);

    internal void MarkSaved(long version)
    {
        long saved;

        do
        {
            saved = Interlocked.Read(ref _savedVersion);

            if (version <= saved)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref _savedVersion, version, saved) != saved);
    }
}
