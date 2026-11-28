using Gkms.Sdk;
using System.Text.Json;

namespace Gkms.Plugins.AutoPhoto;

public sealed class Plugin : ILocalifyPlugin, ISettingsReloadable
{
    private static int[] counts = Array.Empty<int>();
    private static readonly Dictionary<object, int[]> originals = new();
    public void Start(IPluginContext context)
    {
        ReloadSettings(context.Settings);
        var limit = context.Require("Assembly-CSharp", "Campus.Live.LiveUtility", "GetAutoPhotoLimitCount");
        context.Patch(limit, postfix: GameMethods.Handler<Plugin>(nameof(Limit)));
        var options = context.Require("Assembly-CSharp", "Campus.Live.LiveUtility", "AutoPhotoCountTypeValues");
        context.Patch(options, postfix: GameMethods.Handler<Plugin>(nameof(Options)));
    }
    public void ReloadSettings(JsonElement settings)
    {
        var next = settings.Option("counts", new[] { 10, 20, 30 });
        if (next.Length != 3 || next.Any(x => x <= 0)) throw new InvalidDataException("counts 需要三个正整数。");
        var changed = new List<(object Target, int[] Values)>();
        try
        {
            foreach (var target in originals.Keys)
            {
                var current = Interop.Items(target).Take(3).Select(Convert.ToInt32).ToArray();
                if (!current.SequenceEqual(counts)) continue;
                changed.Add((target, current)); Write(target, next);
            }
        }
        catch
        {
            foreach (var (target, values) in changed.AsEnumerable().Reverse()) Write(target, values);
            throw;
        }
        counts = next;
    }
    public static void Options(object __result)
    {
        if (__result == null) return;
        var values = Interop.Items(__result).Select(Convert.ToInt32).ToArray();
        if (values.Length < 3) return;
        originals.TryAdd(__result, values.Take(3).ToArray());
        Write(__result, counts);
    }
    private static void Write(object target, int[] values)
    {
        if (target is int[] arr) { values.CopyTo(arr, 0); return; }
        var index = Interop.TypeOf(target).GetProperty("Item") ?? throw new MissingMemberException("AutoPhotoCountTypeValues.Item");
        for (var i = 0; i < values.Length; i++) index.SetValue(target, values[i], new object[] { i });
    }
    public static void Limit(ref int __result) => __result = __result switch
        { 1 or 3 => counts[2], 5 => counts[1], 10 => counts[0], _ => __result };
    public void Dispose()
    {
        foreach (var (array, values) in originals)
            if (Interop.Items(array).Take(3).Select(Convert.ToInt32).SequenceEqual(counts)) Write(array, values);
        originals.Clear();
    }
}
