using ZenExternal.M;

namespace ZenExternal.Game;

/// <summary>
/// Instance tree helpers. Roblox stores children as a vector of 16 byte
/// entries whose first qword is the Instance*, and the instance name behind
/// a pointer at +0x68.
/// </summary>
public sealed class Rbx
{
    private readonly Native.Memory _mem;

    public Rbx(Native.Memory mem) => _mem = mem;

    public string Name(ulong instance)
    {
        if (instance < 0x10000)
            return null;

        var container = _mem.ReadU64(instance + Offsets.Instance.Name);
        return container > 0x10000 ? _mem.ReadStdString(container) : null;
    }

    public string ClassName(ulong instance)
    {
        if (instance < 0x10000)
            return null;

        var descriptor = _mem.ReadU64(instance + Offsets.Instance.ClassDescriptor);
        if (descriptor < 0x10000)
            return null;

        var name = _mem.ReadStdString(descriptor + 8);
        if (name != null)
            return name;

        var indirect = _mem.ReadU64(descriptor + 8);
        return indirect > 0x10000 ? _mem.ReadStdString(indirect) : null;
    }

    public ulong Parent(ulong instance) =>
        instance < 0x10000 ? 0 : _mem.ReadU64(instance + Offsets.Instance.Parent);

    public ulong[] Children(ulong instance)
    {
        if (instance < 0x10000)
            return System.Array.Empty<ulong>();

        var container = _mem.ReadU64(instance + Offsets.Instance.Children);
        if (container < 0x10000)
            return System.Array.Empty<ulong>();

        var header = new byte[16];
        if (!_mem.Read(container, header, 16))
            return System.Array.Empty<ulong>();

        var begin = System.BitConverter.ToUInt64(header, 0);
        var end = System.BitConverter.ToUInt64(header, 8);
        if (begin < 0x10000 || end <= begin)
            return System.Array.Empty<ulong>();

        var bytes = (long)end - (long)begin;
        if (bytes > 0x400000)
            return System.Array.Empty<ulong>();

        var count = (int)(bytes / Offsets.Instance.ChildrenStride);
        if (count <= 0 || count > 50000)
            return System.Array.Empty<ulong>();

        var raw = new byte[count * Offsets.Instance.ChildrenStride];
        if (!_mem.Read(begin, raw, raw.Length))
            return System.Array.Empty<ulong>();

        var result = new ulong[count];
        for (var i = 0; i < count; i++)
            result[i] = System.BitConverter.ToUInt64(raw, i * Offsets.Instance.ChildrenStride);
        return result;
    }

    public ulong FindChild(ulong instance, string name)
    {
        foreach (var child in Children(instance))
        {
            if (Name(child) == name)
                return child;
        }

        return 0;
    }

    public ulong FindChildOfClass(ulong instance, string className)
    {
        foreach (var child in Children(instance))
        {
            if (ClassName(child) == className)
                return child;
        }

        return 0;
    }

    public string DisplayName(ulong instance, string fallback)
    {
        var name = _mem.ReadStdString(instance + Offsets.Player.DisplayName);
        return string.IsNullOrWhiteSpace(name) ? fallback : name;
    }
}
