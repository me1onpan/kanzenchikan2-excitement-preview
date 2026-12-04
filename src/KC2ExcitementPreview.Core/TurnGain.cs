namespace KC2ExcitementPreview.Core;

/// 命令配置中写往某个部位兴奋度的一项基础值。
/// <param name="AppliesIntensity">为 false 时该项不受激烈程度影响（游戏中的倍率豁免项）。</param>
public readonly record struct Contribution(float BaseAmount, bool AppliesIntensity);

/// 生效中的命令。
/// <param name="ActingParts">占用的执行部位；与候选命令共享任意一个时会被替换。玩具、装饰等可以不占用。</param>
/// <param name="Amount">每回合为兴奋度带来的量（已计入当前激烈程度）。</param>
public sealed record ActiveCommand(IReadOnlySet<string> ActingParts, float Amount);

/// 玩家正准备执行的命令。
/// <param name="Intensity">该命令所绑定激烈程度变量的当前值；未绑定时为 1。</param>
/// <param name="DelayedEffect">是否为延后生效的命令（执行当回合不带来增量）。</param>
public sealed record CandidateCommand(
    IReadOnlySet<string> ActingParts,
    IReadOnlyList<Contribution> Contributions,
    float Intensity,
    bool DelayedEffect)
{
    /// 该命令每回合为兴奋度带来的量（已计入激烈程度）。
    public float Amount => Contributions.Sum(c => c.AppliesIntensity ? c.BaseAmount * Intensity : c.BaseAmount);
}

/// 执行命令前的游戏状态。
public sealed record TurnSnapshot(IReadOnlyList<ActiveCommand> Active, float Excitement, float Cap);

/// <param name="ThisTurn">执行后这一回合的兴奋度增量。</param>
/// <param name="FollowingTurns">延后生效的命令此后每回合的增量（假定状态不变）；其它命令为 null。</param>
public readonly record struct Preview(int ThisTurn, int? FollowingTurns);

public static class TurnGain
{
    public static Preview Preview(TurnSnapshot snapshot, CandidateCommand candidate)
    {
        var others = snapshot.Active
            .Where(a => !a.ActingParts.Overlaps(candidate.ActingParts))
            .Sum(a => a.Amount);
        var own = candidate.Amount;

        if (!candidate.DelayedEffect)
            return new Preview(Round(Clamped(others + own, snapshot.Excitement, snapshot.Cap)), null);

        var thisTurn = Clamped(others, snapshot.Excitement, snapshot.Cap);
        int? following = own == 0f ? null : Round(Clamped(others + own, snapshot.Excitement + thisTurn, snapshot.Cap));
        return new Preview(Round(thisTurn), following);
    }

    static float Clamped(float gain, float excitement, float cap) => MathF.Min(gain, MathF.Max(0f, cap - excitement));

    static int Round(float gain) => (int)MathF.Round(gain);
}
