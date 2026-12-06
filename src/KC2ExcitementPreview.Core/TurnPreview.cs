namespace KC2ExcitementPreview.Core;

/// 命令配置中写往某个部位兴奋度的一项基础值。
/// <param name="AppliesIntensity">为 false 时该项不受激烈程度影响（游戏中的倍率豁免项）。</param>
public readonly record struct Contribution(float BaseAmount, bool AppliesIntensity);

/// 生效中的命令。
/// <param name="ActingParts">占用的执行部位；与候选命令共享任意一个时会被替换。玩具、装饰等可以不占用。</param>
/// <param name="Amount">每回合为兴奋度带来的量（已计入当前激烈程度）。</param>
public sealed record ActiveCommand(IReadOnlySet<string> ActingParts, float Amount);

/// 玩家正准备执行的命令。
public abstract record Candidate;

/// 为兴奋度带来增量的普通命令。
/// <param name="Intensity">该命令所绑定激烈程度变量的当前值；未绑定时为 1。</param>
/// <param name="DelayedEffect">是否为延后生效的命令（执行当回合不带来增量）。</param>
public sealed record CandidateCommand(
    IReadOnlySet<string> ActingParts,
    IReadOnlyList<Contribution> Contributions,
    float Intensity,
    bool DelayedEffect) : Candidate
{
    /// 该命令每回合为兴奋度带来的量（已计入激烈程度）。
    public float Amount => Contributions.Sum(c => c.AppliesIntensity ? c.BaseAmount * Intensity : c.BaseAmount);
}

/// 警戒周围：兴奋度下降 BaseDrop / OverallIntensity。
/// <param name="OverallIntensity">整体强度的当前值。</param>
public sealed record StayAlert(float BaseDrop, float OverallIntensity) : Candidate;

/// 执行命令前的游戏状态。
public sealed record TurnSnapshot(IReadOnlyList<ActiveCommand> Active, float Excitement, float Cap);

/// 一个回合的兴奋度变化。
/// <param name="Amount">变化量，不小于 0。</param>
/// <param name="IsDrop">为 true 时是兴奋程度减量，否则是兴奋程度增量。</param>
public readonly record struct ExcitementChange(int Amount, bool IsDrop);

public static class TurnPreview
{
    /// 执行候选命令后这一回合的兴奋度变化。
    public static ExcitementChange ThisTurn(TurnSnapshot snapshot, Candidate candidate) => candidate switch
    {
        CandidateCommand command => new(Gain(snapshot, command), false),
        StayAlert stayAlert => new(Drop(snapshot, stayAlert), true),
        _ => throw new ArgumentOutOfRangeException(nameof(candidate)),
    };

    static int Drop(TurnSnapshot snapshot, StayAlert stayAlert)
    {
        // 整体强度为 0 时商为无穷大，Min 取到当前兴奋度；为负时商为负，Max 归零
        var drop = MathF.Min(stayAlert.BaseDrop / stayAlert.OverallIntensity, snapshot.Excitement);
        return (int)MathF.Round(MathF.Max(0f, drop));
    }

    static int Gain(TurnSnapshot snapshot, CandidateCommand candidate)
    {
        var gain = snapshot.Active
            .Where(a => !a.ActingParts.Overlaps(candidate.ActingParts))
            .Sum(a => a.Amount);
        if (!candidate.DelayedEffect) gain += candidate.Amount;

        return (int)MathF.Round(MathF.Min(gain, MathF.Max(0f, snapshot.Cap - snapshot.Excitement)));
    }
}
