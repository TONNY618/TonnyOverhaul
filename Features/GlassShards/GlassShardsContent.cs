using System.IO;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using TonnyOverhaul.Core;

namespace TonnyOverhaul.Features.GlassShards;

public class GlassShardsContent : FeatureModule {
	public override void Register() {
		var irritationSprite = AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "Moodles", "IrritationMoodle.png"), 100f);
		MoodleRegistry.RegisterLimb<GlassShardsLimbStatus>((limb, status) => {
			if (status.IrritationTimer <= 0f)
				return null;

			return new StatusMoodleDefinition {
				Intensity = status.IrritationTimer > 10f ? 2 : 1,
				IconSprite = irritationSprite,
				Name = string.Format(
					LocaleRegistry.Get("moodle", "toGlassIrritation", "Glass irritation ({0})"),
					limb.fullName
				),
				Description = string.Format(
					LocaleRegistry.Get("moodle", "toGlassIrritationdsc", "Shards are irritating your {0} ({1}s)."),
					limb.fullName.ToLower(),
					status.IrritationTimer.ToString(".0")
				),
				Important = false,
				Critical = false,
			};
		});
	}
}
