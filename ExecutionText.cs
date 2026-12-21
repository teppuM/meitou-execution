using System.Reflection;
using Meitou.Localisation;
using Meitou.Modding;

namespace Execution;

/// <summary>
/// Per-language text lookup for Execution (Russian, French, Spanish, Simplified Chinese). Compiled against MeitouClient 0.21.0 using
/// <see cref="Loc.Language"/> directly, and bridges to <c>ModContext.AddTranslations</c> by reflection on 0.23.0+
/// so <c>[Setting]</c> captions and job rows translate automatically without raising the minimum game version.
/// </summary>
internal static class ExecutionText
{
    const string GroupHint =
        "An Execute order sends all eligible selected squadmates. The Executing job helps with an execution only when it has no unclaimed target in range.";

    static readonly Dictionary<string, string> Ru = new(StringComparer.Ordinal)
    {
        ["Violence..."] = "Расправа...",
        ["Execute"] = "Казнить",
        ["Execute all"] = "Казнить всех",
        ["Left Arm"] = "Левая рука",
        ["Right Arm"] = "Правая рука",
        ["Both Arms"] = "Обе руки",
        ["Left Leg"] = "Левая нога",
        ["Right Leg"] = "Правая нога",
        ["Both Legs"] = "Обе ноги",
        ["All Limbs"] = "Все конечности",
        ["Executing"] = "Казнь",
        ["Execute Neutrals"] = "Казнить нейтралов",
        [UiRows.NeutralsTipText] =
            "Персонажи с задачей «Казнь» будут добивать не только врагов, но и поверженных нейтралов. Их фракции станут враждебными, а стража сочтет это убийством.",
        ["Group executions"] = "Групповые казни",
        [GroupHint] =
            "Приказ «Казнить» отправляет всех подходящих выбранных бойцов отряда. Задача «Казнь» помогает союзнику только тогда, когда поблизости нет свободной цели.",
        ["Can't reach them."] = "Не подобраться.",
    };

    static readonly Dictionary<string, string> Fr = new(StringComparer.Ordinal)
    {
        ["Violence..."] = "Violence...",
        ["Execute"] = "Exécuter",
        ["Execute all"] = "Tout exécuter",
        ["Left Arm"] = "Bras gauche",
        ["Right Arm"] = "Bras droit",
        ["Both Arms"] = "Les deux bras",
        ["Left Leg"] = "Jambe gauche",
        ["Right Leg"] = "Jambe droite",
        ["Both Legs"] = "Les deux jambes",
        ["All Limbs"] = "Tous les membres",
        ["Executing"] = "Exécution",
        ["Execute Neutrals"] = "Exécuter les neutres",
        [UiRows.NeutralsTipText] =
            "Les personnages ayant la tâche Exécution achèveront aussi les neutres à terre, pas seulement les ennemis. Leurs factions deviendront hostiles et les gardes témoins qualifieront l'acte de meurtre.",
        ["Group executions"] = "Exécutions en groupe",
        [GroupHint] =
            "Un ordre Exécuter envoie tous les membres sélectionnés éligibles. La tâche Exécution n'aide à une exécution que lorsqu'aucune cible libre n'est à portée.",
        ["Can't reach them."] = "Impossible de l'atteindre.",
    };

    static readonly Dictionary<string, string> Es = new(StringComparer.Ordinal)
    {
        ["Violence..."] = "Violencia...",
        ["Execute"] = "Ejecutar",
        ["Execute all"] = "Ejecutar a todos",
        ["Left Arm"] = "Brazo izquierdo",
        ["Right Arm"] = "Brazo derecho",
        ["Both Arms"] = "Ambos brazos",
        ["Left Leg"] = "Pierna izquierda",
        ["Right Leg"] = "Pierna derecha",
        ["Both Legs"] = "Ambas piernas",
        ["All Limbs"] = "Todas las extremidades",
        ["Executing"] = "Ejecutando",
        ["Execute Neutrals"] = "Ejecutar neutrales",
        [UiRows.NeutralsTipText] =
            "Los personajes con la tarea Ejecutando también rematarán a neutrales caídos, no solo a enemigos. Sus facciones se volverán hostiles y los guardias que lo vean lo considerarán asesinato.",
        ["Group executions"] = "Ejecuciones en grupo",
        [GroupHint] =
            "Una orden de Ejecutar envía a todos los miembros seleccionados aptos. La tarea Ejecutando solo ayuda en una ejecución cuando no hay otro objetivo libre al alcance.",
        ["Can't reach them."] = "No puedo alcanzarlo.",
    };

    static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        ["Violence..."] = "暴力...",
        ["Execute"] = "处决",
        ["Execute all"] = "全部处决",
        ["Left Arm"] = "左臂",
        ["Right Arm"] = "右臂",
        ["Both Arms"] = "双臂",
        ["Left Leg"] = "左腿",
        ["Right Leg"] = "右腿",
        ["Both Legs"] = "双腿",
        ["All Limbs"] = "所有肢体",
        ["Executing"] = "处决中",
        ["Execute Neutrals"] = "处决中立者",
        [UiRows.NeutralsTipText] =
            "拥有“处决中”工作的角色不仅会处决倒地的敌人，也会处决倒地的中立者。他们的派系会变得敌对，目睹此事的守卫会视之为谋杀。",
        ["Group executions"] = "集体处决",
        [GroupHint] =
            "“处决”命令会派出所有符合条件的选中队员。只有当范围内没有其他未被认领的目标时，“处决中”工作才会协助他人的处决。",
        ["Can't reach them."] = "我够不着他们。",
    };

    static Dictionary<string, string>? ActiveTable()
    {
        string code = Loc.Language.Code ?? "";
        if (code.StartsWith("ru", StringComparison.OrdinalIgnoreCase)) return Ru;
        if (code.StartsWith("fr", StringComparison.OrdinalIgnoreCase)) return Fr;
        if (code.StartsWith("es", StringComparison.OrdinalIgnoreCase)) return Es;
        if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return Zh;
        return null;
    }

    public static string Tr(string english) =>
        ActiveTable() is { } table && table.TryGetValue(english, out var translated) ? translated : english;

    /// <summary>
    /// Registers the active language dictionary with <c>ModContext.AddTranslations</c> when running on MeitouClient 0.23.0+.
    /// Returns true when the engine catalogue hook handled registration.
    /// </summary>
    public static bool Register(ModContext context)
    {
        var method = typeof(ModContext).GetMethod(
            "AddTranslations",
            BindingFlags.Public | BindingFlags.Instance,
            [typeof(string), typeof(IEnumerable<KeyValuePair<string, string>>), typeof(string)]);
        if (method is null) return false;

        method.Invoke(context, ["ru", Ru, null]);
        method.Invoke(context, ["fr", Fr, null]);
        method.Invoke(context, ["es", Es, null]);
        method.Invoke(context, ["zh", Zh, null]);
        return true;
    }
}
