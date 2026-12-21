using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Combat;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace Execution;

/// <summary>
/// The mod's entry: registers the execution system, the Executing job, the weapon swings and the interface (the right-click menu row, the limb
/// menu and the AI tab's Execute Neutrals option), all through the game's mod hooks; the mod patches nothing.
/// </summary>
public sealed partial class ExecutionMod : IMod
{
    /// <summary>
    /// The execution swing each weapon kind plays (the game's COMBAT_TECHNIQUE records): heavy weapons, hackers, blunt weapons, polearms and
    /// sabres chop down, katanas cut down, bare hands kick; other kinds keep the prison executioners' chop.
    /// </summary>
    static readonly (WeaponCategory Kind, string Technique)[] SwingByKind =
    [
        (WeaponCategory.Heavy, "heavy downcut v2"), (WeaponCategory.Hackers, "heavy downcut v2"), (WeaponCategory.Blunt, "heavy downcut v2"),
        (WeaponCategory.Polearms, "heavy downcut v2"), (WeaponCategory.Sabres, "heavy downcut v2"), (WeaponCategory.Katanas, "Downward combo"),
        (WeaponCategory.Unarmed, "ma kicklow"),
    ];

    /// <summary>
    /// The mod's context, kept for the interface to queue its orders.
    /// </summary>
    internal static ModContext? Context { get; private set; }

    internal static ExecutionSettings Settings { get; } = new();

    /// <summary>
    /// The execution swings of each weapon kind (<see cref="WeaponCategory"/> as a number), preferred first then playable attack fallbacks, read
    /// from the game data.
    /// </summary>
    internal static Dictionary<int, CombatTechnique[]> Swings { get; } = [];

    /// <summary>
    /// Every loaded swing technique by its record string identifier, for multiplayer replicas decoding active swings.
    /// </summary>
    internal static Dictionary<string, CombatTechnique> TechniquesById { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers the execution system (after every standard system, so its slow step sees the tick's combat), the Executing job (named in the
    /// jobs panel and saved by the game), the swing the animation plays while chopping, and the interface.
    /// </summary>
    public void Initialize(ModContext context)
    {
        Context = context;
        bool hasCatalog = ExecutionText.Register(context);
        context.AddSettings(Settings).Changed += _ => SyncGroup();
        context.AddSystem("executions", SystemFactory(context), SystemAnchor.End);
        context.AddJobType(ExecutionSystem.Row, hasCatalog ? ExecutionSystem.JobName : ExecutionText.Tr(ExecutionSystem.JobName));
        LoadSwings(context);
        context.AddCombatMove(Swing);
        context.AddUi(new MaimMenu());
        ExecutionNetwork.Register(context);
    }

    /// <summary>
    /// The execution system's factory for the running game: the chooser registry's (code-mod API 3) from Execution.Chooser.dll beside the mod
    /// when the game has the registry, else the decision system's.
    /// </summary>
    static Func<SystemBuildContext, ITickSystem> SystemFactory(ModContext context)
    {
        if (typeof(DecisionSystem).Assembly.GetType("Meitou.Simulation.Ai.ChooserRegistry") is null) return LegacyFactory();

        var load = AssemblyLoadContext.GetLoadContext(typeof(ExecutionMod).Assembly) ?? AssemblyLoadContext.Default;
        var chooser = load.LoadFromAssemblyPath(Path.Combine(context.Folder, "Execution.Chooser.dll"));
        return chooser.GetType("Execution.ExecutionSystemChooser", throwOnError: true)!.GetMethod("Create")!
            .CreateDelegate<Func<SystemBuildContext, ITickSystem>>();
    }

    /// <summary>
    /// The decision system's factory, apart so that a game with the chooser registry never loads <see cref="ExecutionSystemLegacy"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Func<SystemBuildContext, ITickSystem> LegacyFactory() => ExecutionSystemLegacy.Create;

    /// <summary>
    /// Reads each weapon kind's preferred swing technique and attack fallbacks from the game data; if a character's rig cannot play the preferred
    /// clip (for instance under a combat animation or race mod), <see cref="ExecutionSystem"/> falls through to a playable attack for that weapon
    /// kind or keeps the plain chop.
    /// </summary>
    static void LoadSwings(ModContext context)
    {
        var all = context.Data
            .OfType(FcsRecordType.CombatTechnique)
            .OrderBy(r => r.StringId, StringComparer.Ordinal)
            .Select(r => (BaseName: r.BaseName, Technique: CombatTechnique.From(r)))
            .ToArray();
        foreach (var (kind, name) in SwingByKind)
        {
            var want = WeaponCategories.TechniqueKind((int)kind);
            var list = new List<CombatTechnique>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (_, t) in all.Where(x => x.BaseName == name || x.Technique.Name == name).OrderBy(x => x.Technique.Disabled))
                if (seen.Add(t.StringId)) list.Add(t);
            if (list.Count == 0)
                context.LogError($"no combat technique '{name}': {kind} executions use a fallback swing or the plain chop");
            foreach (var (_, t) in all)
            {
                if (t.Disabled || t.IsBlock || t.IsDodge || t.IsStumbleDodge || t.IsProne || t.Animal > 8 || t.Blows <= 0) continue;
                if ((t.Kinds & want) == 0 || !seen.Add(t.StringId)) continue;
                list.Add(t);
            }
            if (list.Count > 0)
            {
                Swings[(int)kind] = [.. list];
                foreach (var t in list) TechniquesById[t.StringId] = t;
            }
        }
    }

    /// <summary>
    /// The combat move the animation plays for <paramref name="id"/>: its execution swing while it chops, else none. Read-only and thread-safe,
    /// from the swings the system's serial step set (<see cref="ExecutionSystem.SwingOf"/>).
    /// </summary>
    static CombatMove? Swing(World world, CharacterId id, long tick) =>
        (ExecutionSystem.Current?.SwingOf(id, tick) ?? ExecutionNetwork.LatestView?.SwingOf(id, tick)) is { } swing
            ? new CombatMove(swing.Technique, swing.Progress)
            : null;
}

partial class ExecutionMod
{
    /// <summary>
    /// Queues the Group executions setting for the simulation when its copy differs (interface thread). Called when the setting changes and
    /// whenever the player opens the Violence menu or the squad AI tab, so a loaded save takes this machine's setting before it matters.
    /// </summary>
    internal static void SyncGroup()
    {
        if (Context is not { } context) return;
        bool on = Settings.GroupExecutions;
        bool? current = ExecutionSystem.Current is { } system ? system.Group : ExecutionNetwork.LatestView?.Group;
        if (current is null || current.Value != on) context.Enqueue(new SetGroupExecutions(on) { Tick = context.Tick });
    }
}

sealed class ExecutionSettings
{
    volatile bool _groupExecutions;

    [Setting("Group executions", Hint = "An Execute order sends all eligible selected squadmates. The Executing job helps with an execution only when it has no unclaimed target in range.")]
    public bool GroupExecutions
    {
        get => _groupExecutions;
        set => _groupExecutions = value;
    }
}
