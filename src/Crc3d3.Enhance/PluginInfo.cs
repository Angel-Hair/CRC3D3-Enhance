namespace Crc3d3.Enhance
{
    internal static class PluginInfo
    {
        internal const string Guid = "crc3d3.enhance";

        /// <summary>
        /// 插件名是 BepInEx 元数据，必须是编译期常量，所以定成英文：
        /// 日志、插件列表、配置文件头都用它。界面标题另走 <see cref="S"/>。
        /// </summary>
        internal const string Name = "CRC3D3 Enhance";
        internal const string Version = "1.0.5";

        internal const string RepositoryUrl = "https://github.com/Angel-Hair/CRC3D3-Enhance";
        internal const string LocalizationRepositoryUrl = "https://github.com/Angel-Hair/CRC3D3-zh-CN";
    }
}
