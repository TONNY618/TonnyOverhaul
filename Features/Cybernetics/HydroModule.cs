using System;
using System.Collections.Generic;
using CUCoreLib.Helpers;
using TonnyOverhaul.Core;
using UnityEngine;

namespace TonnyOverhaul.Features.Cybernetics;

public sealed class HydroModule : FeatureModule {
	internal static readonly HashSet<string> ItemIds = new(StringComparer.OrdinalIgnoreCase);

	public override void Register() {
		RegisterRepair("plasticbandage", new Color(0.38f, 0.58f, 0.8f, 1f), repairPerWrap: 10f, maxRepair: 25f, false);
		RegisterRepair("plasticchunk", new Color(0.25f, 0.25f, 0.28f, 1f), repairPerWrap: 10f, maxRepair: 50f);
		RegisterRepair("flexiglass", new Color(0.75f, 0.9f, 1f, 0.9f), repairPerWrap: 15f, maxRepair: 100f);
	}

	private static void RegisterRepair(string itemId, Color wrapColor, float repairPerWrap, float maxRepair, bool cyber = true) {
		if (cyber) ItemIds.Add(itemId);

		CUCoreUtils.EditVanillaItem(itemId, info => {
			var previousAction = info.useLimbAction;

			info.usableOnLimb = true;
			info.useLimbAction = (limb, item) => {
				if (limb != null && limb.IsCyber()) {
					HydroMinigame.StartMinigame(limb, item, wrapColor, repairPerWrap, maxRepair);
					return;
				}

				previousAction?.Invoke(limb, item);
			};
		});
	}
}
