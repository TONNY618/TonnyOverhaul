using BepInEx.Configuration;
using CUCoreLib.Data;
using CUCoreLib.Registries;

namespace TonnyOverhaul.Core;

public static class ToConfig {
	public static bool DisableFlare;
	public static bool SkipIntro;

	public static void Register(ConfigFile config) {
		const string tab = "Tonny Overhaul";

		ModOptionsRegistry.Register(ModOptionDefinition.Bool(
			id: "to.disableFlare",
			label: "Disable the effect of Solar-struck modifier",
			description: "Canonically, my character would be completely immune to solar flares, so you can enable this option to make the game easier with a clear conscience.",
			category: tab,
			defaultValue: DisableFlare,
			apply: value => DisableFlare = value
		));

		ModOptionsRegistry.Register(ModOptionDefinition.Bool(
			id: "to.skipIntro",
			label: "Skip mod intro",
			description: "Since the intro has been rewritten, the vanilla setting is ignored, and the disable option has been moved to the mod tab.",
			category: tab,
			defaultValue: SkipIntro,
			apply: value => SkipIntro = value
		).LocalOnly());
	}
}
