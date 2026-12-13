using System.IO;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using CUCoreLib.Registries;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.Bioluminescence.Minigames;
using TonnyOverhaul.Features.GlassShards;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TonnyOverhaul.Features.Bioluminescence;

public class LampContent : FeatureModule {
	public override void Register() {
		ItemRegistry.Register("toStrangeLamp", new CustomItemInfo {
			fullName = "Strange lamp",
			description = "When eaten, it makes a strange sound and makes you glow.",
			weight = 0.5f,
			value = 60,
			category = "food",
			rec = new Recognition(5),
			usable = true,
			useAction = (body, item) => {
				item.condition -= 1f;

				LampGlowNet.GrantLampGlow(body,
					seconds: 5f,
					stacks: 1,
					countEaten: true,
					soundPos: body.transform.position
				);
			},
			usableOnLimb = true,
			useLimbAction = (limb, item) => {
				item.condition -= 1f;

				MultiplayerApi.Apply(limb, "skinHealth", -30f);
				MultiplayerApi.Apply(limb, "muscleHealth", -5f);
				MultiplayerApi.Apply(limb, "pain", 50f);
				MultiplayerApi.Apply(limb, "bleedAmount", 15f);
				GlassShardsNet.ApplyGlassShards(limb, shrapnelDelta: 5, irritationSeconds: 15f);

				NetSfx.PlaySoundEverywhere("bulbbreak", limb.transform.position);
			},
		}, AssetStore.LampSprite);

		ItemRegistry.Register("toPortableLamp", new CustomItemInfo {
			fullName = "Portable lamp",
			description = "A battery-fed lamp for the fuzzy cave explorer.",
			category = "utility",
			tags = "belttool",
			value = 22,
			weight = 0.8f,
			rec = new Recognition(5),
			decayMinutes = 180f,
			Battery = new BatteryProperties {
				Preset = BatteryItem.BatteryPreset.Medium,
				SpawnWithBattery = false,
			},
			Light = new LightProperties {
				Intensity = 0.75f,
				Color = Color.white,
				FalloffIntensity = 0.5f,
				PointLightOuterRadius = 7.5f,
				PointLightInnerRadius = 0f,
				PointLightOuterAngle = 360f,
				PointLightInnerAngle = 360f,
				LightType = CustomLightType.Point,
				Rotation = 0f,
				Offset = Vector2.zero,
			},
			SpawnFrequency = 1,
			useAction = (body, item) => {
				if (item.battery == null || !item.battery.hasBattery) {
					if (PlayerCamera.main != null)
						PlayerCamera.main.PlayUISound(PlayerCamera.UISoundType.Deny);
					return;
				}

				CUCoreMinigames.TryStartDefinition(() => new LampTuneMinigame(), item);
			},
		}.AddSpawnComponent<PortableLampHandler>(), AssetStore.LampSprite);

		LiquidRegistry.Register("toGlowJuice", new CustomLiquidInfo {
			name = "Luminescent nectar",
			description = "A glowing liquid derived from cave lamps. Drinking it fills you with light.",
			color = new Color(1f, 0.9f, 0.2f, 0.85f),
			unobtainable = false,
			healthUsable = true,
			injectable = true,
			injectionSickness = 0,
			onDrink = (ml, body) => {
				var sip = ml * 0.01f;

				LampGlowNet.GrantLampGlow(
					body,
					seconds: 10f * sip,
					stacks: 0,
					countEaten: false,
					soundPos: sip >= 1f ? body.transform.position : null
				);
			},
			onInject = (ml, limb) => {
				MultiplayerApi.Apply(limb, "pain", -(ml * 2f));
			},
			qualities = [
				CUCoreUtils.CreateCraftingQuality("water", 0.5f),
			],
		});

		RecipeRegistry.Register(new Recipe {
			INT = 7,
			category = Recipes.RecipeCategory.Utilities,
			result = new RecipeResult {
				id = "toPortableLamp",
				amount = 1,
				isLiquid = false,
				resultCondition = 0,
			},
			items = [
				new RecipeItem(0) {specific = true, specificId = "lightbulb"},
				new RecipeItem(0.25f) {specific = true, specificId = "bundleofwires"},
				new RecipeItem {specific = true, specificId = "flexiglass"},
			],
		});

		var glowSprite = AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "Moodles", "GlowMoodle.png"), 100f);
		MoodleRegistry.RegisterBody<LampGlowStatus>((body, status) => {
			if (status.RemainingSeconds <= 0f)
				return null;

			var tier = status.Stacks switch {
				>= 5 => 2,
				>= 3 => 1,
				_ => 0,
			};

			return new StatusMoodleDefinition {
				Intensity = tier,
				IconSprite = glowSprite,
				Name = LocaleRegistry.Get("moodle", "toGlow", "Bioluminescent glow"),
				Description = string.Format(
					LocaleRegistry.Get("moodle", "toGlowdsc", "You emit light ({0}s left, stacks: {1}). +Max Speed, +Heart Rate."),
					status.RemainingSeconds.ToString("0.0"),
					status.Stacks
				),
				Important = true,
				Critical = false,
			};
		});

		BuildingEntityRegistry.Register("toCaveLamp", new CustomBuildingEntityDefinition {
			Name = "Bioluminescent lamp",
			Description = "An odd glowing fixture rooted into the cave floor. Breaks easily.",
			Sprite = AssetStore.LampSprite,
			SortingOrder = 5,

			UseGlowPlantMaterial = true,
			CopyGlowPlantLayer = true,

			Health = 40f,
			RequireGround = true,
			Metallic = false,
			HitSoundReferenceId = "glass",
			BlockFootstepSoundId = 7,

			ItemsDropOnDestroy = [
				BuildingEntityRegistry.AddDrop("toStrangeLamp", chance: 0.6f, conditionMin: 0.5f, conditionMax: 1f),
				BuildingEntityRegistry.AddDrop("bundleofwires", chance: 0.4f),
				BuildingEntityRegistry.AddDrop("glassshards"),
			],

			GenerationStyle = BuildingGenerationStyle.Standard,
			Placement = BuildingPlacementType.Floor,
			Scale = new Vector3(2f, 4f, 1f),
			SurfaceOffset = 1.8f,
			RandomFlip = true,
			SpawnMinPerChunk = 0.25f,
			SpawnMaxPerChunk = 0.5f,

			ConfigureInstance = instance => {
				var light = instance.AddComponent<Light2D>();
				light.lightType = Light2D.LightType.Point;
				light.color = new Color(1f, 0.95f, 0.7f);
				light.intensity = 1f;
				light.falloffIntensity = 0.5f;
				light.pointLightInnerRadius = 0.5f;
				light.pointLightOuterRadius = 20f;
			},
		});

		BuildingEntityRegistry.Register("toLampShrine", new CustomBuildingEntityDefinition {
			Name = "Luminescent sconce",
			Description = "A wall-mounted bulb filled with glowing nectar.",
			Sprite = AssetLoader.LoadSpriteFromPluginFolder(Plugin.Instance, Path.Combine("Assets", "Sprites", "Lamp2.png"), 50f),
			Health = 35f,
			Placement = BuildingPlacementType.Wall,
			GenerationStyle = BuildingGenerationStyle.Standard,
			SpawnMinPerChunk = 0.2f,
			SpawnMaxPerChunk = 0.4f,
			SurfaceOffset = 0.6f,
			HitSoundReferenceId = "glass",
			AlwaysDrop = [
				BuildingEntityRegistry.AddDrop("toStrangeLamp", 1f, 0.2f, 0.6f),
			],
			SpawnComponents = [
				typeof(CaveLampStation).AssemblyQualifiedName!,
			],
			ConfigurePrefab = prefab => {
				var usable = prefab.AddComponent<UsableObject>();
				usable.didLangString = false;
				usable.langToggleString = "toAbsorbGlow";
				usable.rangeMultiplier = 1f;
			},
		});
	}
}
