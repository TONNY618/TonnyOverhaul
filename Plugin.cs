using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TonnyOverhaul.Core;

namespace TonnyOverhaul;

[BepInPlugin(PGuid, PName, PVersion), BepInDependency("net.cucorelib")]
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

		ToConfig.Register(Config);

		DiscoverFeatures();
		foreach (var feature in _features) {
			feature.RegisterNet();
			feature.Register();
		}

		_harmony.PatchAll();

		LocaleExtender.ReloadIfLoaded();

		Logger.LogInfo($"Plugin {PName} is loaded!");

		// foreach (var res in Resources.LoadAll<GameObject>("")) {
		// 	if (res.name.ToLower().Contains("pear")) {
		// 		Logger.LogInfo($"A suitable resource has been found: {res.name}");
		// 	}
		// }
	}

	private void Start() => AssetStore.Load();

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
