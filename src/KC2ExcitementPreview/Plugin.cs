using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine.InputSystem;

namespace KC2ExcitementPreview;

[BepInPlugin("kanzenchikan2.excitement-preview", "KC2 Excitement Preview", "0.2.1")]
public sealed class Plugin : BasePlugin
{
    public override void Load()
    {
        PreviewDriver.Enabled = Config.Bind("General", "Enabled", true, "是否在悬停指令时显示兴奋程度增量预览。");
        PreviewDriver.ToggleKey = Config.Bind("General", "ToggleKey", Key.F8, "切换预览显示的热键（Input System 键名）。");
        PreviewDriver.Previewer = new ExcitementPreviewer(Log);
        PreviewDriver.Gauge = new GaugePreview(Log);
        AddComponent<PreviewDriver>();
        Log.LogInfo("KC2 Excitement Preview 已加载。");
    }
}
