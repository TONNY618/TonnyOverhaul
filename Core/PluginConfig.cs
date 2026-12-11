using BepInEx.Configuration;
using CUCoreLib.Data;
using CUCoreLib.Registries;
using UnityEngine;

namespace TonnyOverhaul.Core;

public static class PluginConfig {
	public static bool EnableLampGlowLight = true;
	public static float GlowLightIntensity = 2.5f;
	public static int MaxGlowStacks = 10;
	public static int TrapDifficulty = 1;
	public static KeyCode InspectGlowKey = KeyCode.G;
	public static KeyCode InspectMinesTriggeredKey = KeyCode.Y;
	public static KeyCode PulseKey = KeyCode.H;

	public static void Register(ConfigFile config) {
		const string tab = "Tonny Overhaul";

		var glowLightCfg = config.Bind(
			section: "General",
			key: "enableLampGlowLight",
			defaultValue: EnableLampGlowLight,
			description: "Enables PointLight2D effect when LampGlowStatus is active."
		);

		ModOptionsRegistry.Register(option: ModOptionDefinition.Bool(
			id: "to.enableLampGlowLight",
			label: "Enable lamp glow light",
			description: "Shows dynamic lighting around the player while glowing.",
			category: tab,
			defaultValue: glowLightCfg.Value,
			apply: value => EnableLampGlowLight = value
		).LocalOnly());

		ModOptionsRegistry.Register(ModOptionDefinition.Float(
			id: "to.glowIntensity",
			label: "Glow light intensity",
			description: "Brightness of the bioluminescent glow status.",
			category: Setting.SettingCategory.Video,
			defaultValue: GlowLightIntensity,
			min: 0.5f,
			max: 5f,
			apply: value => GlowLightIntensity = value,
			formatValue: value => Mathf.RoundToInt(value / 2.5f * 100f) + "%"
		).LocalOnly());

		ModOptionsRegistry.Register(ModOptionDefinition.Int(
			id: "to.maxGlowStacks",
			label: "Max glow stacks",
			description: "Maximum stack limit for LampGlowStatus (0 == unlimited).",
			category: tab,
			defaultValue: MaxGlowStacks,
			min: 0,
			max: 2000000000,
			apply: value => MaxGlowStacks = value
		));

		ModOptionsRegistry.Register(ModOptionDefinition.Dropdown(
			id: "to.trapDifficulty",
			label: "Light mine sensitivity",
			description: "Controls how easily unstable light mines trigger.",
			category: tab,
			defaultValue: TrapDifficulty,
			choices: [
				new ModDropdownChoice("relaxed", "Relaxed"),
				new ModDropdownChoice("normal", "Normal"),
				new ModDropdownChoice("brutal", "Brutal"),
			],
			apply: index => TrapDifficulty = index
		));

		ModOptionsRegistry.Register(ModOptionDefinition.Keybind(
			id: "to.inspectGlowKey",
			label: "Check glow status key",
			description: "Shows remaining glow duration in a toast alert.",
			category: Setting.SettingCategory.Input,
			defaultValue: InspectGlowKey,
			apply: key => InspectGlowKey = key
		));

		ModOptionsRegistry.Register(ModOptionDefinition.Keybind(
			id: "to.inspectMinesTriggeredKey",
			label: "Check amount of mines triggered",
			description: "Shows the number of light mines that have been triggered during this run.",
			category: Setting.SettingCategory.Input,
			defaultValue: InspectMinesTriggeredKey,
			apply: key => InspectMinesTriggeredKey = key
		));

		ModOptionsRegistry.Register(ModOptionDefinition.Keybind(
			id: "to.pulseKey",
			label: "Trigger strange lamp sound",
			description: "Plays the strange lamp sound on press.",
			category: Setting.SettingCategory.Input,
			defaultValue: PulseKey,
			apply: key => PulseKey = key
		));
	}
}
