using System.IO;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using TonnyOverhaul.Core;

namespace TonnyOverhaul.Features.Cryolite;

public class CryoliteContent : FeatureModule {
	public override void Register() {
		ItemRegistry.Register("toCryoliteChunk", new CustomItemInfo {
			fullName = "Cryolite chunk",
			description = "Na3[AlF6]. A natural mineral that can be processed into a small amount of liquid cryolite.",
			value = 1,
			weight = 1f,
			rec = new Recognition(8),
		}, AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "Items", "CryoliteChunk.png"), 10f));

		var cryoSprite = AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "Tiles", "CryoliteTile.png"));
		TileRegistry.Register("toCryolite", new CustomTileDefinition {
			Name = "Stone cryolite",
			Sprite = cryoSprite,

			Health = 500f,
			HitSound = "rock",
			StepSound = "Rock",

			SleepQuality = Body.SleepQuality.Bad,
			Slippery = false,
			Metallic = false,
			Toxicity = 0f,

			SpawnAmount = 0.8f,
			GenerationStyle = TileGenerationStyle.Vein | TileGenerationStyle.Inner,

			Drops = [
				BuildingEntityRegistry.AddDrop("toCryoliteChunk"),
			],
		});
	}
}
