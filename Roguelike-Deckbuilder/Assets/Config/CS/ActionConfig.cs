//
// Auto Generated Code By excel2json
// https://neil3d.gitee.io/coding/excel2json.html
// 1. 每个 Sheet 形成一个 Struct 定义, Sheet 的名称作为 Struct 的名称
// 2. 表格约定：第一行是变量名称，第二行是变量类型

// Generate From D:\GIT\Unity-Roguelike-Deckbuilder\Roguelike-Deckbuilder\Assets\Config\Excel\ActionConfig.xlsx

public class ActionConfig : IConfig
{
	public int Id; // Id
	public string Name; // 名称
	public ActionEffectConfig[] Effects; // 一次行动包含的效果列表，按顺序执行
}


// End of Auto Generated Code
