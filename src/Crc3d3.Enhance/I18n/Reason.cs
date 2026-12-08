namespace Crc3d3.Enhance
{
    /// <summary>
    /// 一条本地化原因：只存 key 和参数，显示文本按当前语言现取。
    ///
    /// 为什么不用现成的字符串：FirstPersonController 里同一个原因既要写进菜单状态栏（跟随语言），
    /// 又要写进日志（永远英文）。传 key 才能在两个出口各自取到正确语言的文本。
    ///
    /// 参数里可以再嵌套一个 <see cref="Reason"/>（例如"城市条件失效：{0}"），
    /// 格式化时会按目标语言递归展开。
    /// </summary>
    internal readonly struct Reason
    {
        internal static readonly Reason None = new Reason(null);

        private readonly string _key;
        private readonly object[] _args;

        internal Reason(string key, params object[] args)
        {
            _key = key;
            _args = args;
        }

        internal bool IsSet => !string.IsNullOrEmpty(_key);

        internal string Key => _key;

        /// <summary>当前语言的文本。</summary>
        internal string Text => S.Format(_key, _args, S.Current);

        /// <summary>英文文本，日志用。</summary>
        internal string English => S.Format(_key, _args, Langs.Fallback);

        internal string TextIn(Lang lang) => S.Format(_key, _args, lang);

        public override string ToString() => Text;
    }
}
