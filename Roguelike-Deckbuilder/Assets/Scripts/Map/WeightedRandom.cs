using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 《杀戮尖塔》式房间列表：按各类型占比和可分配房间总数算出数量，
/// 加入列表后洗牌；分配时逐项取第一个符合放置规则的类型。
/// </summary>
public static class WeightedRandom
{
    public static List<MapNodeType> BuildRoomBag(IReadOnlyList<MapConfig> rowConfigs, int roomCount, System.Random rng)
    {
        var rows = rowConfigs.OrderBy(c => c.Row).ToList();
        if (rows.Count == 0 || roomCount <= 0)
            return new List<MapNodeType>();

        int maxRow = rows.Max(c => c.Row);
        var randomRows = rows.Where(c => c.Row > 0 && c.Row < maxRow).ToList();
        if (randomRows.Count == 0)
            randomRows = rows;

        double sumBattle = randomRows.Sum(c => (double)c.BattleWeight);
        double sumElite = randomRows.Sum(c => (double)c.EliteWeight);
        double sumRest = randomRows.Sum(c => (double)c.RestWeight);
        double sumShop = randomRows.Sum(c => (double)c.ShopWeight);
        double sumEvent = randomRows.Sum(c => (double)c.EventWeight);
        double total = sumBattle + sumElite + sumRest + sumShop + sumEvent;
        if (total <= 0)
        {
            return Enumerable.Repeat(MapNodeType.Battle, roomCount).ToList();
        }

        int shopCount = RoundCount(sumShop / total * roomCount);
        int restCount = RoundCount(sumRest / total * roomCount);
        int eliteCount = RoundCount(sumElite / total * roomCount);
        int eventCount = RoundCount(sumEvent / total * roomCount);

        // 小地图四舍五入后特殊房间数量可能超出可分配数量，按固定顺序裁剪，剩余全部填普通战斗
        int specialTotal = shopCount + restCount + eliteCount + eventCount;
        if (specialTotal > roomCount)
        {
            int overflow = specialTotal - roomCount;
            int cut = Math.Min(overflow, eventCount); eventCount -= cut; overflow -= cut;
            cut = Math.Min(overflow, shopCount); shopCount -= cut; overflow -= cut;
            cut = Math.Min(overflow, restCount); restCount -= cut; overflow -= cut;
            cut = Math.Min(overflow, eliteCount); eliteCount -= cut; overflow -= cut;
        }

        var bag = new List<MapNodeType>(roomCount);
        bag.AddRange(Enumerable.Repeat(MapNodeType.Shop, shopCount));
        bag.AddRange(Enumerable.Repeat(MapNodeType.Rest, restCount));
        bag.AddRange(Enumerable.Repeat(MapNodeType.Elite, eliteCount));
        bag.AddRange(Enumerable.Repeat(MapNodeType.Event, eventCount));
        int battleCount = roomCount - bag.Count;
        if (battleCount > 0)
            bag.AddRange(Enumerable.Repeat(MapNodeType.Battle, battleCount));

        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (bag[i], bag[j]) = (bag[j], bag[i]);
        }
        return bag;
    }

    private static int RoundCount(double value)
    {
        return (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
