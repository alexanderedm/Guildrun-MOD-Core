using BepInEx.Logging;
using System;

namespace GuildrunMODCore
{
    /// <summary>
    /// 所有 Guildrun MOD 模組必須實作的介面
    /// </summary>
    public interface IModule
    {
        /// <summary>模組名稱</summary>
        string Name { get; }

        /// <summary>模組版本</summary>
        string Version { get; }

        /// <summary>模組描述</summary>
        string Description { get; }

        /// <summary>作者</summary>
        string Author { get; }

        /// <summary>模組初始化(由 Core 呼叫)</summary>
        void Initialize(ManualLogSource logger);

        /// <summary>Unity Update 事件</summary>
        void OnUpdate();

        /// <summary>Unity OnGUI 事件</summary>
        void OnGUI();

        /// <summary>釋放資源</summary>
        void Dispose();
    }

    /// <summary>
    /// 提供給模組使用的共用 API
    /// </summary>
    public static class IModuleApi
    {
        public static ManualLogSource? Logger { get; private set; }

        /// <summary>註冊核心 API(由 Core 自己呼叫)</summary>
        public static void RegisterCoreApi()
        {
            Logger = CorePlugin.Logger;
        }

        /// <summary>輸出模組日誌</summary>
        public static void Log(string moduleName, string message)
        {
            Logger?.LogInfo($"[{moduleName}] {message}");
        }

        public static void LogWarning(string moduleName, string message)
        {
            Logger?.LogWarning($"[{moduleName}] {message}");
        }

        public static void LogError(string moduleName, string message)
        {
            Logger?.LogError($"[{moduleName}] {message}");
        }
    }

    /// <summary>
    /// 模組基礎類別 - 提供常用輔助
    /// </summary>
    public abstract class ModuleBase : IModule
    {
        protected ManualLogSource? _logger;
        public abstract string Name { get; }
        public abstract string Version { get; }
        public virtual string Description => "";
        public virtual string Author => "edmun";

        public void Initialize(ManualLogSource logger)
        {
            _logger = logger;
            OnInitialize();
            _logger?.LogInfo($"模組已初始化: {Name} v{Version}");
        }

        /// <summary>模組初始化時呼叫</summary>
        protected abstract void OnInitialize();

        public virtual void OnUpdate() { }
        public virtual void OnGUI() { }

        public virtual void Dispose()
        {
            OnDispose();
        }

        protected virtual void OnDispose() { }

        protected void Log(string msg) => _logger?.LogInfo($"[{Name}] {msg}");
        protected void LogWarning(string msg) => _logger?.LogWarning($"[{Name}] {msg}");
        protected void LogError(string msg) => _logger?.LogError($"[{Name}] {msg}");
    }
}
