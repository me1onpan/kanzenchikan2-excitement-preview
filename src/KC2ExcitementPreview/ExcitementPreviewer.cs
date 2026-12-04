using BepInEx.Logging;
using KC2ExcitementPreview.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KC2ExcitementPreview;

sealed class ExcitementPreviewer
{
    readonly ManualLogSource _log;
    readonly HashSet<string> _reportedErrors = new();
    CommandCatalog _catalog;
    float _nextBuildAttempt;

    public ExcitementPreviewer(ManualLogSource log) => _log = log;

    /// hovered 为指针下的 UI 对象。返回 null 表示不显示预览：
    /// 不是命令、命令已生效（会被解除）、不可交互、或游戏状态不可读。
    /// 永不抛异常：内部错误只记录一次日志并返回 null。
    public Preview? PreviewFor(GameObject hovered)
    {
        try
        {
            var toggle = hovered != null ? hovered.GetComponentInParent<Toggle>() : null;
            if (toggle == null || toggle.isOn || !toggle.IsInteractable()) return null;

            var catalog = CurrentCatalog();
            if (catalog == null || !catalog.ByToggle.TryGetValue(toggle.GetInstanceID(), out var spec)) return null;

            var active = catalog.ByToggle.Values
                .Where(s => s.Toggle != null && s.Toggle.isOn)
                .Select(s => new ActiveCommand(s.ActingParts, s.ToCandidate().Amount))
                .ToList();
            var snapshot = new TurnSnapshot(active, catalog.Excitement.Value, catalog.Cap.Value);
            return TurnGain.Preview(snapshot, spec.ToCandidate());
        }
        catch (Exception e)
        {
            if (_reportedErrors.Add(e.Message)) _log.LogError(e);
            return null;
        }
    }

    CommandCatalog CurrentCatalog()
    {
        if (_catalog != null && _catalog.Fsm != null) return _catalog;
        if (Time.unscaledTime < _nextBuildAttempt) return null;

        _nextBuildAttempt = Time.unscaledTime + 1f;
        _catalog = CommandCatalog.TryBuild();
        if (_catalog != null) _log.LogInfo($"已读取 {_catalog.ByToggle.Count} 个命令的规格。");
        return _catalog;
    }
}
