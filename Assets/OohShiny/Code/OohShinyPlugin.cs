using System;
using HarmonyLib;
using System.Collections;
using KSP.Logging;
using UnityEngine;
using KSP.Rendering;
using KSP.Startup;
using Redux.ExtraModTypes;
using UnityEngine.Rendering;
using GraphicsSettings = KSP.Rendering.GraphicsSettings;
using ReduxLib.Configuration;

namespace OohShiny
{
    public class OohShiny : KerbalMod
    {
        private IEnumerator Init()
        {
            yield return new WaitForSeconds(10);
            bool notInitialised = true;
            
            while (notInitialised)
            {
                try
                {
                    CreateHarmonyAndPatchAll();
                    notInitialised = false;
                }
                catch (Exception)
                {
                    // ignored
                }

                yield return new WaitForSeconds(1);
            }

        }

        private void Start()
        {
             StartCoroutine(Init());
        }
        
        private ConfigValue<string> _graphicsSetting;
        private ConfigValue<int> _shininessSetting;
        private ReflectionProbe _reflectionProbe;

        private void AdjustReflectionSettings()
        {
            if (_reflectionProbe == null)
            {
                _reflectionProbe = Game.GraphicsManager.gameObject.GetComponent<ReflectionProbe>();
            }
            var value = _graphicsSetting.Value;
            switch (value)
            {
                case "Off":
                    _reflectionProbe.enabled = false;
                    break;
                case "Low":
                    _reflectionProbe.enabled = true;
                    _reflectionProbe.resolution = 64;
                    break;
                case "Medium":
                    _reflectionProbe.enabled = true;
                    _reflectionProbe.resolution = 128;
                    break;
                case "High":
                    _reflectionProbe.enabled = true;
                    _reflectionProbe.resolution = 512;
                    break;
                case "Ultra":
                    _reflectionProbe.enabled = true;
                    _reflectionProbe.resolution = 2048;
                    break;
            }

            _reflectionProbe.intensity = _shininessSetting.Value;
        }

        public override void OnPreInitialized()
        {
            _graphicsSetting = new ConfigValue<string>(SWConfiguration.Bind(
                "Graphics",
                "Graphics",
                "Medium",
                "Improves the look of reflections",
                new ListConstraint<string>("Off", "Low", "Medium", "High", "Ultra")
            ));
            _graphicsSetting.RegisterCallback(OnGraphicsAdjusted);
            
            _shininessSetting = new ConfigValue<int>(SWConfiguration.Bind(
                "Shininess",
                "Shininess",
                2,
                "Adjusts the shininess. Recommended is 1 and 2. Please don't go higher I'm begging you",
                new ListConstraint<int>(1, 2, 3, 4)
            ));
            _shininessSetting.RegisterCallback(OnShininessAdjusted);
        }
        
        private void OnShininessAdjusted(int oldSetting, int newSetting)
        {
            AdjustReflectionSettings();
        }

        private void OnGraphicsAdjusted(string oldSetting, string newSetting)
        {
            AdjustReflectionSettings();
        }

        [HarmonyPatch]
        private static class ReflectionAdd
        {
            [HarmonyPatch(typeof(GraphicsManager))]
            [HarmonyPatch("AwakeInternal")]
            [HarmonyPrefix]
            public static bool GraphicsManager_AwakeInternal(GraphicsManager __instance)
            {
                try
                {
                    if (!__instance.graphicsAwakened)
                    {
                        __instance.graphicsAwakened = true;
                        GlobalLog.Log(LogFilter.Graphics, "Current Quality Set to " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
                        __instance.GraphicsSettings = new GraphicsSettings(__instance);
                        __instance._mainMenuCamera = FindObjectOfType<FlowCamera>();
                        __instance.ApplyQualityPreset();
                        __instance.SetAntiAliasingLevel(QualitySettings.antiAliasing);
                        __instance.RenderKitSettings = Instantiate<RenderKitSettings>(__instance.RenderKitSettings);
                        ShaderHelper.Shaders.InitShaderResources();
                        ShaderHelper.Materials.InitMaterialResources();
                        Shader.SetGlobalInt(ShaderHelper._EnableWaterShadow, 0);
                        var reflectionProbe = __instance.gameObject.AddComponent<ReflectionProbe>();
                        reflectionProbe.mode = ReflectionProbeMode.Realtime;
                        reflectionProbe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
                        reflectionProbe.size = new Vector3(2000, 2000, 2000);
                    }
                }
                catch (Exception)
                {
                    Debug.Log("damn it");
                }
                return false;
            }
        }
    }
}
