using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImgSender.Core.Contacts;

/// <summary>Coworkers saved as a JSON file, along with who was picked for the last send.</summary>
public sealed partial class CoworkerStore
{
    internal sealed record Data(List<Coworker> Coworkers, HashSet<Guid> LastPicked);

    // Generated at compile time, because trimmed Release builds may not support reflection-based JSON.
    [JsonSerializable(typeof(Data))]
    private sealed partial class Json : JsonSerializerContext;

    private readonly string _path;
    private readonly Data _data;

    public CoworkerStore(string path)
    {
        _path = path;
        _data = File.Exists(path)
            ? JsonSerializer.Deserialize(File.ReadAllText(path), Json.Default.Data) ?? new([], [])
            : new([], []);
    }

    public IReadOnlyList<Coworker> All =>
        _data.Coworkers.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    public IReadOnlySet<Guid> LastPicked => _data.LastPicked;

    public void Save(Coworker coworker)
    {
        _data.Coworkers.RemoveAll(c => c.Id == coworker.Id);
        _data.Coworkers.Add(coworker);
        Write();
    }

    public void Delete(Guid id)
    {
        _data.Coworkers.RemoveAll(c => c.Id == id);
        _data.LastPicked.Remove(id);
        Write();
    }

    public void RememberPicked(IEnumerable<Guid> ids)
    {
        _data.LastPicked.Clear();
        _data.LastPicked.UnionWith(ids);
        Write();
    }

    private void Write()
    {
        // Write then swap, so a crash mid-write can't corrupt the list.
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_data, Json.Default.Data));
        File.Move(temp, _path, overwrite: true);
    }
}
