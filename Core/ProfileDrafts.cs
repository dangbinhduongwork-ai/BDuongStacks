namespace BDuong;

// Owned by the UI thread. Keep the original object with the editor's undo
// history. Never use another phone's unwritten layout as a profile fallback.
public sealed class ProfileDrafts
{
    readonly Dictionary<string,Preferences> pending = new();
    public Preferences? Pending(string id) => pending.GetValueOrDefault(id);
    public void Discard(string id) => pending.Remove(id);
    public bool Write(Profiles store,string id,Preferences data,out string? error)
    {
        try
        {
            store.Save(id,data);
            pending.Remove(id);
            error=null;
            return true;
        }
        catch (Exception e)
        {
            pending[id]=data;
            error=e.Message;
            return false;
        }
    }

    public bool Retry(Profiles store)
    {
        foreach (var (id, data) in pending.ToArray()) Write(store,id,data,out _);
        return pending.Count==0;
    }
}
