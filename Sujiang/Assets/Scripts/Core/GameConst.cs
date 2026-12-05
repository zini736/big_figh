namespace Sujiang.Core
{
    /// <summary>
    /// 全局常量。所有模块共用，数值以 docs/CONTRACT.md 为准，改这里等于改全项目。
    /// </summary>
    public static class GameConst
    {
        /// <summary>每世界单位对应的像素数（Pixels Per Unit）。</summary>
        public const int PPU = 16;

        /// <summary>内部渲染宽度（像素）。整个游戏先渲染到这个尺寸再整数放大。</summary>
        public const int InternalWidth = 480;

        /// <summary>内部渲染高度（像素）。</summary>
        public const int InternalHeight = 270;

        /// <summary>可玩关卡数量。</summary>
        public const int LevelCount = 3;

        /// <summary>主菜单场景名。</summary>
        public const string SceneMainMenu = "MainMenu";

        /// <summary>关卡场景名前缀，实际场景名为 Level01 / Level02 / Level03。</summary>
        public const string SceneLevelPrefix = "Level0";

        /// <summary>暂停时使用的时间缩放。</summary>
        public const float PausedTimeScale = 0f;

        /// <summary>按关卡序号拼出场景名。</summary>
        public static string LevelSceneName(int levelIndex)
        {
            return SceneLevelPrefix + levelIndex;
        }
    }
}
