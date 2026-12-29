using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 参考《杀戮尖塔》的地图房间分配思路：
/// 先生成路径和父/子关系，再把按比例计算好数量的房间类型列表打乱，
/// 逐行逐列取“第一个符合放置规则的房间类型”。不直接按权重逐格随机。
/// </summary>
public static class MapGenerator
{
    public static Dictionary<string, MapNodeData> Generate(List<MapConfig> rowConfigs, int seed = 0)
    {
        if (rowConfigs == null || rowConfigs.Count == 0)
        {
            Debug.LogError("MapConfig table is empty.");
            return null;
        }

        var configs = rowConfigs.OrderBy(c => c.Row).ToList();
        var rng = new System.Random(seed);
        var nodes = new Dictionary<string, MapNodeData>();

        // 1. 先创建节点和连接（参考 StS：路径先定，房间类型后分配）
        for (int rowIdx = 0; rowIdx < configs.Count; rowIdx++)
        {
            var rowCfg = configs[rowIdx];
            foreach (int col in rowCfg.ColumnPositions)
            {
                var node = new MapNodeData(rowIdx, col);
                nodes.Add(node.Id, node);
            }
        }

        for (int row = 0; row < configs.Count - 1; row++)
        {
            var curRowNodes = nodes.Values.Where(n => n.Row == row).ToList();
            var nextRowNodes = nodes.Values.Where(n => n.Row == row + 1).ToList();
            foreach (var cur in curRowNodes)
            {
                int count = rng.Next(1, Mathf.Min(3, nextRowNodes.Count + 1));
                var shuffled = nextRowNodes.OrderBy(x => rng.NextDouble()).Take(count).ToList();
                foreach (var next in shuffled)
                    cur.NextNodes.Add(next.Id);
            }
            foreach (var next in nextRowNodes)
            {
                if (!curRowNodes.Any(c => c.NextNodes.Contains(next.Id)))
                {
                    var randomCur = curRowNodes[rng.Next(0, curRowNodes.Count)];
                    if (!randomCur.NextNodes.Contains(next.Id))
                        randomCur.NextNodes.Add(next.Id);
                }
            }
        }

        // 2. 父节点索引，供放置规则检查路径和分叉
        var parents = new Dictionary<string, List<MapNodeData>>();
        foreach (var node in nodes.Values)
            parents[node.Id] = nodes.Values.Where(p => p.NextNodes.Contains(node.Id)).ToList();

        // 3. 固定行：第一行起点，最后一行 Boss（额外节点为精英）
        int lastRow = configs.Count - 1;
        var assigned = new HashSet<string>();
        foreach (var node in nodes.Values.Where(n => n.Row == 0))
        {
            node.Type = MapNodeType.Start;
            node.IsStart = true;
            node.IsLocked = false;
            assigned.Add(node.Id);
        }
        var lastRowNodes = nodes.Values.Where(n => n.Row == lastRow).OrderBy(n => n.Column).ToList();
        for (int i = 0; i < lastRowNodes.Count; i++)
        {
            lastRowNodes[i].Type = i == 0 ? MapNodeType.Boss : MapNodeType.Elite;
            assigned.Add(lastRowNodes[i].Id);
        }

        // 4. 按配置比例生成房间类型列表并打乱（房间数量固定，所以每张图的配比稳定）
        var randomNodes = nodes.Values
            .Where(n => n.Row > 0 && n.Row < lastRow)
            .OrderBy(n => n.Row)
            .ThenBy(n => n.Column)
            .ToList();
        var bag = WeightedRandom.BuildRoomBag(configs, randomNodes.Count, rng);

        // 5. 逐行逐列分配：取列表中第一个不违反规则的房间，若一个都没有则为普通战斗
        foreach (var node in randomNodes)
        {
            MapNodeType selected = MapNodeType.Battle;
            for (int i = 0; i < bag.Count; i++)
            {
                var candidate = bag[i];
                if (!CanPlace(node, candidate, nodes, parents, assigned))
                    continue;

                selected = candidate;
                bag.RemoveAt(i);
                break;
            }
            node.Type = selected;
            assigned.Add(node.Id);
        }

        return nodes;
    }

    private static bool CanPlace(
        MapNodeData node,
        MapNodeType candidate,
        Dictionary<string, MapNodeData> nodes,
        Dictionary<string, List<MapNodeData>> parents,
        HashSet<string> assigned)
    {
        // 起点后的第 1 行只出普通战斗，保证开局先打一场普通战斗
        if (node.Row < 2 && candidate != MapNodeType.Battle)
            return false;

        // 精英不能出现在前两行（第 1、2 行之后才可能出现）
        if (candidate == MapNodeType.Elite && node.Row < 3)
            return false;

        var myParents = parents[node.Id];
        bool isShopOrRest = candidate == MapNodeType.Shop || candidate == MapNodeType.Rest;

        foreach (var parent in myParents)
        {
            // StS 规则：休息、商店、精英不能紧跟在同类型房间后面
            if (candidate != MapNodeType.Battle && candidate != MapNodeType.Event
                && parent.Type == candidate)
                return false;

            // 更严格一点：任意商店/休息后面都不能再直接接商店或休息
            if (isShopOrRest && (parent.Type == MapNodeType.Shop || parent.Type == MapNodeType.Rest))
                return false;
        }

        // StS 规则：从同一个父节点分叉出来的两个房间（siblings）尽量不同类型
        foreach (var parent in myParents)
        {
            foreach (var childId in parent.NextNodes)
            {
                if (childId == node.Id || !assigned.Contains(childId)) continue;
                if (nodes[childId].Type == candidate)
                    return false;
            }
        }

        return true;
    }
}
