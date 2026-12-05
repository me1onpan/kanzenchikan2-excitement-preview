using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KC2ExcitementPreview;

/// 在兴奋度条上绘制预览段，并在游戏自带的兴奋度数值后面接上 +N。
sealed class GaugePreview
{
    const string FillPath = "メインUI/メインUI調整/ゲージ/興奮度/興奮度ゲージ";
    const string NumberName = "数値";
    // 游戏的 興奮度ゲージ反映/興奮度監視 以 興奮度 / 1000 作为填充量
    const float FillScale = 1000f;
    const float BreathPeriod = 1.2f;
    const float MinAlpha = 0.35f;
    const float MaxAlpha = 0.7f;

    readonly ManualLogSource _log;
    readonly HashSet<string> _reportedErrors = new();
    Image _fill;
    TextMeshProUGUI _number;
    Image _segment;
    TextMeshProUGUI _gainText;
    float _nextAttachAttempt;

    public GaugePreview(ManualLogSource log) => _log = log;

    /// 每帧调用一次，且须在 LateUpdate 中调用（游戏的 FSM 在 Update 中写入填充量与数值）。
    /// gain 为 null 时隐藏预览。永不抛异常：内部错误只记录一次日志。
    public void Render(int? gain)
    {
        try
        {
            if (gain is not { } g || !EnsureAttached())
            {
                Hide();
                return;
            }

            // 预览段垫在真实填充下面，露出的部分就是本回合的增量；超出条顶由 fillAmount 自行截断
            _segment.fillAmount = _fill.fillAmount + g / FillScale;
            var wave = (MathF.Sin(Time.unscaledTime * 2f * MathF.PI / BreathPeriod) + 1f) / 2f;
            _segment.color = new Color(1f, 1f, 1f, MinAlpha + (MaxAlpha - MinAlpha) * wave);

            // 透明的原数值只用来占位，使 +N 正好排在它后面（TMP 没有 </alpha>，须用 <alpha=#FF> 恢复）
            _gainText.text = $"<alpha=#00>{_number.text}<alpha=#FF> +{g}";
            _gainText.color = _number.color;
            _gainText.enableVertexGradient = _number.enableVertexGradient;
            _gainText.colorGradient = _number.colorGradient;

            _segment.gameObject.SetActive(true);
            _gainText.gameObject.SetActive(true);
        }
        catch (Exception e)
        {
            if (_reportedErrors.Add(e.Message)) _log.LogError(e);
            Hide();
        }
    }

    void Hide()
    {
        if (_segment != null) _segment.gameObject.SetActive(false);
        if (_gainText != null) _gainText.gameObject.SetActive(false);
    }

    /// 场景切换后游戏 UI 被销毁，需重新定位并重建；找不到时每秒重试一次。
    bool EnsureAttached()
    {
        if (_fill != null && _number != null && _segment != null && _gainText != null) return true;
        if (Time.unscaledTime < _nextAttachAttempt) return false;
        _nextAttachAttempt = Time.unscaledTime + 1f;

        var fillObject = GameObject.Find(FillPath);
        var numberObject = fillObject?.transform.parent.Find(NumberName);
        _fill = fillObject?.GetComponent<Image>();
        _number = numberObject?.GetComponent<TextMeshProUGUI>();
        if (_fill == null || _number == null) return false;

        _segment = CreateSegment(_fill);
        _gainText = CreateGainText(_number);
        _log.LogInfo("已挂载到兴奋度条。");
        return true;
    }

    // 不用 Instantiate：真实填充上挂着游戏的 FSM 和带提示的子对象，复制会把它们一起带过来
    static Image CreateSegment(Image fill)
    {
        var segment = CreateSibling<Image>("兴奋度预览段", fill.rectTransform);
        segment.transform.SetSiblingIndex(fill.transform.GetSiblingIndex());
        segment.sprite = fill.sprite;
        segment.type = Image.Type.Filled;
        segment.fillMethod = fill.fillMethod;
        segment.fillOrigin = fill.fillOrigin;
        segment.raycastTarget = false;
        return segment;
    }

    static TextMeshProUGUI CreateGainText(TextMeshProUGUI number)
    {
        var text = CreateSibling<TextMeshProUGUI>("兴奋度预览增量", number.rectTransform);
        text.transform.SetSiblingIndex(number.transform.GetSiblingIndex() + 1);
        text.font = number.font;
        text.fontSharedMaterial = number.fontSharedMaterial;
        text.fontSize = number.fontSize;
        text.fontStyle = number.fontStyle;
        text.characterSpacing = number.characterSpacing;
        text.alignment = number.alignment;
        text.richText = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    static T CreateSibling<T>(string name, RectTransform template) where T : Component
    {
        var gameObject = new GameObject(name);
        gameObject.SetActive(false);
        var rect = gameObject.AddComponent<RectTransform>();
        rect.SetParent(template.parent, false);
        rect.anchorMin = template.anchorMin;
        rect.anchorMax = template.anchorMax;
        rect.pivot = template.pivot;
        rect.anchoredPosition = template.anchoredPosition;
        rect.sizeDelta = template.sizeDelta;
        rect.localRotation = template.localRotation;
        rect.localScale = template.localScale;
        return gameObject.AddComponent<T>();
    }
}
