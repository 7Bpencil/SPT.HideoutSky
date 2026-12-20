//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using EFT;
using EFT.Interactive;
using EFT.Hideout;
using System;
using System.Collections.Generic;
using System.Reflection;
using SPT.Reflection.Patching;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SevenBoldPencil.HideoutSky
{
	public class Patch_HideoutController_HideoutAwake : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HideoutController), nameof(HideoutController.HideoutAwake));
        }

        [PatchPostfix]
        public static void Postfix(HideoutController __instance, HideoutCustomizationItemsInstaller ___CustomizationItemsInstaller)
		{
			var meshRenderersCache = new List<MeshRenderer>(60);

			var ceiling = ___CustomizationItemsInstaller._ceilingPoint;
			ceiling.gameObject.SetActive(false);

			foreach (var (areaType, area) in __instance.Areas)
			{
				var areaLevel = area.CurrentLevel;
				if (!areaLevel)
				{
					continue;
				}
				foreach (var lightLevel in areaLevel.LightingLevels.Values)
				{
					if (!lightLevel)
					{
						continue;
					}
					var lightSwitchers = lightLevel._lightSwitchers;
					foreach (var lightSwitcher in lightSwitchers)
					{
						HideLightSwitcherMesh(lightSwitcher, meshRenderersCache);
					}
				}
				if (areaType == EAreaType.Security)
				{
					var securityRoot = areaLevel.HighlightTransform;
					var childCount = securityRoot.childCount;
					for (var i = 0; i < childCount; i++)
					{
						var child = securityRoot.GetChild(i);
						if (child.name.Contains("metall_patch"))
						{
							DisableAllCeilingMeshRenderers(child, meshRenderersCache);
						}
					}
				}
			}

			var hideoutScene = SceneManager.GetSceneByName(Scenes.HideoutSceneName);
			if (hideoutScene.IsValid())
			{
				foreach (var root in hideoutScene.GetRootGameObjects())
				{
					var rootName = root.name;
					if (rootName == "SceneContent")
					{
						var baseLamps = root.transform.Find("cut_lamp");
						if (baseLamps)
						{
							DisableAllCeilingMeshRenderers(baseLamps, meshRenderersCache);
						}
					}
					if (rootName == "!wires_light")
					{
						root.SetActive(false);
					}
					if (rootName == "21_christmas_illumination")
					{
						var christmasGarlands = root.transform.Find("level1/light_levels");
						if (christmasGarlands)
						{
							christmasGarlands.gameObject.SetActive(false);
						}
					}
				}
			}

			Plugin.Instance.LoadSkybox();
		}

		public static void HideLightSwitcherMesh(ILightSwitcher lightSwitcher, List<MeshRenderer> cache)
		{
			// lightSwitcher can be: CandleSwitcher, GarlandSwitcher, LampController,
			// but only garland and lamps can be on the ceiling

			if (lightSwitcher is GarlandSwitcher garland)
			{
				DisableAllCeilingMeshRenderers(garland, cache);
			}
			else if (lightSwitcher is LampController lamp)
			{
				DisableAllCeilingMeshRenderers(lamp, cache);
			}
		}

		public static void DisableAllCeilingMeshRenderers(Component component, List<MeshRenderer> cache)
		{
			component.GetComponentsInChildren<MeshRenderer>(cache);
			foreach (var meshRenderer in cache)
			{
				if (meshRenderer.transform.position.y > 2.8f)
				{
					meshRenderer.enabled = false;
				}
			}
		}
	}

	public class Patch_HideoutController_OnDestroy : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HideoutController), nameof(HideoutController.OnDestroy));
        }

        [PatchPostfix]
        public static void Postfix()
		{
			Plugin.Instance.UnloadSkybox();
		}
	}

	public class Patch_HideoutScreenOverlay_Show : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
			Type[] parameters = [typeof(HideoutPlayerOwner), typeof(bool), typeof(IEftSession), typeof(AreaData[]), typeof(HideoutScreenRear)];
            return AccessTools.Method(typeof(HideoutScreenOverlay), nameof(HideoutScreenOverlay.Show));
        }

        [PatchPostfix]
        public static void Postfix()
		{
			Plugin.Instance.OnHideoutScreenShow();
		}
	}

	public class Patch_HideoutScreenOverlay_Awake : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HideoutScreenOverlay), nameof(HideoutScreenOverlay.Awake));
        }

        [PatchPostfix]
        public static void Postfix(HideoutScreenOverlay __instance)
		{
			__instance.OnReturnToHomeScreen += Plugin.Instance.OnHideoutScreenHide;
		}
	}
}
