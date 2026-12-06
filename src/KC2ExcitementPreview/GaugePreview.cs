using BepInEx.Logging;
using KC2ExcitementPreview.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace KC2ExcitementPreview;

/// 在兴奋度条上绘制预览段，并在游戏自带的兴奋度数值后面接上 +N 或 -N。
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
    RectMask2D _dropMask;
    Image _dropOverlay;
    TextMeshProUGUI _previewNumber;
    float _nextAttachAttempt;

    public GaugePreview(ManualLogSource log) => _log = log;

    /// 每帧调用一次，且须在 LateUpdate 中调用（游戏的 FSM 在 Update 中写入填充量与数值）。
    /// change 为 null 时隐藏预览。永不抛异常：内部错误只记录一次日志。
    public void Render(ExcitementChange? change)
    {
        try
        {
            if (change is not { } c || !EnsureAttached())
            {
                Hide();
                return;
            }

            var wave = (MathF.Sin(Time.unscaledTime * 2f * MathF.PI / BreathPeriod) + 1f) / 2f;
            var alpha = MinAlpha + (MaxAlpha - MinAlpha) * wave;
            if (c.IsDrop)
            {
                _segment.gameObject.SetActive(false);
                RenderDrop(c.Amount / FillScale, alpha);
            }
            else
            {
                _dropMask.gameObject.SetActive(false);
                // 预览段垫在真实填充下面，露出的部分就是本回合的增量；超出条顶由 fillAmount 自行截断
                _segment.fillAmount = _fill.fillAmount + c.Amount / FillScale;
                _segment.color = new Color(1f, 1f, 1f, alpha);
                _segment.gameObject.SetActive(true);
            }

            // 透明的原数值只用来占位，使 +N / -N 正好排在它后面（TMP 没有 </alpha>，须用 <alpha=#FF> 恢复）
            _previewNumber.text = $"<alpha=#00>{_number.text}<alpha=#FF> {(c.IsDrop ? '-' : '+')}{c.Amount}";
            _previewNumber.color = _number.color;
            _previewNumber.enableVertexGradient = _number.enableVertexGradient;
            _previewNumber.colorGradient = _number.colorGradient;
            _previewNumber.gameObject.SetActive(true);
        }
        catch (Exception e)
        {
            if (_reportedErrors.Add(e.Message)) _log.LogError(e);
            Hide();
        }
    }

    /// 深色覆盖层盖在真实填充上，用遮罩的 padding 只露出会被扣掉的那一截。
    void RenderDrop(float drop, float alpha)
    {
        var vertical = _fill.fillMethod == Image.FillMethod.Vertical;
        if (!vertical && _fill.fillMethod != Image.FillMethod.Horizontal)
        {
            if (_reportedErrors.Add("fillMethod")) _log.LogWarning($"兴奋度条的填充方式为 {_fill.fillMethod}，不绘制减量预览段。");
            _dropMask.gameObject.SetActive(false);
            return;
        }

        var high = _fill.fillAmount;
        var low = MathF.Max(0f, high - drop);
        if (high <= low)
        {
            _dropMask.gameObject.SetActive(false);
            return;
        }

        // Image 只在 sprite 的不透明区内填充，先换算出该区沿填充方向的起止比例
        var (inset, outset) = (0f, 0f);
        if (_fill.sprite != null)
        {
            var spritePadding = DataUtility.GetPadding(_fill.sprite);
            var spriteSize = _fill.sprite.rect.size;
            (inset, outset) = vertical
                ? (spritePadding.y / spriteSize.y, spritePadding.w / spriteSize.y)
                : (spritePadding.x / spriteSize.x, spritePadding.z / spriteSize.x);
        }
        var drawn = 1f - inset - outset;
        // fillOrigin 为 0 时从下（左）往上（右）填充，为 1 时反向；inset/outset 固定在下（左）/上（右）侧；padding 作用于根 Canvas 空间
        var canvasRect = _dropMask.canvasRect;
        var length = vertical ? canvasRect.height : canvasRect.width;
        var (start, end) = (low * drawn, (1f - high) * drawn);
        if (_fill.fillOrigin == 1) (start, end) = (end, start);
        var (near, far) = ((inset + start) * length, (outset + end) * length);
        _dropMask.padding = vertical
            ? new Vector4(0f, near, 0f, far)
            : new Vector4(near, 0f, far, 0f);

        _dropOverlay.fillAmount = high;
        _dropOverlay.color = new Color(0f, 0f, 0f, alpha);
        _dropMask.gameObject.SetActive(true);
    }

    void Hide()
    {
        if (_segment != null) _segment.gameObject.SetActive(false);
        if (_dropMask != null) _dropMask.gameObject.SetActive(false);
        if (_previewNumber != null) _previewNumber.gameObject.SetActive(false);
    }

    /// 场景切换后游戏 UI 被销毁，需重新定位并重建；找不到时每秒重试一次。
    bool EnsureAttached()
    {
        if (_fill != null && _number != null && _segment != null && _dropMask != null && _dropOverlay != null && _previewNumber != null) return true;
        if (Time.unscaledTime < _nextAttachAttempt) return false;
        _nextAttachAttempt = Time.unscaledTime + 1f;

        var fillObject = GameObject.Find(FillPath);
        var numberObject = fillObject?.transform.parent.Find(NumberName);
        _fill = fillObject?.GetComponent<Image>();
        _number = numberObject?.GetComponent<TextMeshProUGUI>();
        if (_fill == null || _number == null) return false;

        _segment = CreateSegment(_fill);
        (_dropMask, _dropOverlay) = CreateDropOverlay(_fill);
        _previewNumber = CreatePreviewNumber(_number);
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

    static (RectMask2D, Image) CreateDropOverlay(Image fill)
    {
        var mask = CreateSibling<RectMask2D>("兴奋度减量预览遮罩", fill.rectTransform);
        mask.transform.SetSiblingIndex(fill.transform.GetSiblingIndex() + 1);

        var overlayObject = new GameObject("兴奋度减量预览段");
        var rect = overlayObject.AddComponent<RectTransform>();
        rect.SetParent(mask.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var overlay = overlayObject.AddComponent<Image>();
        overlay.sprite = fill.sprite;
        overlay.type = Image.Type.Filled;
        overlay.fillMethod = fill.fillMethod;
        overlay.fillOrigin = fill.fillOrigin;
        overlay.raycastTarget = false;
        return (mask, overlay);
    }

    static TextMeshProUGUI CreatePreviewNumber(TextMeshProUGUI number)
    {
        var text = CreateSibling<TextMeshProUGUI>("兴奋度预览数值", number.rectTransform);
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
