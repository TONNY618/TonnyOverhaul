using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using HarmonyLib;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Core.Saving;
using TonnyOverhaul.Features.Bioluminescence;
using TonnyOverhaul.Features.GlassShards;

namespace TonnyOverhaul;

[BepInPlugin(PGuid, PName, PVersion)]
[BepInDependency("net.cucorelib")]
public class Plugin : BaseUnityPlugin {
	public const string PGuid = "com.TONNY618.TonnyOverhaul";
	public const string PName = "Tonny Overhaul";
	public const string PVersion = "0.1.0";

	internal new static ManualLogSource Logger = null!;

	private readonly List<FeatureModule> _features = [];
	private readonly Harmony _harmony = new(PGuid);
	public static Plugin Instance {get; private set;} = null!;

	private void Awake() {
		Logger = base.Logger;
		Instance = this;

		PluginConfig.Register(Config);
		NetSfx.RegisterNet();
		NetSfx.RegisterClip("custom_lamp", () => AssetStore.CustomSound);

		DiscoverFeatures();
		foreach (var feature in _features) feature.RegisterNet();

		_harmony.PatchAll();
		Logger.LogInfo($"Plugin {PName} is loaded!");

		CUCoreUtils.OnHealPlayer += body => {
			var glow = body.GetStatus<LampGlowStatus>();
			glow.RemainingSeconds = 0f;
			glow.Stacks = 0;

			if (body.limbs == null) return;
			foreach (var limb in body.limbs) {
				if (limb != null && limb.TryGetStatus<GlassShardsLimbStatus>(out var shards))
					shards.IrritationTimer = 0f;
			}
		};

		SaveRegistry.RegisterGlobalProvider("to.runStats", new RunStatsSaveProvider());

		// foreach (var res in Resources.LoadAll<GameObject>("")) {
		// 	if (res.name.ToLower().Contains("pear")) {
		// 		Logger.LogInfo($"A suitable resource has been found: {res.name}");
		// 	}
		// }
	}

	private void Start() {
		AssetStore.Load();

		foreach (var feature in _features) feature.Register();
	}

	private void DiscoverFeatures() {
		var types = Assembly.GetExecutingAssembly()
			.GetTypes()
			.Where(t => t.IsSubclassOf(typeof(FeatureModule)) && !t.IsAbstract);

		foreach (var type in types)
			if (Activator.CreateInstance(type) is FeatureModule feature)
				_features.Add(feature);

		_features.Sort((a, b) => b.Priority.CompareTo(a.Priority));
	}
}
