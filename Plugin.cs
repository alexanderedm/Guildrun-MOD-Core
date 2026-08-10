using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace GuildrunMODCore
{
    /// <summary>
    /// Guildrun Demo MOD 核心:模組載入器與共用 API
    ///
    /// 只要安裝這個 plugin,其他 Guildrun 成員模組會自動被載入。
    /// 模組放在 BepInEx/plugins/Guildrun.Modules/ 資料夾。
    /// </summary>
    [BepInPlugin(GUID, NAME, VERSION)]
    public class CorePlugin : BasePlugin
    {
        public const string GUID = "alexanderedm.guildrun.mod.core";
        public const string NAME = "Guildrun MOD Core";
        public const string VERSION = "0.1.0";

        public static CorePlugin? Instance { get; private set; }
        public static ManualLogSource? Logger { get; private set; }

        // 模組清單
        public static List<IModule> Modules { get; } = new();
        public static string ModulesDirectory => Path.Combine(Paths.PluginPath, "Guildrun.Modules");

        // 設定
        public static ConfigEntry<bool> AutoLoadModules = null!;
        public static ConfigEntry<bool> ShowModuleLoadMessages = null!;

        public override void Load()
        {
            Instance = this;
            Logger = Log;

            try
            {
                AutoLoadModules = Config.Bind("Modules", "AutoLoad", true, "自動載入 Guildrun.Modules/ 資料夾裡的所有模組");
                ShowModuleLoadMessages = Config.Bind("Modules", "ShowLoadMessages", true, "顯示模組載入訊息");

                // 確保模組資料夾存在
                if (!Directory.Exists(ModulesDirectory))
                {
                    Directory.CreateDirectory(ModulesDirectory);
                    Log.LogInfo($"已建立模組資料夾: {ModulesDirectory}");
                }

                // 訂閱 Unity 事件
                AddComponent<UnityEventProxy>();

                // 註冊核心 API
                IModuleApi.RegisterCoreApi();

                Log.LogInfo($"=== {NAME} v{VERSION} 已載入 ===");
                Log.LogInfo($"模組資料夾: {ModulesDirectory}");
                Log.LogInfo("等待 Unity 啟動...");
            }
            catch (Exception ex)
            {
                Log.LogError($"核心載入失敗: {ex}");
            }
        }

        internal void OnSceneLoaded()
        {
            if (AutoLoadModules.Value)
            {
                LoadAllModules();
            }
        }

        /// <summary>
        /// 載入 Modules 資料夾中所有 .dll
        /// </summary>
        public void LoadAllModules()
        {
            if (!Directory.Exists(ModulesDirectory)) return;

            var dlls = Directory.GetFiles(ModulesDirectory, "*.dll");
            int loaded = 0;

            foreach (var dll in dlls)
            {
                if (LoadModuleFromDll(dll)) loaded++;
            }

            if (ShowModuleLoadMessages.Value)
            {
                Log.LogInfo($"✓ 載入 {loaded}/{dlls.Length} 個 Guildrun 模組");
            }
        }

        public bool LoadModuleFromDll(string dllPath)
        {
            try
            {
                var asm = Assembly.LoadFrom(dllPath);
                IModule? mod = null;

                // 1. 找 IModule 實作
                foreach (var type in asm.GetTypes())
                {
                    if (typeof(IModule).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
                    {
                        mod = (IModule)Activator.CreateInstance(type)!;
                        break;
                    }
                }

                if (mod == null)
                {
                    Log.LogWarning($"跳過 {Path.GetFileName(dllPath)} (找不到 IModule 實作)");
                    return false;
                }

                // 2. 初始化
                mod.Initialize(Log);
                Modules.Add(mod);

                if (ShowModuleLoadMessages.Value)
                {
                    Log.LogInfo($"  ✓ {mod.Name} v{mod.Version}");
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.LogError($"載入失敗 {Path.GetFileName(dllPath)}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 為所有模組觸發 Unity 事件
        /// </summary>
        internal void TickAll()
        {
            foreach (var mod in Modules)
            {
                try { mod.OnUpdate(); }
                catch (Exception ex) { Log.LogError($"[{mod.Name}] OnUpdate: {ex}"); }
            }
        }

        internal void DrawAll()
        {
            foreach (var mod in Modules)
            {
                try { mod.OnGUI(); }
                catch (Exception ex) { Log.LogError($"[{mod.Name}] OnGUI: {ex}"); }
            }
        }

        // BasePlugin 不開放 Dispose override,改在 UnityEventProxy.OnDestroy 處理
        internal void OnPluginDestroy()
        {
            foreach (var mod in Modules)
            {
                try { mod.Dispose(); } catch { }
            }
            Modules.Clear();
        }
    }

    /// <summary>
    /// Unity 事件代理 - 與 Plugin 互動
    /// </summary>
    public class UnityEventProxy : MonoBehaviour
    {
        private bool _sceneReady;

        private void Start()
        {
            Invoke(nameof(NotifyReady), 2.0f);
        }

        private void NotifyReady()
        {
            if (_sceneReady) return;
            _sceneReady = true;
            CorePlugin.Instance?.OnSceneLoaded();
        }

        private void Update()
        {
            CorePlugin.Instance?.TickAll();
        }

        private void OnGUI()
        {
            CorePlugin.Instance?.DrawAll();
        }
    }
}
