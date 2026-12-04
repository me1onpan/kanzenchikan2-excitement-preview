using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Il2CppInterop.Runtime;
using KC2ExcitementPreview.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KC2ExcitementPreview;

/// 一个命令的静态规格，取自 コマンド数値管理 FSM 与 ToggleRuleManager。
sealed class CommandSpec
{
    public Toggle Toggle;
    public IReadOnlySet<string> ActingParts;
    public Contribution[] Contributions;
    public FsmFloat Multiplier; // 未绑定激烈程度时为 null
    public bool DelayedEffect;

    public CandidateCommand ToCandidate() =>
        new(ActingParts, Contributions, Multiplier?.Value ?? 1f, DelayedEffect);
}

/// 当前场景中全部命令的规格，以及兴奋度相关的全局变量。场景切换后需重建。
sealed class CommandCatalog
{
    const string CommandFsmName = "コマンド数値管理";
    const string ExcitementTargetSuffix = "興奮度変化用";

    public PlayMakerFSM Fsm;
    public FsmFloat Excitement;
    public FsmFloat Cap;
    public readonly Dictionary<int, CommandSpec> ByToggle = new();

    /// 场景还没准备好时返回 null。
    public static CommandCatalog TryBuild()
    {
        var fsm = FindCommandFsm();
        var rules = FindRuleManager();
        var globals = FsmVariables.GlobalVariables;
        if (fsm == null || rules == null || globals == null) return null;

        var catalog = new CommandCatalog
        {
            Fsm = fsm,
            Excitement = globals.FindFsmFloat("興奮度"),
            Cap = globals.FindFsmFloat("興奮度上限"),
        };
        if (catalog.Excitement == null || catalog.Cap == null) return null;

        var actingParts = ActingPartsByToggle(rules);
        foreach (var state in fsm.Fsm.States)
        foreach (var action in state.Actions)
        {
            var add = action?.TryCast<UiToggleAddGlobalFloatOnOff>();
            var toggle = add?.toggleGameObject?.Value?.GetComponent<Toggle>();
            if (toggle == null) continue;

            catalog.ByToggle[toggle.GetInstanceID()] = new CommandSpec
            {
                Toggle = toggle,
                ActingParts = actingParts.TryGetValue(toggle.GetInstanceID(), out var parts) ? parts : new HashSet<string>(),
                Contributions = ExcitementContributions(add).ToArray(),
                Multiplier = ResolveMultiplier(fsm, add.multiplierFloat),
                DelayedEffect = add.field_Public_Boolean_0,
            };
        }
        return catalog.ByToggle.Count > 0 ? catalog : null;
    }

    static PlayMakerFSM FindCommandFsm()
    {
        var fsms = PlayMakerFSM.FsmList;
        for (var i = 0; i < fsms.Count; i++)
        {
            var fsm = fsms[i];
            if (fsm != null && fsm.FsmName == CommandFsmName && fsm.gameObject.name == CommandFsmName) return fsm;
        }
        return null;
    }

    static ToggleRuleManager FindRuleManager()
    {
        foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ToggleRuleManager>()))
        {
            var manager = obj.TryCast<ToggleRuleManager>();
            if (manager != null && manager.gameObject.scene.IsValid()) return manager;
        }
        return null;
    }

    /// “人数条件”规则（带分组名的规则）列出了占用各执行部位的命令。
    static Dictionary<int, HashSet<string>> ActingPartsByToggle(ToggleRuleManager rules)
    {
        var result = new Dictionary<int, HashSet<string>>();
        foreach (var rule in rules.field_Public_List_1_ObjectNPublicStLoStLiLo1ToStInLiUnique_0)
        {
            var actingPart = rule.field_Public_String_3;
            if (string.IsNullOrEmpty(actingPart)) continue;
            foreach (var toggle in rule.field_Public_List_1_Toggle_0)
            {
                if (toggle == null) continue;
                var id = toggle.GetInstanceID();
                if (!result.TryGetValue(id, out var parts)) result[id] = parts = new HashSet<string>();
                parts.Add(actingPart);
            }
        }
        return result;
    }

    static IEnumerable<Contribution> ExcitementContributions(UiToggleAddGlobalFloatOnOff add)
    {
        var settings = add.addSettings;
        if (settings == null) yield break;
        for (var i = 0; i < settings.Length; i++)
        {
            var target = settings[i]?.targetFloat;
            if (target == null || !target.Name.EndsWith(ExcitementTargetSuffix)) continue;
            var ignored = i == add.ignoreMultiplierIndex || i == add.ignoreMultiplierIndex2;
            yield return new Contribution(settings[i].addValue, !ignored);
        }
    }

    static FsmFloat ResolveMultiplier(PlayMakerFSM fsm, FsmFloat multiplier)
    {
        if (multiplier == null || !multiplier.UseVariable || string.IsNullOrEmpty(multiplier.Name)) return null;
        return FsmVariables.GlobalVariables.FindFsmFloat(multiplier.Name) ?? fsm.FsmVariables.FindFsmFloat(multiplier.Name);
    }
}
