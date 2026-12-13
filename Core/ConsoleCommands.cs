using System;
using System.Collections.Generic;
using System.Globalization;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using TonnyOverhaul.Features.Bioluminescence;
using UnityEngine;

namespace TonnyOverhaul.Core;

public class ConsoleCommands : FeatureModule {
	public override void Register() {
		ConsoleCommandRegistry.Register(
			"toGlow",
			"Applies the LampGlowStatus to the player or clears it.",
			args => {
				CUCoreUtils.ConsoleCheckForWorld(ConsoleScript.instance);

				if (!CUCoreUtils.TryGetBody(out var body))
					throw new Exception("Player body not found.");

				var glow = body.GetStatus<LampGlowStatus>();

				if (args.Length > 1 && args[1].Equals("clear", StringComparison.OrdinalIgnoreCase)) {
					glow.RemainingSeconds = 0f;
					glow.Stacks = 0;
					CUCoreUtils.ConsoleLog(ConsoleScript.instance, "Cleared LampGlowStatus.");
					return;
				}

				if (args.Length < 2 || !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
					throw new Exception("Usage: toGlow [seconds|clear] [stacks]");

				var stacks = 0;
				if (args.Length > 2 && !int.TryParse(args[2], out stacks))
					throw new Exception("Stacks must be an integer.");

				glow.RemainingSeconds = Mathf.Max(0f, seconds);
				glow.Stacks = Mathf.Max(0, stacks);

				CUCoreUtils.ConsoleLog(
					ConsoleScript.instance,
					$"Set remaining seconds: {glow.RemainingSeconds:0.#}s, stacks: {glow.Stacks}"
				);
			},
			isCheat: true,
			new Dictionary<int, List<string>> {
				[0] = ["15", "30", "60", "clear"],
				[1] = ["1", "3", "5"],
			},
			("seconds", "Duration in seconds, or \"clear\"."),
			("stacks", "Stack count.")
		);

		ConsoleCommandRegistry.Register(
			"toWhere",
			"Prints player position and current biome depth.",
			_ => {
				CUCoreUtils.ConsoleCheckForWorld(ConsoleScript.instance);

				if (!CUCoreUtils.TryGetBody(out var body))
					throw new Exception("Player body not found.");

				var pos = body.transform.position;
				CUCoreUtils.ConsoleLog(
					ConsoleScript.instance,
					$"Pos: ({pos.x:0.0}, {pos.y:0.0}), BiomeDepth: {WorldGeneration.world.biomeDepth}"
				);
			}
		);
	}
}
