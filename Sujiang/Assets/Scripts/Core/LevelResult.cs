namespace Sujiang.Core
{
    /// <summary>
    /// 一关打完的结果。结算界面靠它显示数据，存档靠它记星级。
    /// </summary>
    public struct LevelResult
    {
        /// <summary>关卡序号（1 起）。</summary>
        public int LevelIndex;

        /// <summary>本关用时（秒）。</summary>
        public float TimeUsed;

        /// <summary>已收集的渔火数量。</summary>
        public int CollectiblesGot;

        /// <summary>本关渔火总数。</summary>
        public int CollectiblesTotal;

        /// <summary>本关受到的伤害总次数。</summary>
        public int DamageTaken;

        /// <summary>评级星级（1~3）。</summary>
        public int Stars;
    }
}
