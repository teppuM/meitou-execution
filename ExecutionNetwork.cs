using Meitou.Data.Gameplay.Combat;
using Meitou.Modding;
using Meitou.Simulation;

namespace Execution;

/// <summary>
/// Replicated state of the execution system for multiplayer clients: per-faction Execute Neutrals flags, Group executions, and active custom
/// weapon swings so connected clients see both the AI tab state and execution animations.
/// </summary>
public sealed class ExecutionView
{
    public bool DefaultStrangers { get; }
    public bool Group { get; }
    public (int Faction, bool On)[] Factions { get; }
    public (CharacterId Attacker, string TechniqueId, long Start, long Ticks)[] Swings { get; }

    public ExecutionView(bool defaultStrangers, bool group, (int Faction, bool On)[] factions,
        (CharacterId Attacker, string TechniqueId, long Start, long Ticks)[] swings)
    {
        DefaultStrangers = defaultStrangers;
        Group = group;
        Factions = factions;
        Swings = swings;
    }

    public bool StrangersFor(int faction)
    {
        if (faction >= 0)
        {
            foreach (var (f, on) in Factions)
                if (f == faction) return on;
        }
        return DefaultStrangers;
    }

    public (CombatTechnique Technique, float Progress, bool IsAttack)? SwingOf(CharacterId id, long tick)
    {
        foreach (var (attacker, techId, start, ticks) in Swings)
        {
            if (attacker != id || ticks <= 0) continue;
            if (!ExecutionMod.TechniquesById.TryGetValue(techId, out var tech)) return null;
            long into = Math.Max(0, tick - start) % ticks;
            return (tech, into / (float)ticks, true);
        }
        return null;
    }
}

/// <summary>
/// Registers Execution's networked commands and snapshot extra on MeitouClient 0.27.1+ via <see cref="MpBridge"/>. On older single-player builds
/// this is a no-op.
/// </summary>
static class ExecutionNetwork
{
    const string ExtraKey = "execution:state";
    const int MaxAttackers = 256;

    static byte[]? s_lastPayload;
    static ExecutionView? s_lastView;

    public static ExecutionView? LatestView => s_lastView;

    public static void Register(ModContext context)
    {
        if (!MpBridge.Available) return;

        bool ok = true;
        ok &= MpBridge.TryRegisterCommand<ExecuteOrder>(context, "execute-order", WriteExecuteOrder, ReadExecuteOrder, AllowExecuteOrder);
        ok &= MpBridge.TryRegisterCommand<SetExecuteStrangers>(context, "set-execute-strangers", WriteStrangers, ReadStrangers, AllowSeat);
        ok &= MpBridge.TryRegisterCommand<SetGroupExecutions>(context, "set-group-executions", WriteGroup, ReadGroup, AllowSeat);
        ok &= MpBridge.TryRegisterSnapshotExtra<ExecutionView>(context, "state", WriteView, ReadView);
        if (ok)
        {
            MpBridge.TryRegisterSnapshotPublisher(context, "executions-view", _ => ExecutionSystem.Current?.PublishView());
            MpBridge.TryRegisterFrameSync(context, snap =>
            {
                if (ExecutionSystem.Current is null) SyncFromSnapshot(snap);
            });
            context.Log("multiplayer bridge active (3 commands + state view registered)");
        }
    }

    public static ExecutionView? SyncFromSnapshot(WorldSnapshot snapshot)
    {
        if (MpBridge.ReadSnapshotExtra<ExecutionView>(snapshot) is { } extra)
        {
            s_lastView = extra;
            return extra;
        }
        var payload = MpBridge.FindModExtraPayload(snapshot, ExtraKey);
        if (payload is null) return s_lastView;
        if (ReferenceEquals(payload, s_lastPayload) && s_lastView is not null) return s_lastView;

        try
        {
            using var ms = new MemoryStream(payload, writable: false);
            using var br = new BinaryReader(ms);
            s_lastView = ReadView(br);
            s_lastPayload = payload;
        }
        catch
        {
            // Ignore malformed payload
        }
        return s_lastView;
    }

