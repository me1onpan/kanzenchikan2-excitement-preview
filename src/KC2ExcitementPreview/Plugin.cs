using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine.InputSystem;

namespace KC2ExcitementPreview;

[BepInPlugin("kanzenchikan2.excitement-preview", "KC2 Excitement Preview", "0.1.0")]
public sealed class Plugin : BasePlugin
{
    public override void Load()
    {
        PreviewOverlay.Enabled = Config.Bind("General", "Enabled", true, "是否在悬停命令时显示兴奋度增量预览。");
        PreviewOverlay.ToggleKey = Config.Bind("General", "ToggleKey", Key.F8, "切换预览显示的热键（Input System 键名）。");
        PreviewOverlay.Previewer = new ExcitementPreviewer(Log);
        AddComponent<PreviewOverlay>();
        Log.LogInfo("KC2 Excitement Preview 已加载。");
    }
}
