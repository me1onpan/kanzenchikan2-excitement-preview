using BepInEx.Configuration;
using KC2ExcitementPreview.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KC2ExcitementPreview;

/// 每帧：热键切换显示、找到指针下的命令、在光标旁绘制预览。
public sealed class PreviewOverlay : MonoBehaviour
{
    internal static ExcitementPreviewer Previewer;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<Key> ToggleKey;

    string _text;
    Vector2 _pointer;
    GUIStyle _style;

    public PreviewOverlay(IntPtr pointer) : base(pointer) { }

    void Update()
    {
        _text = null;
        var keyboard = Keyboard.current;
        if (keyboard != null && ToggleKey.Value != Key.None && keyboard[ToggleKey.Value].wasPressedThisFrame) Enabled.Value = !Enabled.Value;

        var mouse = Mouse.current;
        if (!Enabled.Value || mouse == null) return;

        _pointer = mouse.position.ReadValue();
        var preview = Previewer.PreviewFor(Hovered(_pointer));
        if (preview is { } p)
            _text = p.FollowingTurns is { } following ? $"+{p.ThisTurn} → +{following}" : $"+{p.ThisTurn}";
    }

    void OnGUI()
    {
        if (_text == null) return;
        _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };

        // Input System 的坐标原点在左下，IMGUI 在左上；靠近右、下边缘时改到光标另一侧
        var size = _style.CalcSize(new GUIContent(_text));
        var x = _pointer.x + 18f;
        var y = Screen.height - _pointer.y + 6f;
        if (x + size.x > Screen.width) x = _pointer.x - 18f - size.x;
        if (y + size.y > Screen.height) y = Screen.height - _pointer.y - 6f - size.y;
        var rect = new Rect(x, y, size.x, size.y);
        _style.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _text, _style);
        _style.normal.textColor = new Color(1f, 0.55f, 0.75f);
        GUI.Label(rect, _text, _style);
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