    static bool AllowSeat(World world, SimCommand command) => MpBridge.TrySeatOf(world, command) is not null;

    static bool AllowExecuteOrder(World world, ExecuteOrder order)
    {
        if (order.Attackers.Count == 0 || order.Attackers.Count > MaxAttackers) return false;
        if (MpBridge.TrySeatOf(world, order) is not { } seat) return false;
        foreach (var id in order.Attackers)
            if (MpBridge.MayControlCharacter(world, seat, id)) return true;
        return false;
    }

    static void WriteId(BinaryWriter w, CharacterId id)
    {
        w.Write(id.Slot);
        w.Write(id.Generation);
    }

    static CharacterId ReadId(BinaryReader r) => new(r.ReadInt32(), r.ReadInt32());

    static void WriteExecuteOrder(BinaryWriter w, ExecuteOrder cmd)
    {
        int n = Math.Min(cmd.Attackers.Count, MaxAttackers);
        w.Write(n);
        for (int i = 0; i < n; i++) WriteId(w, cmd.Attackers[i]);
        WriteId(w, cmd.Target);
        byte flags = 0;
        if (cmd.AsJob) flags |= 1;
        if (cmd.Together) flags |= 2;
        if (cmd.Queued) flags |= 4;
        if (cmd.AllNearby) flags |= 8;
        w.Write(flags);
        w.Write(cmd.Limbs);
    }

    static ExecuteOrder ReadExecuteOrder(BinaryReader r, long tick)
    {
        int n = Math.Clamp(r.ReadInt32(), 0, MaxAttackers);
        var attackers = new CharacterId[n];
        for (int i = 0; i < n; i++) attackers[i] = ReadId(r);
        var target = ReadId(r);
        byte flags = r.ReadByte();
        int limbs = r.ReadInt32();
        return new ExecuteOrder(attackers, target)
        {
            Tick = tick,
            AsJob = (flags & 1) != 0,
            Together = (flags & 2) != 0,
            Queued = (flags & 4) != 0,
            AllNearby = (flags & 8) != 0,
            Limbs = limbs,
        };
    }

    static void WriteStrangers(BinaryWriter w, SetExecuteStrangers cmd) => w.Write(cmd.On);

    static SetExecuteStrangers ReadStrangers(BinaryReader r, long tick) => new(r.ReadBoolean()) { Tick = tick };

    static void WriteGroup(BinaryWriter w, SetGroupExecutions cmd) => w.Write(cmd.On);

    static SetGroupExecutions ReadGroup(BinaryReader r, long tick) => new(r.ReadBoolean()) { Tick = tick };

    static void WriteView(BinaryWriter w, ExecutionView view)
    {
        w.Write((byte)1);
        w.Write(view.DefaultStrangers);
        w.Write(view.Group);
        w.Write(view.Factions.Length);
        foreach (var (f, on) in view.Factions)
        {
            w.Write(f);
            w.Write(on);
        }
        w.Write(view.Swings.Length);
        foreach (var (a, tech, start, ticks) in view.Swings)
        {
            WriteId(w, a);
            w.Write(tech);
            w.Write(start);
            w.Write(ticks);
        }
    }

    static ExecutionView ReadView(BinaryReader r)
    {
        _ = r.ReadByte();
        bool def = r.ReadBoolean();
        bool group = r.ReadBoolean();
        int fn = Math.Clamp(r.ReadInt32(), 0, 256);
        var factions = new (int, bool)[fn];
        for (int i = 0; i < fn; i++) factions[i] = (r.ReadInt32(), r.ReadBoolean());
        int sn = Math.Clamp(r.ReadInt32(), 0, 256);
        var swings = new (CharacterId, string, long, long)[sn];
        for (int i = 0; i < sn; i++) swings[i] = (ReadId(r), r.ReadString(), r.ReadInt64(), r.ReadInt64());
        return new ExecutionView(def, group, factions, swings);
    }
}
