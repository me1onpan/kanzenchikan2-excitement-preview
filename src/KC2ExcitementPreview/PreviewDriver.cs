using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KC2ExcitementPreview;

/// 每帧：热键切换显示、找到指针下的命令、把预览交给兴奋度条绘制。
public sealed class PreviewDriver : MonoBehaviour
{
    internal static ExcitementPreviewer Previewer;
    internal static GaugePreview Gauge;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<Key> ToggleKey;

    public PreviewDriver(IntPtr pointer) : base(pointer) { }

    // 游戏的 FSM 在 Update 中写入兴奋度条，须在其后绘制
    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && ToggleKey.Value != Key.None && keyboard[ToggleKey.Value].wasPressedThisFrame) Enabled.Value = !Enabled.Value;

        var mouse = Mouse.current;
        Gauge.Render(Enabled.Value && mouse != null ? Previewer.PreviewFor(Hovered(mouse.position.ReadValue())) : null);
    }

    static GameObject Hovered(Vector2 position)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return null;
        var results = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, results);
        return results.Count > 0 ? results[0].gameObject : null;
    }
}
