using System;

/// <summary>
/// Buff 描述文本的统一格式化入口。
/// TurnBased：层数只表示剩余回合，显示数值固定为 Config.Value；
/// Permanent：层数累加强度，显示数值为 层数 × Config.Value（缩小最多显示 100%）。
/// </summary>
public static class BuffDescription
{
    public static int GetDisplayValue(BuffConfig config, int stacks)
    {
        if (config == null) return 0;

        if (config.DurationType == BuffDurationType.Permanent)
        {
            int value = stacks * config.Value;
            if (config.Id == BuffIds.Shrinker)
                return Math.Min(value, 100);
            return value;
        }

        return config.Value;
    }

    public static string Format(BuffConfig config, int stacks)
    {
        if (config == null) return string.Empty;
        return string.Format(config.Description, GetDisplayValue(config, stacks));
    }
}
