using KC2ExcitementPreview.Core;

namespace KC2ExcitementPreview.Core.Tests;

public class TurnPreviewTests
{
    static readonly HashSet<string> LeftHand = new() { "←手" };

    static TurnSnapshot Snapshot(
        IReadOnlyList<ActiveCommand>? active = null,
        float excitement = 0f,
        float cap = 100000f) =>
        new(active ?? Array.Empty<ActiveCommand>(), excitement, cap);

    static CandidateCommand Candidate(
        float baseAmount,
        float intensity = 1f,
        IReadOnlySet<string>? actingParts = null,
        bool delayedEffect = false) =>
        new(actingParts ?? LeftHand, new[] { new Contribution(baseAmount, true) }, intensity, delayedEffect);

    static ExcitementChange Gain(int amount) => new(amount, false);

    [Fact]
    public void 命令基础值按激烈程度放大()
    {
        Assert.Equal(Gain(15), TurnPreview.ThisTurn(Snapshot(), Candidate(10f, intensity: 1.5f)));
    }

    [Fact]
    public void 与候选命令共享执行部位的生效中的命令被替换_其余照常计入()
    {
        var active = new[]
        {
            new ActiveCommand(new HashSet<string> { "←手", "→手", "ちんぽ" }, 80f),
            new ActiveCommand(new HashSet<string> { "口" }, 7f),
            new ActiveCommand(new HashSet<string>(), 50f), // 已放置的玩具不占执行部位
        };

        Assert.Equal(Gain(67), TurnPreview.ThisTurn(Snapshot(active), Candidate(10f)));
    }

    [Fact]
    public void 倍率豁免项不受激烈程度影响()
    {
        var candidate = new CandidateCommand(
            LeftHand,
            new[] { new Contribution(10f, true), new Contribution(4f, false) },
            Intensity: 2f,
            DelayedEffect: false);

        Assert.Equal(Gain(24), TurnPreview.ThisTurn(Snapshot(), candidate));
    }

    [Fact]
    public void 延后生效的命令当回合不计入自身()
    {
        var active = new[] { new ActiveCommand(new HashSet<string>(), 50f) };
        var candidate = Candidate(40f, intensity: 2f, actingParts: new HashSet<string> { "ちんぽ" }, delayedEffect: true);

        Assert.Equal(Gain(50), TurnPreview.ThisTurn(Snapshot(active), candidate));
    }

    [Fact]
    public void 增量按当前上限截断()
    {
        Assert.Equal(Gain(5), TurnPreview.ThisTurn(Snapshot(excitement: 795f, cap: 800f), Candidate(12f)));
    }

    [Fact]
    public void 警戒周围的减量为基础值除以整体强度_生效中的命令不计入()
    {
        var active = new[] { new ActiveCommand(new HashSet<string>(), 50f) };

        Assert.Equal(new ExcitementChange(50, true), TurnPreview.ThisTurn(Snapshot(active, excitement: 735f), new StayAlert(100f, 2f)));
    }

    [Fact]
    public void 警戒周围的减量最多降到0()
    {
        Assert.Equal(new ExcitementChange(30, true), TurnPreview.ThisTurn(Snapshot(excitement: 30f), new StayAlert(100f, 1f)));
    }
}
